using Mutagen.Bethesda.Archives;

namespace Anima;

internal sealed class TextureSource(Provider provider)
{
    private sealed record Entry(string Name, IArchiveFile? Member = null);
    private readonly Dictionary<string, Entry?> files = new(StringComparer.OrdinalIgnoreCase);
    private (long Size, DateTime Modified)? archiveStamp;

    private static (long, DateTime) Stamp(string path)
    {
        var file = new FileInfo(path);
        return (file.Length, file.LastWriteTimeUtc);
    }

    public Provider Provider { get; private set; } = provider;
    internal void Identify(Guid reference)
    {
        Provider = Provider with { Reference = reference };
    }

    internal static TextureSource Offline(Provider provider, IEnumerable<string> names)
    {
        var source = new TextureSource(provider with { Error = "unavailable" });
        foreach (string path in names) source.files.TryAdd(path, null);
        return source;
    }

    public IEnumerable<string> Paths => files.Keys;
    public bool Contains(string path) => files.ContainsKey(path);

    public static List<TextureSource> Index(IEnumerable<Candidate> candidates, int offset = 0,
        IProgress<string>? progress = null) =>
        IndexInputs(candidates.ToArray(), offset, progress);

    private static List<TextureSource> IndexInputs(Candidate[] inputs, int offset, IProgress<string>? progress,
        string? refresh = null)
    {
        List<TextureSource> result = [];
        for (int i = 0; i < inputs.Length; i++)
        {
            string stage = refresh ?? $"Indexing input {i + 1:N0} / {inputs.Length:N0}";
            progress?.Report(stage);
            var candidate = inputs[i];
            int id = offset + result.Count + 1;
            string origin = candidate.Origin;
            if (IsDds(origin))
            {
                string file = Inspector.RegularFile(origin);
                if (candidate.Relative is not string relative || !IsDds(relative))
                    throw new ArgumentException("Supply --path with a relative DDS name after the file.");
                var single = new TextureSource(new(id, file, "dds"));
                single.Add(relative, new(Path.GetFileName(file)));
                result.Add(single);
                continue;
            }

            if (candidate.Relative != null)
                throw new ArgumentException("Only individual DDS inputs accept --path.");
            if (IsBsa(origin))
            {
                result.Add(FromArchive(Inspector.RegularFile(origin), id));
                continue;
            }

            string root = Inspector.Root(origin);
            var folder = new TextureSource(new(id, root, "folder"));
            result.Add(folder);
            List<string> archives = [];
            foreach (string path in Discover(root))
            {
                if (IsBsa(path))
                    archives.Add(path);
                else
                {
                    string relative = Path.GetRelativePath(root, path);
                    folder.Add(relative, new(relative));
                    if (folder.files.Count % 512 == 0)
                        progress?.Report($"{stage} · {folder.files.Count:N0} DDS paths");
                }
            }
            // Presentation order only. A folder's archives are separate providers.
            foreach (string path in archives.Order(StringComparer.Ordinal))
                result.Add(FromArchive(path, offset + result.Count + 1, id));
        }
        return result;
    }

    // Refresh inputs independently. Keep unavailable names for review, never old
    // archive handles, file entries or bytes. The CLI and new drops still fail fast.
    internal static List<TextureSource> Refresh(IReadOnlyList<Candidate> inputs, List<TextureSource> previous,
        IProgress<string>? progress = null)
    {
        var roots = previous.Where(s => s.Provider.Parent == null).ToArray();
        if (roots.Length != inputs.Count) throw new InvalidOperationException("Input list changed");
        var children = previous.ToLookup(s => s.Provider.Parent);
        List<TextureSource> result = [];
        for (int i = 0; i < inputs.Count; i++)
        {
            string stage = $"Reindexing input {i + 1:N0} / {inputs.Count:N0}";
            var old = roots[i];
            int parent = result.Count + 1;
            List<TextureSource> fresh;
            try { fresh = IndexInputs([inputs[i]], result.Count, progress, stage); }
            catch (Exception e) when (Bsa.ReadFailure(e))
            {
                fresh = [];
            }

            result.Add(fresh.Count == 0 || fresh[0].Provider.Error != null
                ? Unavailable(old, parent, null) : fresh[0]);
            var root = result[parent - 1];
            root.Identify(old.Provider.Reference);
            // Explicit folder relocation keeps child slots by their full relative
            // archive path within this particular parent. Always recheck members.
            var archives = fresh.Skip(1).ToDictionary(s => s.Provider.Origin, StringComparer.Ordinal);
            foreach (var child in children[old.Provider.Id])
            {
                int id = result.Count + 1;
                var location = Path.Combine(root.Provider.Origin,
                    Path.GetRelativePath(old.Provider.Origin, child.Provider.Origin));
                if (!archives.Remove(location, out var indexed) || indexed.Provider.Error != null)
                    result.Add(Offline(child.Provider with { Id = id, Parent = parent, Origin = location }, child.Paths));
                else
                {
                    indexed.Provider = indexed.Provider with { Id = id, Reference = child.Provider.Reference };
                    result.Add(indexed);
                }
            }
            foreach (var added in archives.Values)
            {
                added.Provider = added.Provider with { Id = result.Count + 1 };
                result.Add(added);
            }
        }
        return result;
    }

