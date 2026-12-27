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
}
