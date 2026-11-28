using System.Collections.Generic;

using UnityEngine;

namespace BetterHoe.Terrain;

/// <summary>
/// The edge blend: around a ramp, an area or a marked region, a band of ground eased into the edit so it meets the
/// untouched ground in a smooth curve instead of a step. A vertex `distance` metres outside the edited ground is
/// moved part of the way, from fully at the edge to not at all `blend` metres out.
/// </summary>
internal static class EdgeBlend
{
    /// <summary>
    /// True for the area tools that change heights, which blend their edges. Painting has nothing to blend, and the
    /// ramp blends its sides itself.
    /// </summary>
    public static bool Applies(HoeTool tool)
    {
        return tool?.Shape is ShapeMode.Flatten or ShapeMode.Raise or ShapeMode.Lower or ShapeMode.Reset or ShapeMode.Smooth;
    }

    /// <summary>
    /// How strongly the edit moves a vertex `distance` metres outside the edited ground: 1 at the edge, easing to 0
    /// at `blend` metres. Smoothstep, so the blend meets both the edit and the ground without a crease.
    /// </summary>
    public static float Weight(float distance, float blend)
    {
        if (blend <= 0f || distance >= blend)
        {
            return 0f;
        }

        float u = 1f - (Mathf.Max(distance, 0f) / blend);
        return u * u * (3f - (2f * u));
    }

    /// <summary>
    /// The vertices around `core` that the blend moves, each with its weight from the nearest vertex of `core`.
    /// None of them are in `core`.
    /// </summary>
    public static Dictionary<(int x, int z), float> Band(IEnumerable<(int x, int z)> core, float blend)
    {
        Dictionary<(int x, int z), float> band = [];
        if (blend <= 0f)
        {
            return band;
        }

        HashSet<(int x, int z)> inside = [.. core];
        int reach = Mathf.CeilToInt(blend);
        foreach ((int x, int z) in inside)
        {
            // The vertex nearest any outside one is on the edge, so only edge vertices need checking.
            if (inside.Contains((x - 1, z)) && inside.Contains((x + 1, z)) && inside.Contains((x, z - 1)) && inside.Contains((x, z + 1)))
            {
                continue;
            }

            for (int dx = -reach; dx <= reach; dx++)
            {
                for (int dz = -reach; dz <= reach; dz++)
                {
                    (int x, int z) vertex = (x + dx, z + dz);
                    if (inside.Contains(vertex))
                    {
                        continue;
                    }

                    float weight = Weight(Mathf.Sqrt((dx * dx) + (dz * dz)), blend);
                    if (weight > 0.001f && (!band.TryGetValue(vertex, out float found) || weight > found))
                    {
                        band[vertex] = weight;
                    }
                }
            }
        }

        return band;
    }

    /// <summary>
    /// The height the vertex at (x, z) ends up at when the tool moves it by `weight` (1 inside the edit). Smooth
    /// reads the heights <see cref="Smoothing.Prepare"/> worked out.
    /// </summary>
    public static float Target(ShapeMode shape, float value, int x, int z, float ground, float natural, float weight)
    {
        return shape switch
        {
            ShapeMode.Smooth => Mathf.Lerp(ground, Smoothing.Height(x, z, ground), weight),
            ShapeMode.Flatten => Mathf.Lerp(ground, value, weight),
            ShapeMode.Raise or ShapeMode.Lower => ground + (value * weight),
            ShapeMode.Reset => Mathf.Lerp(ground, natural, weight),
            _ => ground,
        };
    }

    /// <summary>
    /// Adds the tool's height edit for one vertex, moved by `weight` (1 inside the edit).
    /// </summary>
    public static void AddEdit(TerrainEdits edits, HoeTool tool, int x, int z, float value, float weight)
    {
        switch (tool.Shape)
        {
            case ShapeMode.Flatten:
                edits.SetHeight(x, z, value, weight);
                break;
            case ShapeMode.Reset:
                edits.ResetHeight(x, z, weight);
                break;
            case ShapeMode.Raise:
            case ShapeMode.Lower:
                edits.AddHeight(x, z, value * weight);
                break;
            case ShapeMode.Smooth:
                if (TerrainHeights.TryGet(x, z, out float ground, out _))
                {
                    edits.SetHeight(x, z, Smoothing.Height(x, z, ground), weight);
                }

                break;
        }
    }
}
