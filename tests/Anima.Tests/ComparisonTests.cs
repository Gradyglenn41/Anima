using System.Text.Json;

namespace Anima.Tests;

public sealed class ComparisonTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("Comparison ").FullName;
    private string Base => Path.Combine(root, "base");
    private string A => Path.Combine(root, "A");
    private string B => Path.Combine(root, "B");
    private const string Road = @"textures\road.dds";

    public ComparisonTests() => Directory.CreateDirectory(Base);
    public void Dispose() => Directory.Delete(root, true);

    private static string Put(string directory, string path, string text = "abc")
    {
        string file = Path.Combine(directory, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
        return file;
    }

    [Fact]
    public void SortedUnionKeepsProvidersAndReadsOnlyCandidatePaths()
    {
        Put(Base, "ignored.dds");
        Put(Base, Road);
        Put(A, "Textures/ROAD.DDS");
        Put(A, "custom.dds");
        Put(B, Road);
        Put(B, "textures/road_n.dds");
        var report = Comparison.Compare(Base, false, [new(B), new(A)]);
        Assert.Equal([B, A], report.Sources.Select(s => s.Origin));
        Assert.Equal(["custom.dds", Road, @"textures\road_n.dds"], report.Textures.Select(t => t.Path));
        var custom = report.Textures[0];
        Assert.Equal("unresolved", custom.Baseline.Status);
        Assert.Equal("missing", custom.Candidates[0].Status);
        Assert.Equal("uncompared", custom.Candidates[1].Status);
        var road = report.Textures[1];
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", road.Baseline.Sha256);
        Assert.All(road.Candidates, c => Assert.Equal("identical", c.Status));
        Assert.Equal([1, 2], road.Candidates.Select(c => c.Id));
        Assert.Null(road.Candidates[0].Warning);
        Assert.Equal("missing-normal", road.Candidates[1].Warning);
        Assert.Equal("normal", report.Textures[2].Role);
    }

    [Fact]
    public void SameNameEditAffectsOnlyThatProvider()
    {
        Put(Base, Road);
        Put(A, Road);
        Put(B, Road);
        TextureRow Read() => Assert.Single(Comparison.Compare(Base, false, [new(A), new(B)]).Textures);
        var before = Read();
        Put(A, Road, "xyz");
        var after = Read();
        Assert.Equal("different", after.Candidates[0].Status);
        Assert.NotEqual(before.Candidates[0].Sha256, after.Candidates[0].Sha256);
        Assert.Equal(before.Candidates[1], after.Candidates[1]);
        Assert.Equal(before.Baseline, after.Baseline);
    }

    [Fact]
    public void ExplicitMappingUsesOnlyTheRequestedDds()
    {
        Put(Path.Combine(Base, "Data"), Road);
        Put(A, "other.dds");
        var file = Put(A, "single.dds");
        string[] args = ["compare", "--source", file, "--path", "Textures/Road.dds", "--game-root", Base];
        string Run()
        {
            using var output = new StringWriter();
            Assert.Equal(0, Program.Run(args, output, TextWriter.Null));
            return output.ToString();
        }
        var text = Run();
        Assert.Equal(text, Run());
        using var json = JsonDocument.Parse(text);
        var row = Assert.Single(json.RootElement.GetProperty("textures").EnumerateArray());
        Assert.Equal("identical", row.GetProperty("candidates")[0].GetProperty("status").GetString());
    }

    [Fact]
    public void MissingAndAmbiguousMapsAreLocal()
    {
        Put(A, Road);
        Put(A, "textures/road_n.dds");
        Put(A, "textures/road_msn.dds");
        Put(A, "extra_g.dds");
        var report = Comparison.Compare(Base, false, [new(A)]);
        Assert.Equal("missing-base", report.Textures[0].Candidates[0].Warning);
        Assert.Equal("ambiguous-normal", report.Textures[1].Candidates[0].Warning);
    }

    [Fact]
    public void LockedFileDoesNotHideOtherResults()
    {
        Put(Base, Road);
        Put(A, Road);
        using var held = File.Open(Put(B, Road), FileMode.Open, FileAccess.Read, FileShare.None);
        var report = Comparison.Compare(Base, false, [new(A), new(B)]);
        Assert.True(report.HasErrors);
        Assert.Equal("identical", report.Textures[0].Candidates[0].Status);
        Assert.Equal("read-error", report.Textures[0].Candidates[1].Status);
    }

    [Fact]
    public void BrokenArchiveDoesNotPreventLooseComparison()
    {
        Put(Base, Road);
        Put(A, Road);
        Put(A, "nested/invalid.bsa", "invalid");
        var report = Comparison.Compare(Base, false, [new(A)]);
        Assert.True(report.HasErrors);
        Assert.Equal(1, report.Sources[1].Parent);
        Assert.Equal("archive-index-error", report.Sources[1].Error);
        Assert.Equal("identical", report.Textures[0].Candidates[0].Status);
        Assert.Equal("read-error", report.Textures[0].Candidates[1].Status);
    }

    [Fact]
    public void LooseBaselineWinsWithoutIndexingAndOnlyFilterNormalizes()
    {
        Put(Base, Road);
        Put(Base, "broken.bsa", "invalid");
        Put(A, Road);
        Put(A, "extra.dds");
        var report = Comparison.Compare(Base, false, [new(A)], "Textures/ROAD.DDS", ["broken.bsa"]);
        Assert.False(report.HasErrors);
        Assert.Equal("identical", Assert.Single(report.Textures).Candidates[0].Status);
        Assert.Throws<ArgumentException>(() => Comparison.Compare(Base, false, [new(A)], Road, ["../escape.bsa"]));
        Assert.Throws<ArgumentException>(() => Comparison.Compare(Base, true, [new(A)], Road, ["broken.bsa"]));
    }

    [Fact]
    public void RejectsMissingMappingsAndInvalidOptions()
    {
        string file = Put(A, Road);
        int Run(params string[] args) => Program.Run(["compare", .. args], TextWriter.Null, TextWriter.Null);
        Assert.Equal(2, Run("--base", Base, "--source", file));
        Assert.Equal(2, Run("--path", Road));
        Assert.Equal(2, Run("--base", Base, "--game-root", A, "--source", A));
        Assert.Equal(2, Run("--source", file, "--path", "../road.dds", "--base", Base));
        Assert.Equal(2, Run("--base", Base));
    }

    [Fact]
    public void ExplicitMissIsReportedSeparatelyFromUnresolvedBaseline()
    {
        Put(A, Road);
        using var error = new StringWriter();
        using var output = new StringWriter();
        string[] args = ["compare", "--base", Base, "--source", A, "--only"];
        Assert.Equal(0, Program.Run([.. args, "absent.dds"], output, error));
        Assert.Contains("No matching candidate", error.ToString());
        using var json = JsonDocument.Parse(output.ToString());
        Assert.Equal(0, json.RootElement.GetProperty("textures").GetArrayLength());
        error.GetStringBuilder().Clear();
        Assert.Equal(0, Program.Run([.. args, Road], TextWriter.Null, error));
        Assert.Equal("", error.ToString());
    }

    [Fact]
    public void VerificationRequiresReadableCompanionInSameProvider()
    {
        string file = Put(A, Road);
        string normal = Put(A, "textures/road_n.dds");
        Put(B, Road);
        var indexed = TextureSource.Index([new(A), new(B), new(file, Road)]);
        Assert.Equal("unchecked", indexed[0].Companion(Road));
        Assert.Equal("unchecked", indexed[2].Companion(Road, true));
        Assert.Equal("missing", indexed[1].Companion(Road, true));
        using (File.Open(normal, FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.Equal("unreadable", indexed[0].Companion(Road, true));
        Assert.Equal("verified", indexed[0].Companion(Road, true));
        Put(A, "textures/road_msn.dds");
        Assert.Equal("ambiguous", TextureSource.Index([new(A)])[0].Companion(Road, true));
    }

    [Fact]
    public void ReviewTracksBytesAndSourceThroughReindex()
    {
        Put(A, Road);
        Put(B, Road);
        var source = TextureSource.Index([new(A)])[0];
        byte[]? bytes = null;
        var sample = source.Lookup(Road, b => bytes = b);
        Assert.Equal("abc"u8.ToArray(), bytes);
        var decision = new Decision("Selected", source.Provider, sample);
        var again = TextureSource.Index([new(B), new(A)], 4);
        Assert.Equal(6, again[1].Provider.Id);
        Assert.False(Review.Matches(decision, again[0].Provider, again[0].Lookup(Road)));
        Assert.True(Review.Matches(decision, again[1].Provider, again[1].Lookup(Road)));
        Put(A, Road, "xyz");
        Assert.False(Review.Matches(decision, again[1].Provider, again[1].Lookup(Road)));
    }

    [Fact]
    public void DefaultsRespectExplicitDeferredExcludedAndLockedPaths()
    {
        var review = new Review();
        var a = new Provider(1, A, "folder");
        var b = new Provider(2, B, "folder");
        review.Choose(Road, new("Selected", a, new(1, "visible", 3, "abc")));
        review.Choose("later", new("Deferred"));
        review.ToggleExclusion("skip", b);
        review.Apply(["locked", "open"], a);
        review.ToggleLock("locked");
        review.Choose("locked", null);
        review.Apply([Road, "later", "skip", "locked", "open"], b);
        Assert.Equal(a, review.Get(Road)?.Source);
        Assert.Equal("Deferred", review.Get("later")?.Action);
        Assert.Null(review.Get("skip"));
        Assert.Equal(a, review.Get("locked")?.Source);
        Assert.Equal(b, review.Get("open")?.Source);
        Assert.Null(review.Get("open")?.Reviewed);
        review.ToggleLock("locked");
        review.Choose("locked", null);
        Assert.Null(review.Get("locked"));
    }

    [Fact]
    public void PreviewUsesOpaqueRgbAndDoesNotReusePixelsOnFailure()
    {
        // Single 4x4 BC1 block with every texel pointing at a red RGB565 endpoint.
        var bytes = new byte[136];
        void Field(int offset, uint value) => BitConverter.GetBytes(value).CopyTo(bytes, offset);
        "DDS "u8.CopyTo(bytes);
        Field(4, 124);
        Field(8, 0x81007);
        Field(12, 4);
        Field(16, 4);
        Field(20, 8);
        Field(76, 32);
        Field(80, 4);
        "DXT1"u8.CopyTo(bytes.AsSpan(84));
        Field(108, 0x1000);
        Field(128, 0xf800);
        string file = Put(Base, Road);
        File.WriteAllBytes(file, bytes);
        var preview = Viewer.Preview.Load(Road, Base, null);
        Assert.NotNull(preview.Image);
        Assert.True(preview.Image.IsFrozen);
        byte[] pixels = new byte[64];
        preview.Image.CopyPixels(pixels, 16, 0);
        Assert.Equal(0, pixels[0]);
        Assert.True(pixels[2] >= 248);
        Field(16, 16384);
        File.WriteAllBytes(file, bytes);
        var unsupported = Viewer.Preview.Load(Road, Base, null);
        Assert.Null(unsupported.Image);
        Assert.Contains("Unsupported", unsupported.Detail);
        Put(Base, Road, "broken");
        Assert.Null(Viewer.Preview.Load(Road, Base, null).Image);
    }
}
