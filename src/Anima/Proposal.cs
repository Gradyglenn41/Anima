namespace Anima;

internal record Proposal(string Key, Decision Pending, Bundle Current, Bundle? Pick, string? Blocker)
{
    public static Proposal Read(TextureSet row, Decision pending, string root, bool game, bool mismatch)
    {
        var source = row.Sources.Values.SingleOrDefault(s => s.Provider.Identity == pending.Source?.Identity);
        var current = row.Read(root, 0);
        var pick = source == null ? null : row.Read(root, source.Provider.Id);
        string? blocker = source == null || source.Provider.Error != null ? "Provider unavailable" :
            row.MasksCurrent(current, null) ? "Disable previous output and refresh" :
            pick!.Warning ?? BaselineWarning(current, pick.Maps.Keys, game, mismatch);
        return new(row.Key, pending, current, pick, blocker);
    }

    internal static string? BaselineWarning(Bundle baseline, IEnumerable<string> paths, bool game, bool mismatch)
    {
        if (mismatch) return "Different game root";
        if (baseline.Maps.Values.Any(m => m.Sha256 == null)) return "Unreadable baseline";
        var normals = baseline.Maps.Keys.Where(Bundle.IsNormal).ToArray();
        if (normals.Length > 1 || normals.Length == 1 && paths.Any(p => Bundle.IsNormal(p) && p != normals[0]))
            return "Incompatible normal type";
        return game && paths.Any(path => baseline.Hash(path) == null) ? "Unresolved game winner" : null;
    }
}
