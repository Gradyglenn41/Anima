namespace Anima;

public record Candidate(string Origin, string? Relative = null);
public record Provider(int Id, string Origin, string Kind);
public record Sample(int Id, string Status, long? Size = null, string? Sha256 = null,
    string? Warning = null);
public record TextureRow(string Path, string Role, Sample Baseline, Sample[] Candidates);
public record Report(Provider Baseline, Provider[] Sources, TextureRow[] Textures)
{
    public bool HasErrors => Textures.Any(row => row.Baseline.Status == "read-error" ||
        row.Candidates.Any(c => c.Status is "read-error" or "ambiguous"));
}

public static class Comparison
{
    public static Report Compare(string root, bool game, IReadOnlyList<Candidate> candidates)
    {
        if (candidates.Count == 0)
            throw new ArgumentException("Supply at least one candidate.");
        string baseline = Inspector.Root(root, game);
        var sources = candidates.Select((c, i) => Source.Index(c, i + 1)).ToArray();
        var paths = sources.SelectMany(s => s.Files.Keys).Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.Ordinal);
        List<TextureRow> rows = [];
        foreach (string path in paths)
        {
            var current = Read(0, () => Inspector.ReadAt(baseline, path));
            var alternatives = sources.Select(s => s.Compare(path, current)).ToArray();
            rows.Add(new(path, Role(path), current, alternatives));
        }
        return new(new(0, baseline, game ? "game-data" : "base"),
            sources.Select(s => s.Provider).ToArray(), rows.ToArray());
    }

    private static Sample Read(int id, Func<LooseFile> lookup)
    {
        try
        {
            LooseFile file = lookup();
            return new(id, file.Status, file.Size, file.Sha256);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new(id, "read-error");
        }
    }

    private static string Role(string path)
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

    private sealed class Source(Provider provider, string root)
    {
        public Provider Provider => provider;
        public Dictionary<string, string?> Files { get; } = new(StringComparer.OrdinalIgnoreCase);

        public static Source Index(Candidate candidate, int id)
        {
            if (string.IsNullOrWhiteSpace(candidate.Origin))
                throw new ArgumentException("Empty source.");
            if (!IsDds(candidate.Origin))
            {
                if (candidate.Relative != null)
                    throw new ArgumentException("Only individual DDS inputs accept --path.");
                string directory = Inspector.Root(candidate.Origin);
                var source = new Source(new(id, directory, "folder"), directory);
                source.Scan(directory);
                return source;
            }

            string file = Path.GetFullPath(candidate.Origin);
            string parent = Inspector.Root(Path.GetDirectoryName(file)!);
            string name = Inspector.Normalize(Path.GetFileName(file));
            if (!File.Exists(file) || File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint))
                throw new ArgumentException("Expected a regular DDS file.");
            var single = new Source(new(id, file, "dds"), parent);
            string relative = candidate.Relative ??
                throw new ArgumentException("Supply --path after each individual DDS.");
            if (!IsDds(relative))
                throw new ArgumentException("Expected a relative DDS name.");
            single.Add(relative, name);
            return single;
        }

        private static bool IsDds(string path) =>
            Path.GetExtension(path).Equals(".dds", StringComparison.OrdinalIgnoreCase);

        private void Scan(string directory)
        {
            foreach (var entry in new DirectoryInfo(directory).EnumerateFileSystemInfos())
            {
                if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    throw new ArgumentException("Candidate contains a link or junction.");
                if (entry is DirectoryInfo)
                    Scan(entry.FullName);
                else if (IsDds(entry.Name))
                {
                    var path = Path.GetRelativePath(root, entry.FullName);
                    Add(path, path);
                }
            }
        }

        private void Add(string relative, string physical)
        {
            string key = Inspector.Normalize(relative).ToLowerInvariant();
            if (!Files.TryAdd(key, physical))
                Files[key] = null;
        }

        public Sample Compare(string path, Sample baseline)
        {
            if (!Files.TryGetValue(path, out string? name))
                return new(provider.Id, "missing");
            if (name is null)
                return new(provider.Id, "ambiguous");

            Sample sample = Read(provider.Id, () => Inspector.ReadAt(root, name));
            if (sample.Sha256 is null)
                return new(provider.Id, "read-error");

            string status = baseline.Sha256 is null ? "uncompared" :
                sample.Sha256 == baseline.Sha256 ? "identical" : "different";
            return sample with { Status = status, Warning = CompanionWarning(path) };
        }

        private string? CompanionWarning(string path)
        {
            string stem = path[..^4];
            if (Role(path) != "base")
                return Files.ContainsKey(stem[..stem.LastIndexOf('_')] + ".dds") ? null : "missing-base";

            bool normal = Files.TryGetValue(stem + "_n.dds", out var n);
            bool model = Files.TryGetValue(stem + "_msn.dds", out var msn);
            if (!normal && !model)
                return "missing-normal";
            return (normal && model) || (n is null && msn is null) ? "ambiguous-normal" : null;
        }
    }
}
