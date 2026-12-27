using Mutagen.Bethesda.Archives;
using Noggog;

namespace Anima.Tests;

public class ArchiveTests
{
    private const string Road = @"textures\road.dds";

    private sealed class Member(string path, params byte[] bytes) : IArchiveFile
    {
        public int Reads { get; private set; }
        public string Path => path;
        public uint Size => (uint)bytes.Length;
        public Stream AsStream()
        {
            Reads++;
            return new MemoryStream(bytes, writable: false);
        }
        public byte[] GetBytes() => throw new NotSupportedException();
        public ReadOnlySpan<byte> GetSpan() => throw new NotSupportedException();
        public ReadOnlyMemorySlice<byte> GetMemorySlice() => throw new NotSupportedException();
    }

    private static TextureSource Archive(int id, params Member[] entries)
    {
        var source = new TextureSource(new(id, "fixture.bsa", "bsa"));
        source.IndexMembers(() => entries);
        return source;
    }

    [Fact]
    public void ExplicitOrderStreamsOnlyTheSelectedMember()
    {
        var first = new Member("Textures/Road.dds", 1);
        var second = new Member(Road, 2, 3);
        var other = new Member("custom.dds", 5);
        var a = Archive(-1, first, other);
        var b = Archive(-2, second);
        Assert.Equal(0, first.Reads);
        var winner = Comparison.LookupStack(Road, [a, b]);
        Assert.Equal(-2, winner.Id);
        Assert.Equal(2L, winner.Size);
        Assert.Equal(0, first.Reads);
        Assert.Equal(1, second.Reads);
        var reversed = Comparison.LookupStack(Road, [b, a]);
        Assert.Equal(-1, reversed.Id);
        Assert.Equal(first.Path, reversed.Member);
        Assert.NotEqual(winner.Sha256, reversed.Sha256);
        Assert.Equal("unresolved", Comparison.LookupStack("absent.dds", [b, a]).Status);
        Assert.Equal(0, other.Reads);
    }

    [Fact]
    public void CollidingNamesNeverFallThroughToLowerPriority()
    {
        var a = Archive(-1, new Member(Road, 1));
        var b = Archive(-2, new Member(Road, 2), new Member("Textures/ROAD.dds", 3));
        Assert.Equal("ambiguous", Comparison.LookupStack(Road, [a, b]).Status);
    }

    [Theory]
    [InlineData(@"..\outside.dds")]
    [InlineData(@"C:\outside.dds")]
    [InlineData("textures/aux.dds")]
    [InlineData("textures/road.dds:secret.dds")]
    public void UnsafeMemberInvalidatesIndex(string name)
    {
        var member = new Member(name, 1);
        var source = Archive(1, new Member(Road), member);
        Assert.Empty(source.Paths);
        Assert.Equal("read-error", source.Lookup(Road).Status);
        Assert.Equal(0, member.Reads);
    }

    [Fact]
    public void DiscoverySeparatesIniImplicitAndEnabledEvidence()
    {
        var temp = Directory.CreateTempSubdirectory();
        try
        {
            var data = temp.CreateSubdirectory("Data");
            foreach (string file in new[] { "Extra.esl", "B.esp", "A.esp", "Core.bsa", "Extra.bsa",
                "B - Textures.bsa", "A.bsa", "Unused.bsa" })
                File.WriteAllText(Path.Combine(data.FullName, file), "");
            File.WriteAllText(Path.Combine(temp.FullName, "Skyrim.ccc"), "Extra.esl");
            string ini = Path.Combine(temp.FullName, "Skyrim.ini");
            File.WriteAllText(ini, "[Archive]\nsResourceArchiveList=Core.bsa\n");
            var evidence = GameArchiveEvidence.Discover(data.FullName, ini, new("partial", ["B.esp", "A.esp"]));
            Assert.Equal(["Core.bsa"], evidence.Ini);
            Assert.Equal(["Extra.bsa"], evidence.Implicit);
            Assert.Equal(["B - Textures.bsa", "A.bsa"], evidence.Enabled);
            Assert.DoesNotContain("Unused.bsa", evidence.Names());
            Assert.Empty(GameArchiveEvidence.Discover(data.FullName, ini, new("uncertain", ["B.esp"])).Enabled);
        }
        finally { temp.Delete(true); }
    }

    [Fact]
    public void RevalidationChecksExactArchiveMemberAndMembership()
    {
        var original = Archive(1, new Member(Road, 1), new Member(@"textures\road_n.dds", 2));
        original.Identify(Guid.NewGuid());
        var row = TextureSet.Group([original]).Single();
        var choice = new Decision("Selected", original.Provider, Group: row.Read("", 1));
        foreach (var changed in new[]
        {
            Archive(2, new Member(Road, 1)),
            Archive(2, new Member(Road, 1), new Member("Textures/Road_N.dds", 2))
        })
        {
            changed.Identify(original.Provider.Reference);
            var current = TextureSet.Group([changed]).Single();
            current.Accept(current.Read("", 2));
            Assert.True(current.Stale(choice));
        }
    }

    [Fact]
    public void CompanionCollisionIsAmbiguousAndReviewRequiresExactMember()
    {
        var source = Archive(1, new Member("Textures/Road.dds", 7),
            new Member("Textures/Road_N.dds", 8), new Member("textures/road_n.dds", 9));
        Assert.Equal("ambiguous", source.Companion(Road, true));
        byte[]? data = null;
        var sample = source.Lookup(Road, bytes => data = bytes);
        Assert.Equal(new byte[] { 7 }, data);
        Assert.Equal("Textures/Road.dds", sample.Member);
        var decision = new Decision("Selected", source.Provider, sample);
        Assert.False(Review.Matches(decision, source.Provider, sample with { Member = Road }));
    }

    [Fact]
    public void StreamingCopyPreservesExactMemberAndHonorsCancellation()
    {
        var member = new Member("Textures/Road.dds", 2, 7, 9);
        var unused = new Member("other.dds", 5);
        var source = Archive(1, member, unused);
        using var output = new MemoryStream();
        var result = source.Lookup(Road, output: output);
        Assert.Equal(member.Path, result.Member);
        Assert.Equal(new byte[] { 2, 7, 9 }, output.ToArray());
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(output.ToArray())), result.Sha256);
        Assert.Equal(0, unused.Reads);
        Assert.Throws<OperationCanceledException>(() =>
            source.Lookup(Road, output: output, token: new CancellationToken(true)));
        Assert.Equal(3L, output.Length);
    }
}
