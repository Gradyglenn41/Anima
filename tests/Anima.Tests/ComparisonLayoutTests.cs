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
}
