using System.Collections.Immutable;

namespace Anima;

// Version 1 stores references and review evidence only. Guid.Empty means the
// configured baseline. Display numbers and transient read errors are not IDs.
internal record ProjectView(string Queue, string Category, string Folder, string Search,
    Guid Filter, Guid Pin, int Page, string? Focus, double Scroll, double Size,
    bool Collapse, bool HideExcluded, bool Advance, bool Inspect, bool Maps, string? Map)
{
    public Guid[]? ExtraPins { get; init; }
    public int Panes { get; init; } = 4;
    public Guid[]? Columns { get; init; }
    public BatchCursor? Batch { get; init; }
    public static ProjectView Start => new("Needs review", "All categories", "", "", default, default,
        0, null, 0, 132, true, false, false, false, false, null);
}

internal record ProjectInput(Guid Key, string Origin, string Kind, Guid? Parent, string? Mapping, string[] Paths);
internal record MapProof(string Status, long? Size, string? Sha256, string? Member)
{
    public static MapProof From(Sample s) => new(s.Status, s.Size, s.Sha256, s.Member);
    public Sample ToSample(int id) => new(id, Status, Size, Sha256, Member: Member);
}

internal record MapOverride(Guid Source, MapProof Evidence, string? BaselineHash);
internal record SavedChoice(string Action, Guid? Source, bool Locked, bool Pending, string? Scope, int Generation,
    Dictionary<string, MapProof>? Maps, Dictionary<string, MapProof>? Baseline,
    Dictionary<string, MapOverride> Exceptions)
{
    public string? Hold { get; init; }
}
internal record Exclusion(string Key, Guid Source);
internal record ProjectData(int Version, string Name, string Root, bool Game, ProjectInput[] Sources,
    Dictionary<string, SavedChoice> Choices, Exclusion[] Exclusions, ProjectView View, int Generation,
    Dictionary<string, int> Alternatives)
{
    public const int Current = 1;
    // Absent in early version 1 files. Assign at the next explicit save.
    public Dictionary<string, Guid[]>? AddedSources { get; init; }
    public Guid ProjectId { get; init; }

    public bool DifferentGame(string? dataRoot) => Game && dataRoot != null &&
        !string.Equals(Path.TrimEndingDirectorySeparator(dataRoot), Path.TrimEndingDirectorySeparator(Root),
            StringComparison.OrdinalIgnoreCase);

    public static ProjectData Capture(string name, string root, bool game, IReadOnlyList<TextureSource> sources,
        IReadOnlyList<Candidate> inputs, Review.State review, ProjectView view, int generation, TextureSet[] rows)
    {
        int slot = 0;
        var providers = sources.Select(source =>
        {
            var p = source.Provider;
            Guid? parent = p.Parent is int id ? sources[id - 1].Provider.Reference : null;
            var mapping = parent == null ? inputs[slot++].Relative : null;
            return new ProjectInput(p.Reference, p.Origin, p.Kind, parent,
                mapping == null ? null : Inspector.Normalize(mapping).ToLowerInvariant(), source.Paths.ToArray());
        }).ToArray();
        static Dictionary<string, MapProof>? Proof(Bundle? bundle) =>
            bundle?.Maps.ToDictionary(p => p.Key, p => MapProof.From(p.Value));
        var choices = review.Decisions.ToDictionary(p => p.Key, p =>
        {
            var d = p.Value;
            return new SavedChoice(d.Action, d.Source?.Reference, d.Locked, d.Pending, d.Scope, d.Generation,
                Proof(d.Group), Proof(d.Baseline), d.Exceptions.ToDictionary(e => e.Key,
                    e => new MapOverride(e.Value.Source!.Reference, MapProof.From(e.Value.Reviewed!), e.Value.BaselineHash))) { Hold = d.Hold };
        });
        return new(Current, name, root, game, providers, choices,
            review.Exclusions.Select(e => new Exclusion(e.Key, Guid.Parse(e.Origin))).ToArray(),
            view, generation, rows.Where(r => r.Added > 0).ToDictionary(r => r.Key, r => r.Added))
        {
            AddedSources = rows.Where(r => r.AddedSources.Count != 0)
                .ToDictionary(r => r.Key, r => r.AddedSources.ToArray())
        };
    }

    public void Validate()
    {
        if (Version != Current) throw new InvalidDataException("Unsupported project version.");
        static void Require(bool valid)
        {
            if (!valid) throw new InvalidDataException("Invalid project data or source reference.");
        }
        static void Key(string key) => Require(Inspector.Normalize(key) == key && key == key.ToLowerInvariant());
        static void Location(string path)
        {
            Require(path.Length > 3 && char.IsAsciiLetter(path[0]) && path[1..3] == @":\" &&
                Path.GetFullPath(path) == path && Inspector.Normalize(path[3..]) == path[3..]);
        }
        static bool Digest(string? hash) => hash is { Length: 64 } && hash.All(char.IsAsciiHexDigit);
        Require(!string.IsNullOrWhiteSpace(Name) && Name.Length <= 255 && !Name.Any(char.IsControl) &&
            Generation is >= 0 and < int.MaxValue && View.Size is >= 88 and <= 216 &&
            View.Scroll >= 0 && double.IsFinite(View.Scroll) && View.Page >= 0 && View.Panes is >= 2 and <= 6);
        Require(View.Queue != null && View.Category != null && View.Search != null && View.Folder != null);
        Location(Root);
        if (Game) Require(Path.GetFileName(Root).Equals("Data", StringComparison.OrdinalIgnoreCase));
        Dictionary<Guid, ProjectInput> sources = [];
        foreach (var s in Sources)
        {
            Require(s != null && s.Key != Guid.Empty && sources.TryAdd(s.Key, s));
            Location(s!.Origin);
            Require(s.Paths.Distinct().Count() == s.Paths.Length);
            Require(s.Kind == (TextureSource.IsBsa(s.Origin) ? "bsa" : TextureSource.IsDds(s.Origin) ? "dds" : "folder"));
            Require(s.Kind == "dds" ? s.Paths.Length == 1 && s.Mapping == s.Paths[0] : s.Mapping == null);
            foreach (var path in s.Paths)
            {
                Key(path);
                Require(TextureSource.IsDds(path));
            }
        }
        foreach (var s in Sources)
            if (s.Parent is Guid parent)
                Require(s.Kind == "bsa" && sources.TryGetValue(parent, out var folder) && folder.Kind == "folder" &&
                    s.Origin.StartsWith(folder.Origin + "\\", StringComparison.OrdinalIgnoreCase));
        bool Known(Guid id) => id == Guid.Empty || sources.ContainsKey(id);
        Require(Known(View.Filter) && Known(View.Pin) && View.Page <= Sources.Length);
        if (View.ExtraPins != null)
            Require(View.ExtraPins.All(sources.ContainsKey) && !View.ExtraPins.Contains(View.Pin) &&
                View.ExtraPins.Distinct().Count() == View.ExtraPins.Length);
        if (View.Columns != null)
            Require(View.Columns.All(sources.ContainsKey) && View.Columns.Distinct().Count() == View.Columns.Length);
        if (AddedSources != null)
            foreach (var (key, ids) in AddedSources)
                Require(Alternatives.ContainsKey(key) && ids.All(sources.ContainsKey));
        if (View.Batch != null)
        {
            Key(View.Batch.Key);
            Require(sources.ContainsKey(View.Batch.Provider));
        }
        if (View.Focus != null) Key(View.Focus);
        if (View.Folder != "") Key(View.Folder!);
        if (View.Map != null) { Key(View.Map); Require(TextureSource.IsDds(View.Map) && TextureSource.Stem(View.Map) == View.Focus); }

        void Check(string key, string path, Guid id, MapProof map)
        {
            Key(path);
            Require(TextureSource.IsDds(path) && TextureSource.Stem(path) == key && Known(id));
            Require(map.Status == "visible" ? Digest(map.Sha256) && map.Size >= 0 :
                map.Status is "read-error" or "ambiguous" && map.Sha256 == null);
            bool packed = id != Guid.Empty && sources[id].Kind == "bsa";
            if (map.Member != null) Require(packed && Inspector.Normalize(map.Member).ToLowerInvariant() == path);
            if (packed && map.Sha256 != null) Require(map.Member != null);
        }
        foreach (var (key, d) in Choices)
        {
            Key(key);
            Require(d.Generation >= 0 && d.Generation <= Generation);
            Require(d.Hold == null || d.Pending && d.Hold.Length is > 0 and <= 120 && !d.Hold.Any(char.IsControl));
            if (d.Source is Guid id) Require(Known(id));
            Require(d.Action switch
            {
                "Kept" => d.Source == Guid.Empty,
                "Selected" or "Default" => d.Source.HasValue && d.Source != Guid.Empty,
                "Deferred" or "Exceptions" => d.Source == null,
                _ => false
            });
            Require((d.Action == "Default") == d.Pending && (!d.Pending || !string.IsNullOrWhiteSpace(d.Scope)));
            Require((d.Action is "Kept" or "Selected") == (d.Maps != null) && (d.Maps == null) == (d.Baseline == null));
            if (d.Maps != null)
            {
                Require(d.Maps.Count > 0);
                foreach (var (path, map) in d.Maps) Check(key, path, d.Source!.Value, map);
                foreach (var (path, map) in d.Baseline!) Check(key, path, Guid.Empty, map);
            }
            foreach (var (path, pick) in d.Exceptions)
            {
                Check(key, path, pick.Source, pick.Evidence);
                Require(Digest(pick.Evidence.Sha256) && (pick.BaselineHash == null || Digest(pick.BaselineHash)));
            }
        }
        foreach (var e in Exclusions) { Key(e.Key); Require(sources.ContainsKey(e.Source)); }
        foreach (var (key, added) in Alternatives) { Key(key); Require(added > 0 && added <= Generation); }
    }

    public OpenedProject Open(IProgress<string>? progress = null)
    {
        Validate();
        Inspector.Root(Root);
        // Rebuild initial slots in saved order. A missing input supplies names
        // only, never a stale reader. Refresh matches children within a parent.
        var roots = Sources.Where(s => s.Parent == null).ToArray();
        var children = Sources.Where(s => s.Parent != null).ToLookup(s => s.Parent);
        List<TextureSource> offline = [];
        foreach (var s in roots)
        {
            int parent = offline.Count + 1;
            offline.Add(TextureSource.Offline(new Provider(parent, s.Origin, s.Kind) { Reference = s.Key }, s.Paths));
            foreach (var child in children[s.Key])
                offline.Add(TextureSource.Offline(new Provider(offline.Count + 1, child.Origin, child.Kind, parent)
                    { Reference = child.Key }, child.Paths));
        }
        var inputs = roots.Select(s => new Candidate(s.Origin, s.Mapping)).ToList();
        var sources = TextureSource.Refresh(inputs, offline, progress);
        Identify(sources);
        var providers = sources.ToDictionary(s => s.Provider.Reference, s => s.Provider);
        providers.Add(Guid.Empty, new Provider(0, Root, "baseline"));
        Decision Restore(SavedChoice d)
        {
            Provider? source = d.Source.HasValue ? providers[d.Source.Value] : null;
            static Bundle Make(Provider p, Dictionary<string, MapProof> data) =>
                new(p, data.ToDictionary(pair => pair.Key, pair => pair.Value.ToSample(p.Id)));
            return new Decision(d.Action, source, Locked: d.Locked, Pending: d.Pending,
                Group: d.Maps == null ? null : Make(source!, d.Maps),
                Baseline: d.Baseline == null ? null : Make(providers[Guid.Empty], d.Baseline))
            {
                Scope = d.Scope, Hold = d.Hold, Generation = d.Generation,
                Exceptions = d.Exceptions.ToImmutableDictionary(e => e.Key, e =>
                {
                    var p = providers[e.Value.Source];
                    return new Decision("Exception", p, e.Value.Evidence.ToSample(p.Id), BaselineHash: e.Value.BaselineHash);
                })
            };
        }
        var review = Review.Restore(new(Choices.ToImmutableDictionary(p => p.Key, p => Restore(p.Value)),
            Exclusions.Select(e => (e.Key, providers[e.Source].Identity)).ToImmutableHashSet()));
        var rows = Group(sources, review.Snapshot);
        var saved = Sources.ToDictionary(p => p.Key, p => p.Paths.ToHashSet(StringComparer.Ordinal));
        foreach (var row in rows)
        {
            row.Added = Alternatives.GetValueOrDefault(row.Key);
            var added = row.Sources.Values.Where(s => !saved.TryGetValue(s.Provider.Reference, out var paths) ||
                !row.Members(s).Any(paths.Contains)).Select(s => s.Provider.Reference).ToArray();
            if (added.Length != 0) row.Added = Generation + 1;
            row.AddedSources.UnionWith(added.Length != 0 ? added : AddedSources?.GetValueOrDefault(row.Key) ?? []);
        }
        return new(this, inputs, sources, review, rows);
    }

    public static void Identify(List<TextureSource> providers)
    {
        foreach (var source in providers)
            if (source.Provider.Reference == Guid.Empty) source.Identify(Guid.NewGuid());
    }

    public static TextureSet[] Group(List<TextureSource> sources, Review.State state)
    {
        var rows = TextureSet.Group(sources);
        // Preserve a selected set even if the last member disappeared from a
        // still-readable archive. Orphan rows must remain inspectable.
        var missing = state.Decisions.Keys.Except(rows.Select(r => r.Key)).Select(key => new TextureSet(key));
        return rows.Concat(missing).OrderBy(row => row.Key, StringComparer.Ordinal).ToArray();
    }
}

internal record OpenedProject(ProjectData Data, List<Candidate> Inputs, List<TextureSource> Sources,
    Review Review, TextureSet[] Rows);
