using System.Collections.Generic;

using BetterHoe.History;

using Xunit;

namespace BetterHoe.Tests;

public class VanillaBrushUndoTests
{
    private const int Width = 64;
    private const int Pitch = Width + 1;

    [Fact]
    public void TheSquareCoversEveryPointWithinReach()
    {
        List<int> indices = [];
        VanillaBrushUndo.AddSquare(indices, 10, 20, 2, Width);

        Assert.Equal(25, indices.Count);
        Assert.Contains((18 * Pitch) + 8, indices);
        Assert.Contains((22 * Pitch) + 12, indices);
        Assert.DoesNotContain((23 * Pitch) + 10, indices);
    }

    [Fact]
    public void TheSquareStopsAtTheHeightmapsEdges()
    {
        List<int> indices = [];
        VanillaBrushUndo.AddSquare(indices, 0, Width, 2, Width);

        Assert.Equal(9, indices.Count);
        Assert.Contains((Width * Pitch) + 0, indices);
        Assert.Contains(((Width - 2) * Pitch) + 2, indices);
        Assert.All(indices, index => Assert.InRange(index, 0, (Pitch * Pitch) - 1));
    }

    [Fact]
    public void ASquareOffTheHeightmapIsEmpty()
    {
        List<int> indices = [];
        VanillaBrushUndo.AddSquare(indices, -5, 10, 2, Width);

        Assert.Empty(indices);
    }
}
