namespace Anima.Tests;

public sealed class WorkflowTests : IDisposable
{
    private readonly string home = Directory.CreateTempSubdirectory().FullName;
    private string Root => Path.Combine(home, "Current");
    private string Pack => Path.Combine(home, "Candidate");
    private readonly Review review = new();
    private List<TextureSource> sources = [];
    private TextureSet[] rows = [];
    private Candidate[] Inputs => [new(Pack)];

    public void Dispose() => Directory.Delete(home, true);

    private BatchQueue Prepare(int total, int blocked = 0)
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Pack);
        for (int i = 0; i < total; i++)
        {
            File.WriteAllText(Path.Combine(Pack, $"{i:00}.dds"), "base");
            if (i >= blocked) File.WriteAllText(Path.Combine(Pack, $"{i:00}_n.dds"), "normal");
        }
        sources = TextureSource.Index(Inputs);
        ProjectData.Identify(sources);
        rows = TextureSet.Group(sources);
        review.Apply(rows.Select(r => r.Key), sources[0].Provider);
        return new BatchQueue(review, rows, Guid.Empty);
    }

    private Proposal Read(TextureSet row) => Proposal.Read(row, review.Get(row.Key)!, Root, false, false);

    [Fact]
    public void DialogHistoryStopsAtEntryAndLeavesGlobalUndoAndRedoIntact()
    {
        var queue = Prepare(7);
        review.ToggleLock("06");
        var history = new Review.BatchHistory(review);
        Assert.False(history.CanUndo);
        Assert.Null(history.Move(false));
        Assert.True(review.Approve(queue.Page(BatchLane.Pending).Select(Read).ToArray(), 1));
        Assert.Equal("00", history.Move(false));
        Assert.Equal(6, queue.Rows(BatchLane.Pending).Length);
        Assert.Null(history.Move(false));
        Assert.True(review.Get("06")!.Locked);
        Assert.Equal("00", history.Move(true));
        Assert.Null(history.Move(true));

        Assert.Equal("00", review.Move(false));
        var reopened = new Review.BatchHistory(review);
        Assert.False(reopened.CanRedo);
        Assert.Null(reopened.Move(true));
        Assert.Equal("00", review.Move(true));
        Assert.Equal("00", review.Move(false));
        Assert.Equal("06", review.Move(false));
        Assert.False(review.Get("06")!.Locked);
    }

    [Fact]
    public void ApprovalFromMiddleContinuesForwardThenWrapsToSkippedCards()
    {
        var queue = Prepare(15);
        var middle = queue.Page(BatchLane.Pending, queue.Position(rows[6]));
        review.Postpone("11");
        Assert.True(review.Approve(middle.Take(5).Select(Read).ToArray(), 1));
        var tail = queue.Page(BatchLane.Pending, queue.After(middle[^1].Key));
        Assert.Equal(["12", "13", "14"], tail.Select(r => r.Key).ToArray());
        Assert.True(review.Approve(tail.Select(Read).ToArray(), 1));
        var first = queue.Page(BatchLane.Pending, queue.After(tail[^1].Key));
        Assert.Equal("00", first[0].Key);
        Assert.True(review.Approve(first.Select(Read).ToArray(), 1));
        Assert.Null(queue.After(first[^1].Key));
        Assert.Single(queue.Rows(BatchLane.Deferred));
    }

    [Fact]
    public void RetryWithChangedScopeRetainsHoldsAndRecoversOnReopen()
    {
        var queue = Prepare(3, 1);
        review.Block(Read(rows[0]));
        review.Postpone("01");
        BatchCursor[] shown = [queue.Position(rows[0])];
        File.WriteAllText(Path.Combine(Pack, "00_n.dds"), "fixed");
        File.WriteAllText(Path.Combine(Pack, "03.dds"), "unrelated");
        var fresh = TextureSet.Group(TextureSource.Refresh(Inputs, sources));
        Assert.Null(queue.RetryAfterRefresh(fresh, Guid.Empty, shown));
        Assert.Null(queue.RetryAfterRefresh(rows, Guid.NewGuid(), shown));
        Assert.Equal(BatchLane.Blocked, review.Get("00")!.Lane);
        var reopened = new BatchQueue(review, fresh, Guid.Empty);
        var retried = reopened.RetryAfterRefresh(fresh, Guid.Empty, shown);
        Assert.NotNull(retried);
        Assert.Equal("00", retried.Page(BatchLane.Pending)[0].Key);
        Assert.Null(Read(fresh[0]).Blocker);
        Assert.True(review.Get("00")!.Pending);
        Assert.Equal(BatchLane.Deferred, review.Get("01")!.Lane);
        Assert.Null(review.Get("03"));
    }

    [Fact]
    public void FullBlockedPageAndMixedPagesDoNotRepeat()
    {
        var queue = Prepare(46, 10);
        HashSet<string> seen = [];
        int pages = 0;
        while (queue.Page(BatchLane.Pending) is { Length: > 0 } page)
        {
            pages++;
            var cards = page.Select(Read).ToArray();
            foreach (var card in cards)
            {
                Assert.True(seen.Add(card.Key));
                review.Block(card);
            }
            var ready = cards.Where(c => c.Blocker == null).ToArray();
            if (ready.Length > 0) Assert.True(review.Approve(ready, 1));
        }
        Assert.Equal(8, pages);
        Assert.Equal(46, seen.Count);
        Assert.Equal(10, queue.Rows(BatchLane.Blocked).Length);
        Assert.Equal(36, review.Snapshot.Decisions.Values.Count(d => d.Group != null));
        review.Move(false);
        Assert.Equal(4, queue.Rows(BatchLane.Pending).Length);
        review.Move(true);
        Assert.Empty(queue.Rows(BatchLane.Pending));
    }

    [Fact]
    public void SavedBookmarkAndHoldsFollowProposalIdentity()
    {
        var queue = Prepare(10, 1);
        review.Block(Read(rows[0]));
        review.Postpone("01");
        review.Apply(["00", "01"], sources[0].Provider, "Folder only");
        Assert.Equal("Provider", review.Get("01")!.Scope);
        var view = ProjectView.Start with { Batch = queue.Position(rows[6]) };
        var data = ProjectData.Capture("Example", Root, false, sources, Inputs, review.Snapshot, view, 1, rows);
        var path = Path.Combine(home, "Trial.anima.json");
        ProjectFile.Save(path, data, null);
        var reopened = ProjectFile.Read(path).Data.Open();
        var restored = new BatchQueue(reopened.Review, reopened.Rows, Guid.Empty);
        Assert.Equal("06", restored.Page(BatchLane.Pending, reopened.Data.View.Batch)[0].Key);
        Assert.Equal("02", restored.Page(BatchLane.Pending, new("06", Guid.NewGuid()))[0].Key);
        Assert.Equal("00", Assert.Single(restored.Rows(BatchLane.Blocked)).Key);
        Assert.Equal("01", Assert.Single(restored.Rows(BatchLane.Deferred)).Key);
        File.WriteAllText(Path.Combine(Pack, "00_n.dds"), "fixed");
        reopened.Review.Retry(["00"]);
        Assert.True(reopened.Review.Get("00")!.Pending);
        var repaired = ProjectData.Capture("Example", Root, false, sources, Inputs,
            reopened.Review.Snapshot, view, 1, rows).Open();
        Assert.Null(Proposal.Read(repaired.Rows[0], repaired.Review.Get("00")!, Root, false, false).Blocker);
        Assert.True(repaired.Review.Get("01")!.Deferred);
    }

    [Fact]
    public void UndoOfApprovalKeepsNewlyEncounteredBlockers()
    {
        var queue = Prepare(7);
        Assert.True(review.Approve(queue.Page(BatchLane.Pending).Select(Read).ToArray(), 1));
        review.Block(Read(rows[6]) with { Blocker = "Preview changed or unreadable" });
        review.Move(false);
        Assert.Equal(6, queue.Rows(BatchLane.Pending).Length);
        Assert.Single(queue.Rows(BatchLane.Blocked));
        review.Move(true);
        Assert.Empty(queue.Rows(BatchLane.Pending));
    }

    [Theory]
    [InlineData("00_n.dds", false)]
    [InlineData("00_g.dds", false)]
    [InlineData("00.dds", true)]
    public void ApprovalRejectsAChangedPage(string file, bool baseline)
    {
        var queue = Prepare(7);
        var page = queue.Page(BatchLane.Pending).Select(Read).ToArray();
        Assert.True(BatchQueue.Recheck(page, Root, false, false, Inputs, sources));
        File.WriteAllText(Path.Combine(baseline ? Root : Pack, file), "changed");
        Assert.False(BatchQueue.Recheck(page, Root, false, false, Inputs, sources));
        Assert.False(review.Approve(rows.Select(Read).ToArray(), 1));
        review.Postpone("01");
        Assert.False(review.Approve(page, 1));
        Assert.All(review.Snapshot.Decisions.Values, d => Assert.True(d.Pending));
    }

    [Fact]
    public void SevenNewCityAlternativesDisplaceRoadColumnsAndKeepPinAndFilter()
    {
        Prepare(7);
        var all = TextureSource.Index(Enumerable.Repeat(new Candidate(Pack), 6));
        ProjectData.Identify(all);
        var city = TextureSet.Group(all.Skip(3));
        review.Apply(city.Select(r => r.Key), all[3].Provider);
        review.ToggleLock(city[0].Key);
        foreach (var row in city) row.AddedSources.Add(all[5].Provider.Reference);
        int[] order = Viewer.ProviderColumns.Rank(city, review, true);
        int[] ids = [1, 2, 3, 4, 5, 6];
        Assert.Equal([4, 6, 5], order);
        var pages = Viewer.ProviderColumns.Pages(ids, order, 0, 0);
        Assert.Equal([0, 4, 6, 5], pages[0]);
        Assert.Equal([0, 1, 2, 3], pages[1]);
        Assert.Equal([0, 2, 4, 6], Viewer.ProviderColumns.Pages(ids, order, 2, 0)[0]);
        Assert.Equal([0, 5], Assert.Single(Viewer.ProviderColumns.Pages(ids, order, 2, 5)));
        Assert.Equal(order, Viewer.ProviderColumns.Rank(city.Reverse().ToArray(), review, true));
        Assert.True(review.Get(city[0].Key)!.Locked);
    }

    [Fact]
    public void ChangedProviderIsVisibleAndExclusionsAreNotPreferred()
    {
        var all = TextureSource.Index(Enumerable.Repeat(new Candidate(Directory.CreateDirectory(Pack).FullName), 5));
        ProjectData.Identify(all);
        var row = new TextureSet("stone");
        foreach (var source in all) row.Sources[source.Provider.Id] = source;
        review.Apply([row.Key], all[2].Provider);
        review.ToggleExclusion(row.Key, all[0].Provider);
        row.ChangedSources.Add(5);
        var order = Viewer.ProviderColumns.Rank([row], review, false);
        Assert.Equal([3, 5, 2, 4], order);
        Assert.Equal([0, 3, 5], Viewer.ProviderColumns.Pages([1, 2, 3, 4, 5], [3, 5], 0, 0)[0]);
    }

    [Fact]
    public void SingleReplacementNeedsVerifiedBytesAndKnownGameWinner()
    {
        Prepare(1);
        var row = rows.Single();
        bool Diff() => Viewer.ReviewFilters.Differs(row, [1], true, false);
        Assert.False(Viewer.ReviewFilters.Competing(row));
        Assert.False(Viewer.ReviewFilters.Scanned(row, 0));
        row.Accept(row.Read(Root, 1));
        Assert.False(Diff());
        row.Accept(row.Read(Root, 0));
        Assert.True(Viewer.ReviewFilters.Scanned(row, 0));
        Assert.False(Diff());
        Assert.True(Viewer.ReviewFilters.Attention(row, [1], null, true, false));
        File.WriteAllText(Path.Combine(Root, "00.dds"), "original");
        row.Accept(row.Read(Root, 0));
        Assert.False(Diff()); // normal may come from an archive
        File.WriteAllText(Path.Combine(Root, "00_n.dds"), "normal");
        row.Accept(row.Read(Root, 0));
        Assert.True(Diff());
        Assert.False(Viewer.ReviewFilters.Differs(row, [1], true, true));
        File.WriteAllText(Path.Combine(Root, "00.dds"), "base");
        row.Accept(row.Read(Root, 0));
        Assert.False(Diff());
        Assert.True(row.Results[1].Duplicate(row.Results[0]));
    }

    [Fact]
    public void CompetitorsCanBeUnscannedOrBlockedAndLegacyScopeStillOpens()
    {
        Prepare(1, 1);
        var row = rows.Single();
        row.Sources[2] = row.Sources[1];
        Assert.True(Viewer.ReviewFilters.Competing(row));
        row.Accept(row.Read(Root, 0));
        row.Accept(row.Read(Root, 1));
        Assert.True(Viewer.ReviewFilters.Scanned(row, 1));
        Assert.False(Viewer.ReviewFilters.Scanned(row, 0));
        Assert.True(Viewer.ReviewFilters.Attention(row, [1], null, false, false));
        Assert.False(Viewer.ReviewFilters.Differs(row, [1], false, false));
        Assert.Equal("All textures", Viewer.ReviewFilters.QueueName("All sets"));
        Assert.Equal("Deferred", Viewer.ReviewFilters.QueueName("Deferred"));
    }

    [Fact]
    public void OpeningCompetitionUsesTheFirstComparisonEvenInAMixedScope()
    {
        var all = TextureSource.Index(Enumerable.Repeat(new Candidate(Directory.CreateDirectory(Pack).FullName), 5));
        ProjectData.Identify(all);
        var road = new TextureSet("road");
        road.Sources[4] = all[3];
        road.Sources[5] = all[4];
        var city = new TextureSet("city");
        foreach (var s in all.Take(3)) city.Sources[s.Provider.Id] = s;
        var order = Viewer.ProviderColumns.Rank([city, road], review, false, road);
        Assert.Equal([4, 5, 1, 2, 3], order);
    }

    private sealed class Reporter : IProgress<string>
    {
        public List<string> Stages { get; } = [];
        public void Report(string value) => Stages.Add(value);
    }

    [Fact]
    public void PlanningReportsFreshIndexAndPreviousOutputWithoutPaths()
    {
        Prepare(2, 1);
        Assert.True(review.Approve([Read(rows[1])], 1));
        var data = ProjectData.Capture("Example", Root, false, sources, Inputs, review.Snapshot,
            ProjectView.Start, 1, rows) with { ProjectId = Guid.NewGuid() };
        string path = Path.Combine(home, "Trial.anima.json");
        ProjectFile.Save(path, data, null);
        var digest = ProjectFile.Read(path).Digest;
        var plan = LooseBuild.Preview(path, digest, null, default);
        LooseBuild.Publish(path, digest, null, plan);
        var progress = new Reporter();
        var next = LooseBuild.Preview(path, digest, null, default, progress);
        Assert.Equal(2, next.Files.Length);
        Assert.Equal(["Checking previous output · file 1 / 2", "Checking previous output · file 2 / 2",
            "Reindexing input 1 / 1", "Planning export · checking set 1 / 1"], progress.Stages);
    }
}
