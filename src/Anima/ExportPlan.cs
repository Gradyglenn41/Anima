namespace Anima;

internal record ExportLine(string Set, string Path, string Role, Guid Source, string Provider,
    string? Member, string? Hash, string? BaselineHash, string Action, string Dependency, string? Blocker)
{
    public bool Copies => Action == "Copy" && Blocker == null;
    public string Result => Blocker == null ? Action : $"Blocked · {Blocker}";
}

internal record ExportPlan(OpenedProject Project, ExportLine[] Lines, int Pending)
{
    public int Blocked => Lines.Where(l => l.Blocker != null).Select(l => l.Set).Distinct().Count();
    public ExportLine[] Files => Lines.Where(l => l.Copies).ToArray();

    // Always open new readers. The viewer index, preview cache and numeric
    // display IDs are not authority for a build.
    public static ExportPlan Create(ProjectData data, string? launchData, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var opened = data.Open();
        List<ExportLine> lines = [];
        int pending = 0;
        foreach (var row in opened.Rows)
        {
            token.ThrowIfCancellationRequested();
            if (opened.Review.Get(row.Key) is not Decision choice) continue;
            if (choice.Pending || choice.Action == "Deferred") { pending++; continue; }
            foreach (var read in row.Revalidate(data.Root, choice, token)) row.Accept(read);
            lines.AddRange(Describe(opened, row, choice, data.DifferentGame(launchData)));
        }
        var conflicts = lines.Where(l => l.Copies).GroupBy(l => l.Path, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).SelectMany(g => g.Select(l => l.Set)).ToHashSet();
        return new(opened, lines.Select(l => conflicts.Contains(l.Set) ?
            l with { Blocker = "Target collision" } : l).ToArray(), pending);
    }

    private static IEnumerable<ExportLine> Describe(OpenedProject opened, TextureSet row, Decision choice, bool mismatch)
    {
        var included = choice.Included();
        bool keep = choice.Action == "Kept" && choice.Exceptions.Count == 0;
        var baseline = row.Results[0];
        string? blocker = keep ? null :
            choice.Group == null ? "Choose a complete set" :
            row.Stale(choice) ? "Source, member or baseline changed" :
            choice.SelectionWarning ?? Proposal.BaselineWarning(baseline, included.Keys, opened.Data.Game, mismatch);
        if (!keep && included.Values.Any(d => d.Source == null || d.Reviewed?.Sha256 == null ||
            opened.Review.Excluded(row.Key, d.Source))) blocker = "Unavailable or excluded input";

        var paths = included.Keys.Union(choice.Group?.Maps.Keys ?? Enumerable.Empty<string>())
            .Union(baseline.Maps.Keys).Append(row.Base).Distinct().Order(StringComparer.Ordinal).ToList();
        if (!keep && !included.Keys.Any(Bundle.IsNormal))
        {
            blocker ??= "Missing required normal";
            if (!paths.Any(Bundle.IsNormal)) paths.Add(row.Key + "_n.dds");
        }
        foreach (var path in paths)
        {
            var pick = included.GetValueOrDefault(path);
            var source = pick?.Source;
            string? original = baseline.Hash(path);
            bool required = path == row.Base || Bundle.IsNormal(path);
            string action = keep || source?.Id == 0 ? "Keep current" :
                source == null ? required ? "Missing" : "Fallback to current" :
                pick!.Reviewed!.Sha256 == original ? "Same as current" : "Copy";
            string role = TextureSource.MapRole(path);
            string dependency = (required ? "Required" : "Optional") +
                (choice.Exceptions.ContainsKey(path) ? " · explicit exception" :
                    source == null ? " · baseline" : " · linked") + " · shared path";
            yield return new(row.Key, path, role, source?.Reference ?? Guid.Empty,
                source == null || source.Id == 0 ? "Current" :
                    $"{source.Id:00}  {Path.GetFileName(Path.TrimEndingDirectorySeparator(source.Origin))}",
                pick?.Reviewed?.Member, pick?.Reviewed?.Sha256 ?? original, original, action, dependency, blocker);
        }
    }

    public bool Matches(ExportPlan other) => Lines.SequenceEqual(other.Lines) && Pending == other.Pending;
}
