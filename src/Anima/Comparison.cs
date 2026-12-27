namespace Anima;

public record Candidate(string Origin, string? Relative = null);
public record Provider(int Id, string Origin, string Kind, int? Parent = null, string? Error = null)
{
    // Internal properties never change the public CLI report.
    internal Guid Reference { get; init; }
    internal string Identity => Reference == Guid.Empty ? Origin : Reference.ToString("N");
}
public record Sample(int Id, string Status, long? Size = null, string? Sha256 = null,
    string? Warning = null, string? Member = null, int? ShadowedBy = null);
public record TextureRow(string Path, string Role, Sample Baseline, Sample[] Candidates, int[] PossibleArchives);
public record Report(Provider Baseline, Provider[] Sources, TextureRow[] Textures, Provider[] BaseArchives,
    GameArchiveEvidence? GameEvidence)
{
    public bool HasErrors => Sources.Concat(BaseArchives).Any(s => s.Error != null) ||
        Textures.Any(row => Failed(row.Baseline) || row.Candidates.Any(Failed));

    private static bool Failed(Sample sample) => sample.Status is "read-error" or "ambiguous";
}

public static class Comparison
{
    public static Report Compare(string root, bool game, IReadOnlyList<Candidate> candidates,
        string? only = null, IReadOnlyList<string>? baseArchives = null, string? gameIni = null)
    {
        if (candidates.Count == 0)
            throw new ArgumentException("Supply at least one candidate.");
        if (game && baseArchives is { Count: > 0 })
            throw new ArgumentException("Explicit archive order is only for standalone comparisons.");
        if (!game && gameIni != null)
            throw new ArgumentException("--game-ini requires --game-root.");
        if (only != null && !TextureSource.IsDds(only))
            throw new ArgumentException("Expected a relative DDS path for --only.");

        string baseline = Inspector.Root(root, game);
        string? filter = only is null ? null : Inspector.Normalize(only).ToLowerInvariant();
        var sources = TextureSource.Index(candidates);
        var paths = sources.SelectMany(s => s.Paths).Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(path => filter is null || StringComparer.OrdinalIgnoreCase.Equals(path, filter))
            .Order(StringComparer.Ordinal);

        var evidence = gameIni is null ? null :
            GameArchiveEvidence.Discover(baseline, gameIni, PluginList.Visible());
        var archivePaths = (evidence?.Names() ?? baseArchives ?? []).Select(name =>
        {
            if (!TextureSource.IsBsa(name))
                throw new ArgumentException("Expected a BSA relative to the standalone root.");
            return Inspector.RegularFile(Path.Combine(baseline, Inspector.Normalize(name)));
        }).ToArray();
        // Validate all supplied paths now, but only index after a loose miss.
        var archives = new Lazy<TextureSource[]>(() => archivePaths
            .Select((file, i) => TextureSource.FromArchive(file, -1 - i)).ToArray());

        List<TextureRow> rows = [];
        foreach (string path in paths)
        {
            var current = LookupBaseline(baseline, path, game, archives);
            int[] possible = evidence != null && current.Status == "unresolved"
                ? archives.Value.Where(s => s.Contains(path)).Select(s => s.Provider.Id).ToArray()
                : [];
            Sample[] alternatives = new Sample[sources.Count];
            foreach (var source in sources)
            {
                Sample sample = source.Lookup(path);
                if (sample.Sha256 != null)
                {
                    string status = current.Sha256 is null ? "uncompared" :
                        sample.Sha256 == current.Sha256 ? "identical" : "different";
                    sample = sample with { Status = status };
                    if (source.Provider.Parent is int folder && alternatives[folder - 1].Sha256 != null)
                        sample = sample with { ShadowedBy = folder };
                }
                alternatives[sample.Id - 1] = sample;
            }
            rows.Add(new(path, Role(path), current, alternatives, possible));
        }
        return new(new(0, baseline, game ? "game-data" : "base"),
            sources.Select(s => s.Provider).ToArray(), rows.ToArray(),
            archives.IsValueCreated ? archives.Value.Select(s => s.Provider).ToArray() : [], evidence);
    }

    private static Sample LookupBaseline(string root, string path, bool game, Lazy<TextureSource[]> stack)
    {
        try
        {
            var file = Inspector.ReadAt(root, path);
            if (file.Sha256 != null)
                return new(0, "visible", file.Size, file.Sha256);
            if (game)
                return new(0, "unresolved");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new(0, "read-error");
        }

        // Only the user-declared standalone stack is ordered. Never fall
        // through an unreadable higher priority source to a lower one.
        var archives = stack.Value;
        return LookupStack(path, archives);
    }

    internal static Sample LookupStack(string path, IReadOnlyList<TextureSource> archives)
    {
        for (int i = archives.Count - 1; i >= 0; i--)
        {
            var result = archives[i].Lookup(path);
            if (result.Status != "missing")
                return result;
        }
        return new(0, "unresolved");
    }

    internal static string Role(string path)
    {
        string stem = Path.GetFileNameWithoutExtension(path);
        int suffix = stem.LastIndexOf('_');
        if (suffix < 1) return "base";
        return stem[(suffix + 1)..] switch
        {
            "n" => "normal",
            "msn" => "model-normal",
            "s" => "specular",
            "g" => "glow",
            "m" => "mask",
            "p" => "parallax",
            _ => "base"
        };
    }
}
