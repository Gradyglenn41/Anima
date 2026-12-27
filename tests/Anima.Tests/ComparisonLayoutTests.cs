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

    [Fact]
    public void MipIsPreviewOnlyAndTruncationCannotSupplyPixels()
    {
        // An 8x8 BC1 top level followed by one 4x4 block with a red endpoint.
        byte[] bytes = new byte[168];
        void Field(int index, int value) => BitConverter.GetBytes(value).CopyTo(bytes, index);
        "DDS "u8.CopyTo(bytes);
        Field(4, 124);
        Field(8, 0xa1007);
        Field(12, 8);
        Field(16, 8);
        Field(20, 32);
        Field(28, 2);
        Field(76, 32);
        Field(80, 4);
        "DXT1"u8.CopyTo(bytes.AsSpan(84));
        Field(108, 0x401008);
        Field(160, 0xf800);
        string home = Directory.CreateTempSubdirectory().FullName;
        try
        {
            File.WriteAllBytes(Path.Combine(home, "road.dds"), bytes);
            var small = Preview.Load("road.dds", home, null, target: 4);
            var large = Preview.Load("road.dds", home, null, target: 8);
            Assert.Equal(4, small.Image!.PixelWidth);
            Assert.Equal(8, large.Image!.PixelWidth);
            byte[] pixels = new byte[64];
            small.Image.CopyPixels(pixels, 16, 0);
            Assert.True(pixels[2] >= 248);
            Assert.Equal(large.Sample, small.Sample);
            Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)), small.Sample.Sha256);
            Assert.Throws<InvalidDataException>(() => DdsPreview.Level(bytes[..167], 4, out _));
            using var cancel = new CancellationTokenSource();
            cancel.Cancel();
            Assert.Throws<OperationCanceledException>(() => Preview.Load("road.dds", home, null, token: cancel.Token));
        }
        finally { Directory.Delete(home, true); }
    }

    [Theory]
    [InlineData(850, 6, false, 1024)]
    [InlineData(5000, 6, false, 2048)]
    [InlineData(5000, 6, true, 4096)]
    [InlineData(5000, 2, true, 8192)]
    public void TargetTracksPixelDemandAndBounds(int pixels, int panes, bool zoom, int expected) =>
        Assert.Equal(expected, DdsPreview.Target(pixels, panes, zoom));
}
