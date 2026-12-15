using System.Collections.Generic;
using System.Linq;

using BetterHoe.Terrain;

using UnityEngine;

using Xunit;

namespace BetterHoe.Tests;

public class TerrainShapeTests
{
    [Fact]
    public void TheBlendEasesFromTheEdgeToNothing()
    {
        Assert.Equal(1f, EdgeBlend.Weight(0f, 4f));
        Assert.Equal(1f, EdgeBlend.Weight(-1f, 4f));
        Assert.Equal(0.5f, EdgeBlend.Weight(2f, 4f));
        Assert.Equal(0f, EdgeBlend.Weight(4f, 4f));
        Assert.Equal(0f, EdgeBlend.Weight(0f, 0f));
    }

    [Fact]
    public void TheBandSurroundsTheEditWithoutTouchingIt()
    {
        HashSet<(int x, int z)> core = [.. from x in Enumerable.Range(0, 5) from z in Enumerable.Range(0, 5) select (x, z)];

        Dictionary<(int x, int z), float> band = EdgeBlend.Band(core, 2f);

        Assert.DoesNotContain(band.Keys, core.Contains);
        Assert.Equal(0.5f, band[(-1, 2)]);
        Assert.Equal(band[(-1, 2)], band[(5, 2)]);
        Assert.DoesNotContain((-2, 2), band.Keys);
        // A corner is further from the edit than the sides are, so it moves less.
        Assert.InRange(band[(-1, -1)], 0.01f, 0.49f);
        Assert.Empty(EdgeBlend.Band(core, 0f));
    }

    [Fact]
    public void AVertexMovesPartOfTheWayToTheToolsHeight()
    {
        static float Target(ShapeMode shape, float weight)
        {
            return EdgeBlend.Target(shape, 20f, 0, 0, ground: 10f, natural: 8f, weight);
        }

        Assert.Equal(15f, Target(ShapeMode.Flatten, 0.5f));
        Assert.Equal(20f, Target(ShapeMode.Flatten, 1f));
        Assert.Equal(20f, Target(ShapeMode.Raise, 0.5f));
        Assert.Equal(8f, Target(ShapeMode.Reset, 1f));
        Assert.Equal(10f, Target(ShapeMode.Reset, 0f));
    }

    [Fact]
    public void ARampKeepsAConstantSlope()
    {
        RampShape ramp = new(new Vector3(0f, 10f, 0f), new Vector3(0f, 20f, 10f), width: 4f, blend: 2f);

        Assert.Equal(45f, ramp.SlopeDegrees, 0.001f);
        Assert.Equal(1f, ramp.WeightAt(0f, 5f, out float middle));
        Assert.Equal(15f, middle, 0.001f);
        Assert.Equal(1f, ramp.WeightAt(2f, 10f, out float top));
        Assert.Equal(20f, top, 0.001f);
        Assert.Equal(0.5f, ramp.WeightAt(-3f, 5f, out _), 0.001f);
        Assert.Equal(0f, ramp.WeightAt(0f, 12f, out _));
        Assert.Equal(0f, ramp.WeightAt(4f, 5f, out _));
    }

    [Fact]
    public void ARampChangesEveryVertexOfItsCoreAndBlend()
    {
        RampShape ramp = new(new Vector3(0f, 10f, 0f), new Vector3(0f, 20f, 10f), width: 4f, blend: 2f);
        List<(int x, int z, float height, float weight)> vertices = [];

        ramp.Vertices(vertices);

        // 11 rows from start to end, each 5 vertices of core and one blended on each side.
        Assert.Equal(77, vertices.Count);
        Assert.Equal(55, vertices.Count(vertex => vertex.weight == 1f));
        Assert.All(vertices, vertex => Assert.Equal(10f + vertex.z, vertex.height, 0.001f));
    }

    [Fact]
    public void ARampAsShortAsItsEndsIsNotOne()
    {
        RampShape point = new(new Vector3(1f, 0f, 1f), new Vector3(1f, 5f, 1f), 2f, 2f);

        Assert.False(point.IsValid);
        Assert.Equal(0f, point.SlopeDegrees);
        Assert.True(new RampShape(Vector3.zero, new Vector3(1f, 0f, 0f), 2f, 2f).IsValid);
    }

    [Fact]
    public void AChunkBrushLinesUpWithTheZones()
    {
        Vector3 aim = new(10f, 0f, -10f);

        Assert.Equal(new Area(-32, -32, 64, 64), ChunkParts.Around(aim, BrushSize.Chunk, Vector3.forward));
        Assert.Equal(new Area(32, -96, 64, 64), ChunkParts.Around(new Vector3(40f, 0f, -40f), BrushSize.Chunk, Vector3.forward));
        Assert.Equal(new Area(0, -32, 32, 32), ChunkParts.Around(aim, BrushSize.QuarterChunk, Vector3.forward));
    }

    [Fact]
    public void AHalfChunkRunsTheWayTheCameraFaces()
    {
        Vector3 aim = new(10f, 0f, -10f);

        Assert.Equal(new Area(0, -32, 32, 64), ChunkParts.Around(aim, BrushSize.HalfChunk, Vector3.forward));
        Assert.Equal(new Area(-32, -32, 64, 32), ChunkParts.Around(aim, BrushSize.HalfChunk, Vector3.left));
    }

    [Fact]
    public void AnAreaIsCentredOnTheAim()
    {
        Area area = Area.Around(new Vector3(10.2f, 0f, -3.1f), 4, 2);

        Assert.Equal(new Area(8, -4, 4, 2), area);
        Assert.Equal((10f, -3f), (area.CenterX, area.CenterZ));
    }
}
