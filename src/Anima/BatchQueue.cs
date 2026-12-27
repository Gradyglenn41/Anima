namespace Anima;

// A bookmark identifies the proposal, never a transient row or column number.
internal record BatchCursor(string Key, Guid Provider);
internal enum BatchLane { Pending, Blocked, Deferred }

internal sealed class BatchQueue(Review review, TextureSet[] scope, Guid filter)
{
    public const int Size = 6;

    public bool Includes(string key) => review.Get(key) is
        { Pending: true, Locked: false, Exceptions.Count: 0, Source: { } p } &&
        (filter == Guid.Empty || filter == p.Reference) && !review.Excluded(key, p);

    public TextureSet[] Rows(BatchLane lane) => scope.Where(r =>
        Includes(r.Key) && review.Get(r.Key)!.Lane == lane).ToArray();

    public BatchCursor Position(TextureSet row) => new(row.Key, review.Get(row.Key)!.Source!.Reference);

    // Rows are sorted by ordinal key. Approval and holds shrink the pending
    // list, so a numeric page offset would skip or repeat work.
    public BatchCursor? After(string key)
    {
        var rows = Rows(BatchLane.Pending);
        var next = rows.FirstOrDefault(r => string.CompareOrdinal(r.Key, key) > 0) ?? rows.FirstOrDefault();
        return next == null ? null : Position(next);
    }

    public bool SameScope(TextureSet[] rows, Guid provider) =>
        filter == provider && scope.Select(r => r.Key).SequenceEqual(rows.Select(r => r.Key));

    // Never release holds using a stale scope. The caller closes the dialog
    // on a mismatch so reopening starts with the freshly indexed collection.
    public BatchQueue? RetryAfterRefresh(TextureSet[] rows, Guid provider, BatchCursor[] shown)
    {
        if (!SameScope(rows, provider) || shown.Any(c => !Includes(c.Key) ||
            review.Get(c.Key)?.Source?.Reference != c.Provider)) return null;
        review.Retry(shown.Select(c => c.Key));
        return new BatchQueue(review, rows, provider);
    }

    public TextureSet[] Page(BatchLane lane, BatchCursor? start = null)
    {
        var rows = Rows(lane);
        int offset = start == null ? 0 : Array.FindIndex(rows, r => Position(r) == start);
        return rows.Skip(Math.Max(0, offset)).Take(Size).ToArray();
    }

    // Reindex before accepting so an added companion or a replaced archive
    // cannot evade the comparison by being absent from the original index.
    public static bool Recheck(Proposal[] shown, string root, bool game, bool mismatch,
        IReadOnlyList<Candidate> inputs, List<TextureSource> sources)
    {
        var fresh = TextureSource.Refresh(inputs, sources);
        var rows = TextureSet.Group(fresh).ToDictionary(r => r.Key);
        foreach (var old in shown)
        {
            if (!rows.TryGetValue(old.Key, out var row)) return false;
            var now = Proposal.Read(row, old.Pending, root, game, mismatch);
            if (now.Blocker != null || now.Pick == null || old.Pick == null ||
                !now.Current.SameRead(old.Current) || !now.Pick.SameRead(old.Pick)) return false;
        }
        return true;
    }
}
