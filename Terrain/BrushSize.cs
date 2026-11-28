using UnityEngine;

namespace BetterHoe.Terrain;

/// <summary>
/// What the area under the aim covers: the Width x Length area, or a part of the chunk (zone) under the aim.
/// Chunks are the 64 m zones the grid outlines, split by its centre lines into 32 m halves and quarters.
/// </summary>
internal enum BrushSize
{
    Area = 0,
    QuarterChunk = 1,
    HalfChunk = 2,
    Chunk = 3,
}

internal static class ChunkParts
{
    private const int Zone = (int)ZoneSystem.c_ZoneSize;
    private const int Half = Zone / 2;

    /// <summary>
    /// The part of the chunk under `aim`: the quarter or whole chunk it's in, or the half it's in that runs along
    /// the way the camera faces most (north-south or west-east).
    /// </summary>
    public static Area Around(Vector3 aim, BrushSize size, Vector3 cameraForward)
    {
        // Zones are centred on multiples of 64, so a zone runs from 64k - 32 to 64k + 32.
        int zoneX = Mathf.RoundToInt(aim.x / Zone);
        int zoneZ = Mathf.RoundToInt(aim.z / Zone);
        int minX = (zoneX * Zone) - Half;
        int minZ = (zoneZ * Zone) - Half;
        int eastHalf = aim.x >= zoneX * Zone ? Half : 0;
        int northHalf = aim.z >= zoneZ * Zone ? Half : 0;

        return size switch
        {
            BrushSize.QuarterChunk => new Area(minX + eastHalf, minZ + northHalf, Half, Half),
            BrushSize.HalfChunk when Mathf.Abs(cameraForward.z) >= Mathf.Abs(cameraForward.x) =>
                new Area(minX + eastHalf, minZ, Half, Zone),
            BrushSize.HalfChunk => new Area(minX, minZ + northHalf, Zone, Half),
            _ => new Area(minX, minZ, Zone, Zone),
        };
    }

    /// <summary>The brush's name, for the readout and its message.</summary>
    public static string Token(BrushSize size)
    {
        return size switch
        {
            BrushSize.QuarterChunk => "$betterhoe_brush_quarter",
            BrushSize.HalfChunk => "$betterhoe_brush_half",
            BrushSize.Chunk => "$betterhoe_brush_chunk",
            _ => "$betterhoe_brush_area",
        };
    }
}