    private static TextureSource Unavailable(TextureSource old, int id, int? parent)
    {
        var source = new TextureSource(old.Provider with { Id = id, Parent = parent, Error = "unavailable" });
        foreach (string path in old.Paths) source.files.Add(path, null);
        return source;
    }

    public static TextureSource FromArchive(string file, int id, int? parent = null)
    {
        var source = new TextureSource(new(id, file, "bsa", parent));
        source.IndexMembers(() =>
        {
            source.archiveStamp = Stamp(file);
            return Bsa.Index(file);
        });
        return source;
    }

    internal void IndexMembers(Func<IEnumerable<IArchiveFile>> members)
    {
        try
        {
            foreach (var member in members())
            {
                string name = member.Path;
                if (string.IsNullOrWhiteSpace(name) || name.Contains('\uFFFD'))
                    throw new InvalidDataException("Unreadable member name.");
                if (IsDds(name))
                    Add(name, new(name, member));
            }
        }
        catch (Exception e) when (Bsa.ReadFailure(e))
        {
            files.Clear();
            Provider = Provider with { Error = "archive-index-error" };
        }
    }

    internal static bool IsDds(string path) => path.EndsWith(".dds", StringComparison.OrdinalIgnoreCase);
    internal static bool IsBsa(string path) => path.EndsWith(".bsa", StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<string> Discover(string directory)
    {
        var pending = new Stack<DirectoryInfo>();
        pending.Push(new(directory));
        while (pending.TryPop(out var folder))
        {
            foreach (var entry in folder.EnumerateFileSystemInfos())
            {
                if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    throw new ArgumentException("Candidate contains a link or junction.");
                if (entry is DirectoryInfo subfolder)
                    pending.Push(subfolder);
                else if (IsDds(entry.Name) || IsBsa(entry.Name))
                    yield return entry.FullName;
            }
        }
    }

    private void Add(string relative, Entry entry)
    {
        string key = Inspector.Normalize(relative).ToLowerInvariant();
        if (!files.TryAdd(key, entry))
            files[key] = null;
    }

    public Sample Lookup(string path, Action<byte[]>? capture = null,
        Stream? output = null, CancellationToken token = default)
    {
        int id = Provider.Id;
        if (Provider.Error != null)
            return new(id, "read-error");
        if (!files.TryGetValue(path, out var entry))
            return new(id, "missing");
        if (entry is null)
            return new(id, "ambiguous");

        try
        {
            string root = Provider.Kind == "dds" ? Path.GetDirectoryName(Provider.Origin)! : Provider.Origin;
            if (archiveStamp != null && Stamp(root) != archiveStamp)
                return new(id, "read-error");
            var file = entry.Member is null
                ? Inspector.ReadAt(root, entry.Name, capture, output, token)
                : Bsa.Read(entry.Member, capture, output, token);
            if (archiveStamp != null && Stamp(root) != archiveStamp)
                return new(id, "read-error");
            return new(id, file.Sha256 is null ? "read-error" : "visible", file.Size, file.Sha256,
                CompanionWarning(path), entry.Member?.Path);
        }
        catch (Exception e) when (Bsa.ReadFailure(e))
        {
            return new(id, "read-error");
        }
    }

    internal static string MapRole(string path) => path switch
    {
        _ when path.EndsWith("_sk.dds", StringComparison.Ordinal) => "skin",
        _ when path.EndsWith("_h.dds", StringComparison.Ordinal) => "height",
        _ => Comparison.Role(path)
    };

    internal static string Stem(string path) => MapRole(path) == "base"
        ? path[..^4] : path[..path.LastIndexOf('_')];

    // A single mapped file gives no information about the rest of its pack.
    public string Companion(string path, bool verify = false)
    {
        if (Provider.Kind == "dds") return "unchecked";
        if (Provider.Error != null) return "unreadable";
        string stem = Stem(path);
        string[] expected = MapRole(path) == "base"
            ? [stem + "_n.dds", stem + "_msn.dds"] : [stem + ".dds"];
        var present = expected.Where(Contains).ToArray();
        if (present.Length == 0) return "missing";
        if (present.Length != 1 || files[present[0]] == null) return "ambiguous";
        if (!verify) return "unchecked";
        return Lookup(present[0]).Sha256 == null ? "unreadable" : "verified";
    }

    private string? CompanionWarning(string path)
    {
        string stem = path[..^4];
        if (Comparison.Role(path) != "base")
            return files.ContainsKey(stem[..stem.LastIndexOf('_')] + ".dds") ? null : "missing-base";

        bool normal = files.TryGetValue(stem + "_n.dds", out var n);
        bool model = files.TryGetValue(stem + "_msn.dds", out var msn);
        if (!normal && !model)
            return "missing-normal";
        return (normal && model) || (n is null && msn is null) ? "ambiguous-normal" : null;
    }
}
