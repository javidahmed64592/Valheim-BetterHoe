using System.Collections.Generic;

using UnityEngine;

namespace BetterHoe.Terrain;

/// <summary>
/// The ground under built pieces, as the 1 m cells the marked region is made of: a cell is under a piece when part of
/// it is covered by one of the piece's solid colliders, seen from above. Checked at five points per cell (its middle
/// and four points around it), so a piece turned at an angle covers a fitting shape, not its whole bounding box.
/// </summary>
internal static class Footprint
{
    /// <summary>Points in a cell, from its south-west corner, that each count as covering it.</summary>
    private static readonly Vector2[] Samples = [new(0.5f, 0.5f), new(0.2f, 0.2f), new(0.8f, 0.2f), new(0.2f, 0.8f), new(0.8f, 0.8f)];

    /// <summary>How far from a point, across the ground, a collider can be and still cover it.</summary>
    private const float Reach = 0.05f;

    private static readonly List<Collider> Colliders = [];

    /// <summary>The cells under any of the pieces, by their south-west vertex.</summary>
    public static HashSet<(int x, int z)> CellsUnder(IEnumerable<Piece> pieces)
    {
        HashSet<(int x, int z)> cells = [];
        foreach (Piece piece in pieces)
        {
            if (piece == null)
            {
                continue;
            }

            Colliders.Clear();
            piece.GetComponentsInChildren(includeInactive: false, Colliders);
            foreach (Collider collider in Colliders)
            {
                if (collider.enabled && !collider.isTrigger && collider.attachedRigidbody == null)
                {
                    AddCells(collider, cells);
                }
            }
        }

        Colliders.Clear();
        return cells;
    }

    private static void AddCells(Collider collider, HashSet<(int x, int z)> cells)
    {
        Bounds bounds = collider.bounds;
        int minX = Mathf.FloorToInt(bounds.min.x);
        int minZ = Mathf.FloorToInt(bounds.min.z);
        int maxX = Mathf.CeilToInt(bounds.max.x);
        int maxZ = Mathf.CeilToInt(bounds.max.z);

        // ClosestPoint only works on convex shapes; a concave mesh covers its bounds.
        bool exact = collider is not MeshCollider { convex: false };
        for (int x = minX; x < maxX; x++)
        {
            for (int z = minZ; z < maxZ; z++)
            {
                if (!cells.Contains((x, z)) && (!exact || Covers(collider, bounds.center.y, x, z)))
                {
                    _ = cells.Add((x, z));
                }
            }
        }
    }

    /// <summary>Whether the collider is over (or under) any of the cell's sample points.</summary>
    private static bool Covers(Collider collider, float height, int x, int z)
    {
        foreach (Vector2 sample in Samples)
        {
            Vector3 point = new(x + sample.x, height, z + sample.y);
            Vector3 closest = collider.ClosestPoint(point);
            float dx = closest.x - point.x;
            float dz = closest.z - point.z;
            if ((dx * dx) + (dz * dz) <= Reach * Reach)
            {
                return true;
            }
        }

        return false;
    }
}
