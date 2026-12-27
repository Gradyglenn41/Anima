namespace Anima.Tests;

public sealed class TextureSetTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory().FullName;
    private const string Road = @"textures\roads\rock";
    private string Base => Path.Combine(root, "current");
    private string Pack => Path.Combine(root, "pack");
    public void Dispose() => Directory.Delete(root, true);

    private static string Put(string root, string key, string value = "color")
    {
        string path = Path.Combine(root, key + ".dds");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, value);
        return path;
    }

    public TextureSetTests()
    {
        Put(Base, Road);
        Put(Base, Road + "_n", "normal");
        Put(Pack, Road.ToUpperInvariant());
        Put(Pack, Road + "_n", "replacement");
    }

    private TextureSet[] Group() => TextureSet.Group(TextureSource.Index([new(Pack)]));

    [Fact]
    public void DirectoryAndUnknownSuffixArePartOfIdentity()
    {
        Put(Pack, @"textures\armor\rock");
        Put(Pack, Road + "_odd");
        var rows = Group();
        Assert.Equal(3, rows.Length);
        Assert.Equal(2, rows.Single(r => r.Key == Road).Members(rows[1].Sources[1]).Count());
        Assert.Equal("Armor", rows[0].Category);
    }

    [Fact]
    public void MatchingBaseNeedsMatchingNormalAndMembership()
    {
        var row = Group().Single();
        var baseline = row.Read(Base, 0);
        row.Accept(baseline);
        var first = row.Read(Base, 1);
        row.Accept(first);
        Assert.True(row.NormalDiffers(first));
        Assert.False(baseline.Duplicate(first));
        Put(Pack, Road + "_n", "normal");
        var next = row.Read(Base, 1);
        row.Accept(next);
        Assert.True(row.Changed);
        Assert.True(baseline.Duplicate(next));
        Put(Pack, Road + "_s");
        Assert.False(baseline.Duplicate(Group().Single().Read(Base, 1)));
    }

    [Fact]
    public void IncompleteMapsNeverBorrowOrCollapse()
    {
        var normal = Put(Pack, Road + "_n");
        using (File.Open(normal, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var row = Group().Single();
            var broken = row.Read(Base, 1);
            Assert.Equal("Unreadable", broken.Warning);
            Assert.Single(broken.Included);
            Assert.False(broken.Duplicate(broken));
        }
        Put(Pack, Road + "_msn");
        var competing = Group().Single().Read(Base, 1);
        Assert.Equal("Ambiguous", competing.Warning);
        Assert.Equal(Road + ".dds", competing.Included.Single().Key);
        File.Delete(normal);
        File.Delete(Path.Combine(Pack, Road + "_msn.dds"));
        Assert.Equal("Missing normal", Group().Single().Read(Base, 1).Warning);
        normal = Put(Pack, Road + "_n");
        File.Delete(Path.Combine(Pack, Road + ".dds"));
        Assert.Equal("Normal only", Group().Single().Read(Base, 1).Warning);
        var single = TextureSet.Group(TextureSource.Index([new(normal, Road + "_n.dds")])).Single();
        Assert.Equal("Unchecked siblings", single.Read(Base, 1).Warning);
    }

    [Fact]
    public void HistoryRestoresWholePickAndProtectsExceptions()
    {
        var row = Group().Single();
        var baseline = row.Read(Base, 0);
        var pack = row.Read(Base, 1);
        var review = new Review();
        review.Pick(Road, pack, baseline, 1);
        var first = review.Get(Road)!;
        Assert.Equal(2, first.Included().Count);
        Assert.All(first.Included().Values, d => Assert.Equal(Pack, d.Source?.Origin));
        Assert.Equal(Road, review.Move(false));
        Assert.Null(review.Get(Road));
        review.Move(true);
        Assert.Equal(first, review.Get(Road));
        string normal = Road + "_n.dds";
        review.Override(Road, normal, new("Exception", baseline.Source, baseline.Maps[normal]));
        review.Pick(Road, pack, baseline, 2);
        Assert.Equal(Base, review.Get(Road)!.Included()[normal].Source?.Origin);
        review.ToggleLock(Road);
        review.Pick(Road, baseline, baseline, 3);
        Assert.Equal(2, review.Get(Road)?.Generation);
        Put(Pack, Road, "changed");
        row.Accept(row.Read(Base, 1));
        Assert.True(row.Stale(first));
    }

    [Fact]
    public void NormalOverrideReplacesConflictingRoleAndDefaultsStayPending()
    {
        var row = Group().Single();
        var baseline = row.Read(Base, 0);
        var pack = row.Read(Base, 1);
        var review = new Review();
        review.Apply([Road], pack.Source);
        Assert.True(review.Get(Road)?.Pending);
        Assert.Empty(review.Get(Road)!.Included());
        review.Pick(Road, pack, baseline, 1);
        var other = new Provider(7, "other.bsa", "bsa");
        var member = new Sample(7, "visible", 10, "test", Member: "Textures/Roads/Rock_msn.dds");
        review.Override(Road, Road + "_msn.dds", new("Exception", other, member));
        review.Apply([Road], baseline.Source);
        var maps = review.Get(Road)!.Included();
        Assert.Equal(2, maps.Count);
        Assert.Equal(member.Member, maps[Road + "_msn.dds"].Reviewed?.Member);
        Assert.False(maps.ContainsKey(Road + "_n.dds"));
        review.Move(false);
        Assert.Equal(pack.Source, review.Get(Road)!.Included()[Road + "_n.dds"].Source);
    }

    [Fact]
    public void CanceledReadLeavesResultsAloneAndAddingProviderDoesNotReadItsFiles()
    {
        var row = Group().Single();
        Assert.Throws<OperationCanceledException>(() => row.Read(Base, 1, new CancellationToken(true)));
        Assert.Empty(row.Results);
        var one = TextureSource.Index([new(Pack)]);
        var two = TextureSource.Index([new(Base)], one.Count);
        var added = TextureSet.Group(one.Concat(two)).Single();
        added.Accept(added.Read(Base, 1));
        Assert.Equal([1, 2], added.Sources.Keys);
        Assert.False(added.Results.ContainsKey(2));
        Assert.Equal(Pack, added.Results[1].Source.Origin);
    }

    [Fact]
    public void EqualCandidateColorsCanConflictWithoutALooseBaseline()
    {
        var row = TextureSet.Group(TextureSource.Index([new(Pack), new(Base)])).Single();
        row.Accept(row.Read(root, 0));
        row.Accept(row.Read(root, 1));
        var second = row.Read(root, 2);
        Assert.Null(row.Results[0].Base);
        Assert.True(row.NormalDiffers(second));
    }

    [Fact]
    public void RefreshKeepsMissingProviderNamesAndOtherPacksAndAllowsRetry()
    {
        Candidate[] inputs = [new(Pack), new(Base)];
        var indexed = TextureSource.Index(inputs);
        var row = TextureSet.Group(indexed).Single();
        var review = new Review();
        review.Pick(Road, row.Read(Base, 1), row.Read(Base, 0), 1);
        var pick = review.Get(Road)!;
        string moved = Pack + "-moved";
        Directory.Move(Pack, moved);

        var unavailable = TextureSource.Refresh(inputs, indexed);
        var refreshed = TextureSet.Group(unavailable).Single();
        Assert.Equal("unavailable", unavailable[0].Provider.Error);
        Assert.Equal("read-error", unavailable[0].Lookup(Road + ".dds").Status);
        Assert.True(refreshed.Stale(pick));
        Assert.True(refreshed.Read(Base, 2).Duplicate(row.Read(Base, 0)));
        Assert.Same(pick, review.Get(Road));

        var relocated = TextureSource.Refresh([new(moved), new(Base)], unavailable);
        Assert.Equal(moved, relocated[0].Provider.Origin);
        Assert.True(TextureSet.Group(relocated).Single().Stale(pick));

        Directory.Move(moved, Pack);
        var retried = TextureSet.Group(TextureSource.Refresh(inputs, unavailable)).Single();
        retried.Accept(retried.Read(Base, 0));
        retried.Accept(retried.Read(Base, 1));
        Assert.True(retried.Resolved(pick));
    }

    [Fact]
    public void MissingMappedFileDoesNotRenumberOrSuppressHealthyInput()
    {
        string file = Put(Pack, Road + "_n");
        Candidate[] inputs = [new(file, Road + "_n.dds"), new(Base)];
        var indexed = TextureSource.Index(inputs);
        File.Delete(file);
        var refreshed = TextureSource.Refresh(inputs, indexed);
        Assert.True(refreshed[0].Contains(Road + "_n.dds"));
        Assert.Null(refreshed[0].Lookup(Road + "_n.dds").Sha256);
        Assert.Equal(2, refreshed[1].Provider.Id);
        Assert.NotNull(refreshed[1].Lookup(Road + ".dds").Sha256);
    }

    [Fact]
    public void OverrideRechecksBothInputsAndExactPreviewBeforeAccepting()
    {
        var row = Group().Single();
        string path = Road + "_n.dds";
        var baseline = row.Read(Base, 0);
        var pack = row.Read(Base, 1);
        var preview = pack.Maps[path];
        Assert.NotNull(row.Recheck(Base, baseline, pack, path, preview));
        Assert.Null(row.Recheck(Base, baseline, pack, path, preview with { Member = "other" }));
        Assert.Null(row.Recheck(Base, baseline, pack, path, preview with { Id = 0 }));
        Put(Pack, Road + "_n", "changed");
        Assert.Null(row.Recheck(Base, baseline, pack, path, preview));
        Assert.Null(row.Recheck(Base, baseline, row.Read(Base, 1), path, preview));
        Put(Pack, Road + "_n", "replacement");
        Put(Base, Road + "_n", "changed baseline");
        Assert.Null(row.Recheck(Base, baseline, pack, path, preview));
        Assert.Null(row.Recheck(Base, baseline, baseline, path, baseline.Maps[path]));
    }

    [Fact]
    public void ExplicitMatchingNormalCompletesSelectionUntilUndoneOrChanged()
    {
        File.Delete(Path.Combine(Pack, Road + "_n.dds"));
        string donor = Path.Combine(root, "normal-pack");
        Put(donor, Road + "_n", "other normal");
        var row = TextureSet.Group(TextureSource.Index([new(Pack), new(donor)])).Single();
        foreach (int id in new[] { 0, 1, 2 }) row.Accept(row.Read(Base, id));
        var review = new Review();
        review.Pick(Road, row.Results[1], row.Results[0], 1);
        Assert.False(row.Resolved(review.Get(Road)!));
        string path = Road + "_n.dds";
        var normal = row.Results[2];
        review.Override(Road, path, new("Exception", normal.Source, normal.Maps[path]));
        var repaired = review.Get(Road)!;
        Assert.True(row.Resolved(repaired));
        Assert.Equal("Missing normal", repaired.Group!.Warning);
        Assert.Equal(donor, repaired.Included()[path].Source!.Origin);
        review.Move(false);
        Assert.False(row.Resolved(review.Get(Road)!));
        review.Move(true);
        Assert.True(row.Resolved(review.Get(Road)!));
        review.Override(Road, path, null);
        Assert.False(row.Resolved(review.Get(Road)!));
        Put(donor, Road + "_n", "updated normal");
        row.Accept(row.Read(Base, 2));
        Assert.True(row.Stale(repaired));
        Assert.False(row.Resolved(repaired));
    }

    [Fact]
    public void ConflictingNormalTypeAndUncheckedOverrideRemainPending()
    {
        var row = Group().Single();
        var baseline = row.Read(Base, 0);
        var pack = row.Read(Base, 1);
        var review = new Review();
        review.Pick(Road, pack, baseline, 1);
        var path = Road + "_n.dds";
        review.Override(Road, Road + "_msn.dds", new("Exception", baseline.Source, baseline.Maps[path]));
        Assert.Equal("Check normal type", review.Get(Road)!.SelectionWarning);
        review.Override(Road, path, new("Exception", baseline.Source, new(0, "read-error")));
        Assert.Equal("Unchecked override", review.Get(Road)!.SelectionWarning);
    }
}
