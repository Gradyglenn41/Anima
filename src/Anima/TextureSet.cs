namespace Anima;

// One index key per directory and stem. Only suffixes we understand participate.
internal sealed class TextureSet(string key)
{
    private static readonly string[] Suffixes = ["", "_n", "_msn", "_s", "_sk", "_g", "_m", "_p", "_h"];
    public string Key { get; } = key;
    public string Name { get; } = Path.GetFileName(key);
    public string Folder { get; } = Path.GetDirectoryName(key) ?? "";
    public string Category { get; } = Classify(key);
    public string Base => Key + ".dds";
    public Dictionary<int, TextureSource> Sources { get; } = [];
    public Dictionary<int, Bundle> Results { get; } = [];
    public HashSet<Guid> AddedSources { get; } = [];
    public HashSet<int> ChangedSources { get; } = [];
    public int Added { get; set; }
    public bool Changed { get; set; }
    public bool Checking { get; set; }
    public string[] Paths { get; } = Suffixes.Select(s => key + s + ".dds")
        .Where(p => TextureSource.Stem(p) == key).ToArray();

    private static string Classify(string key)
    {
        var parts = key.Split('\\').SkipLast(1).ToArray();
        if (parts.Contains("roads")) return "Roads";
        if (parts.Contains("mountains")) return "Mountains";
        if (parts.Any(s => s is "flora" or "foliage" or "plants" or "trees")) return "Flora";
        if (parts.Contains("character")) return "Characters";
        return parts.FirstOrDefault(p => p != "textures") switch
        {
            "landscape" or "landscapes" => "Landscape",
            "architecture" => "Architecture",
            "cities" or "towns" => "Cities",
            "armor" or "armors" => "Armor",
            "dungeons" or "dungeon" => "Dungeons",
            "clutter" => "Clutter",
            "weapons" => "Weapons",
            _ => "Uncategorized"
        };
    }

    public static TextureSet[] Group(IEnumerable<TextureSource> sources)
    {
        Dictionary<string, TextureSet> rows = [];
        foreach (var source in sources)
        foreach (string path in source.Paths)
        {
            string stem = TextureSource.Stem(path);
            if (!rows.TryGetValue(stem, out var row)) rows.Add(stem, row = new(stem));
            row.Sources[source.Provider.Id] = source;
        }
        return rows.Values.OrderBy(r => r.Key, StringComparer.Ordinal).ToArray();
    }

    public IEnumerable<string> Members(TextureSource source) => Paths.Where(source.Contains);

    public Bundle Read(string root, int id, CancellationToken token = default)
    {
        var source = id == 0 ? null : Sources[id];
        var provider = source?.Provider ?? new Provider(0, root, "baseline");
        Dictionary<string, Sample> maps = [];
        foreach (string path in Paths)
        {
            token.ThrowIfCancellationRequested();
            if (source != null)
            {
                if (source.Contains(path)) maps[path] = source.Lookup(path);
                continue;
            }
            try
            {
                var file = Inspector.ReadAt(root, path);
                if (file.Sha256 != null) maps[path] = new(0, file.Status, file.Size, file.Sha256);
            }
            catch (Exception ex) when (Bsa.ReadFailure(ex)) { maps[path] = new(0, "read-error"); }
        }
        return new(provider, maps);
    }

    public Bundle[] Revalidate(string root, Decision choice, CancellationToken token = default)
    {
        var required = choice.Exceptions.Values.Select(e => e.Source!.Identity).ToHashSet();
        if (choice.Source != null) required.Add(choice.Source.Identity);
        return Sources.Values.Where(s => required.Contains(s.Provider.Identity))
            .Select(s => s.Provider.Id).Prepend(0).Select(id => Read(root, id, token)).ToArray();
    }

    // The viewer captures both displayed bundles before starting background I/O.
    // Never consult mutable UI results from the worker or commit an old preview.
    public (Bundle Baseline, Bundle Pick)? Recheck(string root, Bundle before, Bundle seen,
        string? path = null, Sample? preview = null)
    {
        var current = Read(root, 0);
        var pick = seen.Source.Id == 0 ? current : Read(root, seen.Source.Id);
        if (!before.SameRead(current) || !seen.SameRead(pick)) return null;
        if (path != null && (preview?.Sha256 == null || !pick.Maps.TryGetValue(path, out var map) ||
            preview.Id != pick.Source.Id || preview.Sha256 != map.Sha256 || preview.Member != map.Member))
            return null;
        return (current, pick);
    }

    public void Accept(Bundle bundle)
    {
        int id = bundle.Source.Id;
        if (Results.TryGetValue(id, out var old) && !old.SameRead(bundle))
        {
            Changed = true;
            ChangedSources.Add(id);
        }
        Results[id] = bundle;
    }

    // Locking a row changes no evidence. Reject a different pick or map exception
    // so its replacement can be checked independently.
    public bool FinishVerification(Decision started, Decision? current, Bundle[] reads)
    {
        if (current == null || (started with { Locked = current.Locked }) != current) return false;
        foreach (var bundle in reads) Accept(bundle);
        Checking = false;
        return true;
    }

