using Anima.Viewer;

namespace Anima.Tests;

public class ComparisonLayoutTests
{
    [Theory]
    [InlineData(2, 2, 1)]
    [InlineData(3, 3, 1)]
    [InlineData(4, 2, 2)]
    [InlineData(5, 3, 2)]
    [InlineData(6, 3, 2)]
    public void LayoutKeepsCurrentAndAllProvidersReachable(int panes, int columns, int rows)
    {
        Assert.Equal((columns, rows), ProviderColumns.Grid(panes));
        int[] available = [1, 2, 3, 4, 5, 6, 7];
        var pages = ProviderColumns.Pages(available, [5, 2, 6], 3, 0, panes);
        Assert.Equal(3, pages[0][1]);
        Assert.All(pages, page =>
        {
            Assert.Equal(0, page[0]);
            Assert.InRange(page.Length, 2, panes);
            if (panes > 2) Assert.Equal(3, page[1]);
        });
        Assert.Equal(available, pages.SelectMany(p => p.Skip(1)).Distinct().Order());
        Assert.Equal([0, 4], ProviderColumns.Pages(available, [], 3, 4, panes).Single());
    }

    [Fact]
    public void ShortlistUsesReferencesAndNeverRefillsOrHidesCurrent()
    {
        var shortlist = new Shortlist();
        Guid a = Guid.NewGuid(), b = Guid.NewGuid();
        shortlist.Enter("road");
        shortlist.Hidden.UnionWith([Guid.Empty, a]);
        Assert.Equal([0, 2], shortlist.Visible([0, 1, 2], i => i == 1 ? a : b));
        shortlist.Enter("road");
        Assert.Equal([0], shortlist.Visible([0, 2], _ => a));
        shortlist.Enter("hill");
        Assert.Empty(shortlist.Hidden);
    }

    [Fact]
    public void MultiplePinsSurvivePagingAndSmallerLayoutsAllowRotation()
    {
        int[] ids = [1, 2, 3, 4, 5];
        int[] pins = [4, 2];
        var pages = ProviderColumns.Pages(ids, [], pins, 0, 4);
        Assert.All(pages, p => Assert.Equal([0, 4, 2], p.Take(3)));
        Assert.Equal([0, 4, 2], ProviderColumns.Pages(ids, [], pins, 0, 3)[0]);
        Assert.Equal([4, 2, 1, 3, 5], ProviderColumns.Pages(ids, [], pins, 0, 2).Select(p => p[1]));
    }
}
