using System.Linq;

using BetterHoe.Terrain;

using Xunit;

namespace BetterHoe.Tests;

public class MarkedRegionTests
{
    private const int MaxSize = 10;

    public MarkedRegionTests()
    {
        MarkedRegion.Reset();
    }

    [Fact]
    public void MarkingAddsCellsOnceAndGrowsTheBounds()
    {
        Assert.True(MarkedRegion.Mark(new Area(0, 0, 2, 2), MaxSize));
        int version = MarkedRegion.Version;
        Assert.True(MarkedRegion.Mark(new Area(0, 0, 2, 2), MaxSize));
        Assert.Equal(version, MarkedRegion.Version);

        Assert.True(MarkedRegion.Mark(new Area(-3, 1, 2, 2), MaxSize));

        Assert.Equal(8, MarkedRegion.CellCount);
        Assert.Equal(new Area(-3, 0, 5, 3), MarkedRegion.Bounds);
        Assert.True(MarkedRegion.Contains(-2, 2));
        Assert.False(MarkedRegion.Contains(-1, 1));
    }

    [Fact]
    public void TheRegionNeverGrowsPastTheLimit()
    {
        Assert.False(MarkedRegion.Mark(new Area(0, 0, 15, 4), MaxSize));
        Assert.Equal(new Area(0, 0, 10, 4), MarkedRegion.Bounds);

        MarkedRegion.Reset();
        _ = MarkedRegion.Mark(new Area(0, 0, 6, 6), MaxSize);

        Assert.False(MarkedRegion.Mark(new Area(8, 0, 6, 6), MaxSize));
        Assert.Equal(new Area(0, 0, 10, 6), MarkedRegion.Bounds);
        Assert.False(MarkedRegion.Mark(new Area(20, 0, 2, 2), MaxSize));
        Assert.Equal(new Area(0, 0, 10, 6), MarkedRegion.Bounds);
    }

    [Fact]
    public void AnAreaWiderThanTheRoomOnBothSidesStaysWithinTheLimit()
    {
        _ = MarkedRegion.Mark(new Area(0, 0, 4, 1), MaxSize);

        Assert.False(MarkedRegion.Mark(new Area(-20, 0, 40, 1), MaxSize));

        Assert.Equal(new Area(-6, 0, 10, 1), MarkedRegion.Bounds);
    }

    [Fact]
    public void MarkingCellsSaysHowManyWereNewAndWhetherAllFit()
    {
        _ = MarkedRegion.Mark(new Area(0, 0, 1, 1), MaxSize);

        Assert.Equal(1, MarkedRegion.MarkCells([(0, 0), (1, 0)], MaxSize, out bool fits));
        Assert.True(fits);
        Assert.Equal(1, MarkedRegion.MarkCells([(2, 0), (30, 0)], MaxSize, out fits));
        Assert.False(fits);
        Assert.Equal(0, MarkedRegion.MarkCells([], MaxSize, out fits));
        Assert.True(fits);
        Assert.Equal(3, MarkedRegion.CellCount);
    }

    [Fact]
    public void UnmarkingShrinksTheBounds()
    {
        _ = MarkedRegion.Mark(new Area(0, 0, 4, 2), MaxSize);

        Assert.Equal(4, MarkedRegion.Unmark(new Area(2, -5, 10, 10)));
        Assert.Equal(new Area(0, 0, 2, 2), MarkedRegion.Bounds);
        Assert.Equal(1, MarkedRegion.UnmarkCells([(0, 0), (9, 9)]));
        Assert.Equal(0, MarkedRegion.Unmark(new Area(50, 50, 2, 2)));
    }

    [Fact]
    public void AClearedRegionCanBeMarkedAgainUntilLoggingOut()
    {
        _ = MarkedRegion.Mark(new Area(3, 4, 2, 2), MaxSize);
        MarkedRegion.Clear();

        Assert.True(MarkedRegion.IsEmpty);
        Assert.True(MarkedRegion.CanRestore);
        Assert.Equal(4, MarkedRegion.Restore());
        Assert.Equal(new Area(3, 4, 2, 2), MarkedRegion.Bounds);
        Assert.Equal(0, MarkedRegion.Restore());

        MarkedRegion.Reset();
        Assert.False(MarkedRegion.CanRestore);
    }

    [Fact]
    public void CellsShareTheirCornersAndRowsCoverEachCellOnce()
    {
        _ = MarkedRegion.MarkCells([(0, 0), (1, 0), (3, 0), (1, 1)], MaxSize, out _);

        Assert.Equal(12, MarkedRegion.Vertices().Count);
        Assert.Equal([new Area(0, 0, 2, 1), new Area(3, 0, 1, 1), new Area(1, 1, 1, 1)], MarkedRegion.Rows());
        Assert.Equal(MarkedRegion.CellCount, MarkedRegion.Rows().Sum(row => row.SizeX * row.SizeZ));
    }
}
