using System.Collections.Generic;

using BetterHoe.Terrain;

using UnityEngine;

namespace BetterHoe.History;

/// <summary>
/// Undo for the game's own round brushes, used with the grid off. The game applies a brush in TerrainOp.Awake,
/// inside the local player's TryPlacePiece; just before that, the terrain data under the brush is captured, and
/// afterwards it goes into <see cref="UndoHistory"/> like any of the mod's own edits.
/// </summary>
internal static class VanillaBrushUndo
{
    /// <summary>The hoe piece the local player is placing, while TryPlacePiece runs.</summary>
    private static Piece _placing;

    private static readonly List<Heightmap> TempMaps = [];

    /// <summary>What a brush is about to change, between TerrainOp.Awake's prefix and its postfix.</summary>
    internal sealed class Pending
    {
        public string NameToken;
        public Vector3 Center;
        public float Radius;
        public List<(int x, int z)> Vertices;
        public List<TerrainSnapshot> Before;
    }

    /// <summary>
    /// Called before TryPlacePiece: remembers the piece if it's the local player's selected hoe piece.
    /// </summary>
    public static void BeginPlace(Player player, Piece piece)
    {
        _placing = piece != null && AreaTool.SelectedPiece(player) == piece ? piece : null;
    }

    public static void EndPlace()
    {
        _placing = null;
    }

    /// <summary>
    /// Captures the terrain data the brush is about to change, or returns null when it isn't the hoe piece the
    /// local player is placing.
    /// </summary>
    public static Pending BeforeOperation(TerrainOp op)
    {
        if (_placing == null || TerrainOp.m_forceDisableTerrainOps
            || Utils.GetPrefabName(op.gameObject) != Utils.GetPrefabName(_placing.gameObject))
        {
            return null;
        }

        TerrainOp.Settings settings = op.m_settings;
        Vector3 position = op.transform.position;
        float radius = settings.GetRadius();
        bool shapes = settings.m_level || settings.m_raise || settings.m_smooth;

        Pending pending = new()
        {
            NameToken = _placing.m_name,
            Center = position,
            Radius = radius + 1f,
            Vertices = Vertices(position, radius),
            Before = [],
        };

        TempMaps.Clear();
        Heightmap.FindHeightmap(position, radius, TempMaps);
        foreach (Heightmap map in TempMaps)
        {
            TerrainComp compiler = map.GetAndCreateTerrainCompiler();
            if (compiler == null || !compiler.m_initialized)
            {
                continue;
            }

            List<int> heightIndices = [];
            if (shapes)
            {
                map.WorldToVertex(position, out int x, out int y);
                AddSquare(heightIndices, x, y, Mathf.CeilToInt(radius / map.m_scale), map.m_width);
            }

            List<int> paintIndices = [];
            if (settings.m_paintCleared)
            {
                Vector3 paintCenter = settings.m_halfOffset ? position - new Vector3(0.5f, 0f, 0.5f) : position;
                map.WorldToVertexMask(paintCenter, out int x, out int y);

                // One texel more: at a chunk's edge the game also paints the texel of the chunk next to it.
                AddSquare(paintIndices, x, y, Mathf.CeilToInt(settings.m_paintRadius / map.m_scale) + 1, map.m_width);
            }

            if (heightIndices.Count > 0 || paintIndices.Count > 0)
            {
                pending.Before.Add(TerrainSnapshot.Capture(compiler, heightIndices, paintIndices));
            }
        }

        return pending;
    }

    /// <summary>
    /// Records the brush once the game has applied it.
    /// </summary>
    public static void AfterOperation(Pending pending)
    {
        if (pending != null)
        {
            UndoHistory.Record(pending.NameToken, pending.Center, pending.Radius, pending.Vertices, pending.Before);
        }
    }

    /// <summary>
    /// The indices of the vertices or texels up to `reach` away from (x, y) on both axes, that lie on a heightmap
    /// of the given width. The game's brushes loop over the same square.
    /// </summary>
    internal static void AddSquare(List<int> indices, int x, int y, int reach, int width)
    {
        int pitch = width + 1;
        for (int j = Mathf.Max(0, y - reach); j <= Mathf.Min(width, y + reach); j++)
        {
            for (int i = Mathf.Max(0, x - reach); i <= Mathf.Min(width, x + reach); i++)
            {
                indices.Add((j * pitch) + i);
            }
        }
    }

    /// <summary>
    /// The whole-metre points the brush can reach, to check against wards before undoing it.
    /// </summary>
    private static List<(int x, int z)> Vertices(Vector3 center, float radius)
    {
        List<(int x, int z)> points = [];
        for (int z = Mathf.FloorToInt(center.z - radius); z <= Mathf.CeilToInt(center.z + radius); z++)
        {
            for (int x = Mathf.FloorToInt(center.x - radius); x <= Mathf.CeilToInt(center.x + radius); x++)
            {
                points.Add((x, z));
            }
        }

        return points;
    }
}
