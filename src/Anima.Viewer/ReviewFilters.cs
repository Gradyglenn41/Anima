namespace Anima.Viewer;

internal static class ReviewFilters
{
    public static string QueueName(string name) => name == "All sets" ? "All textures" : name;

    public static bool Scanned(TextureSet row, int filter) => row.Results.ContainsKey(0) &&
        (filter == 0 ? row.Sources.Keys.All(row.Results.ContainsKey) : row.Results.ContainsKey(filter));

    // Competition concerns provider coverage, even before hashing. A baseline
    // difference needs actual bytes on both sides of at least one map.
    public static bool Competing(TextureSet row) => row.Sources.Count > 1;

    public static bool Differs(TextureSet row, int[] ids, bool game, bool mismatch)
    {
        if (mismatch || !row.Results.TryGetValue(0, out var current) || current.Hash(row.Base) == null ||
            current.Maps.Values.Any(m => m.Size == 0 || m.Sha256 == null)) return false;
        return ids.Any(id => row.Results.TryGetValue(id, out var pick) && pick.Warning == null &&
            Proposal.BaselineWarning(current, pick.Maps.Keys, game, mismatch) == null &&
            pick.Maps.Any(m => current.Hash(m.Key) is string hash && hash != m.Value.Sha256));
    }

    public static bool Attention(TextureSet row, int[] ids, Decision? decision, bool game, bool mismatch)
    {
        if (mismatch || decision?.Lane == BatchLane.Blocked ||
            decision is { Pending: false, Deferred: false, SelectionWarning: not null }) return true;
        row.Results.TryGetValue(0, out var current);
        if (current != null && (current.Hash(row.Base) == null ||
            current.Maps.Values.Any(m => m.Size == 0 || m.Sha256 == null))) return true;
        return ids.Any(id => row.Sources[id].Provider.Error != null ||
            (row.Results.TryGetValue(id, out var pick)
                ? pick.Warning != null || current != null &&
                    Proposal.BaselineWarning(current, pick.Maps.Keys, game, mismatch) != null
                : Incomplete(row, id)));
    }

    public static bool Incomplete(TextureSet row, int id) =>
        row.Results.TryGetValue(id, out var info) ? info.Warning != null :
            !row.Sources[id].Contains(row.Base) || row.Sources[id].Companion(row.Base) != "unchecked" ||
            row.Sources[id].Provider.Kind == "dds";
}