    public bool Resolved(Decision choice)
    {
        if (Checking || Changed || Stale(choice) || choice.SelectionWarning != null || !Results.ContainsKey(0))
            return false;
        bool Checked(Provider? source) => source != null && Results.Values.Any(r =>
            r.Source.Identity == source.Identity && r.Source.Kind == source.Kind && r.Source.Error == null);
        if (choice.Baseline?.Maps.Values.Any(m => m.Status == "read-error") == true) return false;
        return Checked(choice.Source) && choice.Exceptions.Values.All(p => Checked(p.Source));
    }

    public bool NormalDiffers(Bundle other) => other.Hash(Base) is string color && other.NormalHash is string normal &&
        Results.Values.Any(current => current.Source.Id != other.Source.Id && current.Hash(Base) == color &&
            current.NormalHash is string existing && existing != normal);

    public ExportLine[] PreviousOutput { get; set; } = [];

    public bool MatchesOutput(string path, Bundle live) => MasksCurrent(live, path);

    // Current is a view of the winning bytes. It cannot replace the provider
    // of a map that would disappear when the project output is removed.
    public bool MasksCurrent(Bundle live, string? path) =>
        PreviousOutput.Any(line => (path == null || line.Path == path) && line.Hash == live.Hash(line.Path));

    // Only explain a visible change when both the owned output hash and its
    // recorded pre-build baseline agree. Keep the live preview independent.
    public Bundle ComparisonBaseline(Decision choice, Bundle live)
    {
        if (PreviousOutput.Length == 0 || choice.Baseline == null) return live;
        var maps = new Dictionary<string, Sample>(live.Maps);
        foreach (var line in PreviousOutput)
        {
            if (line.Hash != live.Hash(line.Path) || choice.Baseline.Hash(line.Path) != line.BaselineHash) continue;
            if (choice.Baseline.Maps.TryGetValue(line.Path, out var old)) maps[line.Path] = old;
            else maps.Remove(line.Path);
        }
        return new Bundle(live.Source, maps);
    }

    public bool Stale(Decision? choice)
    {
        if (choice == null) return false;
        int? Find(Provider provider) => provider.Id == 0 ? 0 :
            Sources.Values.FirstOrDefault(s => s.Provider.Error == null &&
                s.Provider.Identity == provider.Identity && s.Provider.Kind == provider.Kind)?.Provider.Id;
        bool Different(Bundle previous)
        {
            int? id = Find(previous.Source);
            return id == null || Results.TryGetValue(id.Value, out var now) && !previous.SameRead(
                id == 0 ? ComparisonBaseline(choice, now) : now);
        }
        return choice.Group != null && Different(choice.Group) ||
            choice.Baseline != null && Different(choice.Baseline) ||
            choice.Exceptions.Any(pair =>
            {
                var pick = pair.Value;
                int? id = Find(pick.Source!);
                if (id == null) return true;
                if (choice.Baseline == null && Results.TryGetValue(0, out var baseline) &&
                    baseline.Hash(pair.Key) != pick.BaselineHash) return true;
                if (!Results.TryGetValue(id.Value, out var now)) return false;
                if (id == 0) now = ComparisonBaseline(choice, now);
                return !now.Maps.TryGetValue(pair.Key, out var sample) || !Review.Matches(pick, now.Source, sample);
            });
    }
}

internal record Bundle(Provider Source, Dictionary<string, Sample> Maps)
{
    public string? Hash(string path) => Maps.GetValueOrDefault(path)?.Sha256;
    public string? Base => Maps.Keys.FirstOrDefault(p => TextureSource.MapRole(p) == "base");
    private IEnumerable<string> Normals => Maps.Keys.Where(IsNormal);
    public static bool IsNormal(string p) => TextureSource.MapRole(p) is "normal" or "model-normal";
    public string? NormalHash => Normals.Count() == 1 ? Hash(Normals.First()) : null;
    public string? PreviewPath => Base ?? Maps.Keys.FirstOrDefault();
    public string? Warning => Maps.Count == 0 ? "Unresolved" :
        Maps.Values.Any(s => s.Status == "ambiguous") || Normals.Count() > 1 ? "Ambiguous" :
        Maps.Values.Any(s => s.Size == 0) ? "Empty DDS" :
        Maps.Values.Any(s => s.Sha256 == null) ? "Unreadable" :
        Source.Kind == "dds" ? "Unchecked siblings" :
        Base == null ? (Normals.Any() ? "Normal only" : "No base") :
        NormalHash == null ? "Missing normal" : null;

    public bool SameRead(Bundle other) => Source.Identity == other.Source.Identity && Source.Kind == other.Source.Kind &&
        Maps.Count == other.Maps.Count && Maps.All(pair =>
            other.Maps.TryGetValue(pair.Key, out var sample) && sample.Member == pair.Value.Member &&
            sample.Size == pair.Value.Size && sample.Sha256 == pair.Value.Sha256 && sample.Status == pair.Value.Status);

    public bool Duplicate(Bundle other) => Warning == null && other.Warning == null &&
        Maps.Count == other.Maps.Count && Maps.All(pair => pair.Value.Sha256 == other.Hash(pair.Key));

    public IEnumerable<KeyValuePair<string, Sample>> Included => Maps.Where(pair =>
        pair.Value.Sha256 != null && !(IsNormal(pair.Key) && Normals.Count() > 1));
}
