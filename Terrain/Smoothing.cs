using UnityEngine;

namespace BetterHoe.Terrain;

/// <summary>
/// The Smooth ground tool's heights: each vertex moves to a weighted average of the ground around it (a Gaussian
/// blur `radius` metres wide), so steps and sharp edges round off into natural curves while broad shapes stay.
/// Each use is one pass; using it again smooths further. Optional noise adds natural bumps on top, so the result
/// isn't perfectly smooth. The blurred heights are worked out once for a rectangle of vertices and kept for a few
/// frames, as the preview reads them every time it's redrawn.
/// </summary>
internal static class Smoothing
{
    /// <summary>
    /// Frames the heights are kept before being read again, so changes to the ground are picked up.
    /// </summary>
    private const int RefreshFrames = 15;

    private static Area _bounds;
    private static int _radius;
    private static float _noise;
    private static int _frame = -100;
    private static float[,] _heights;
    private static bool[,] _valid;

    /// <summary>
    /// Works out the smoothed heights of every vertex in `bounds`, with bumps up to `noise` metres high, unless
    /// they're still fresh.
    /// </summary>
    public static void Prepare(Area bounds, int radius, float noise)
    {
        if (_heights != null && bounds.Equals(_bounds) && radius == _radius && noise == _noise && Time.frameCount - _frame < RefreshFrames)
        {
            return;
        }

        _bounds = bounds;
        _radius = radius;
        _noise = noise;
        _frame = Time.frameCount;

        // The ground over the bounds and `radius` beyond, with which vertices are on loaded terrain.
        int sizeX = bounds.SizeX + 1 + (2 * radius);
        int sizeZ = bounds.SizeZ + 1 + (2 * radius);
        float[,] ground = new float[sizeX, sizeZ];
        float[,] weight = new float[sizeX, sizeZ];
        for (int i = 0; i < sizeX; i++)
        {
            for (int j = 0; j < sizeZ; j++)
            {
                if (TerrainHeights.TryGet(bounds.MinX - radius + i, bounds.MinZ - radius + j, out float height, out _))
                {
                    ground[i, j] = height;
                    weight[i, j] = 1f;
                }
            }
        }

        float[] kernel = Kernel(radius);

        // The Gaussian splits into a pass along x then one along z. The sums of weights are blurred the same way,
        // so ground off the loaded terrain is left out rather than counted as zero.
        int outX = bounds.SizeX + 1;
        int outZ = bounds.SizeZ + 1;
        float[,] sumX = new float[outX, sizeZ];
        float[,] weightX = new float[outX, sizeZ];
        for (int i = 0; i < outX; i++)
        {
            for (int j = 0; j < sizeZ; j++)
            {
                float sum = 0f;
                float total = 0f;
                for (int k = 0; k < kernel.Length; k++)
                {
                    sum += kernel[k] * ground[i + k, j] * weight[i + k, j];
                    total += kernel[k] * weight[i + k, j];
                }

                sumX[i, j] = sum;
                weightX[i, j] = total;
            }
        }

        _heights = new float[outX, outZ];
        _valid = new bool[outX, outZ];
        for (int i = 0; i < outX; i++)
        {
            for (int j = 0; j < outZ; j++)
            {
                float sum = 0f;
                float total = 0f;
                for (int k = 0; k < kernel.Length; k++)
                {
                    sum += kernel[k] * sumX[i, j + k];
                    total += kernel[k] * weightX[i, j + k];
                }

                // Only vertices on loaded terrain get a height.
                _valid[i, j] = total > 0f && weight[i + radius, j + radius] > 0f;
                _heights[i, j] = _valid[i, j] ? (sum / total) + (noise * Bumps(bounds.MinX + i, bounds.MinZ + j)) : 0f;
            }
        }
    }

    /// <summary>
    /// The smoothed height of the vertex, or `fallback` when it's outside the prepared bounds or off the terrain.
    /// </summary>
    public static float Height(int x, int z, float fallback)
    {
        if (_heights == null)
        {
            return fallback;
        }

        int i = x - _bounds.MinX;
        int j = z - _bounds.MinZ;
        return i >= 0 && j >= 0 && i <= _bounds.SizeX && j <= _bounds.SizeZ && _valid[i, j] ? _heights[i, j] : fallback;
    }

    /// <summary>
    /// Natural bumps from -1 to 1 at the vertex: two layers of Perlin noise, a few metres and about one metre across.
    /// They're fixed in the world, so the preview shows exactly what a click does, neighbouring uses meet without a
    /// seam, and smoothing the same ground again keeps the same bumps instead of piling more on.
    /// </summary>
    private static float Bumps(int x, int z)
    {
        const float offset = 1000.5f;
        float broad = Mathf.PerlinNoise((x * 0.2f) + offset, (z * 0.2f) + offset);
        float fine = Mathf.PerlinNoise((x * 0.55f) + (offset * 2f), (z * 0.55f) + (offset * 2f));
        return Mathf.Clamp(((broad - 0.5f) * 1.6f) + ((fine - 0.5f) * 0.8f), -1f, 1f);
    }

    /// <summary>
    /// Forgets the heights, after the ground has changed.
    /// </summary>
    public static void Invalidate()
    {
        _heights = null;
    }

    /// <summary>
    /// The Gaussian's weights from -radius to radius, with its spread half the radius so it fades out by the edge.
    /// </summary>
    private static float[] Kernel(int radius)
    {
        float sigma = Mathf.Max(radius / 2f, 0.5f);
        float[] kernel = new float[(2 * radius) + 1];
        for (int d = -radius; d <= radius; d++)
        {
            kernel[d + radius] = Mathf.Exp(-(d * d) / (2f * sigma * sigma));
        }

        return kernel;
    }
}
