using System.Text.Json;

namespace Anima;

internal record BuildRecord(Guid ProjectId, string Project, string Root, Guid BuildId, ExportLine[] Files)
{
    public void Attach(TextureSet[] rows) => Attach(rows, Files);

    public static void Attach(TextureSet[] rows, ExportLine[] files)
    {
        var index = files.ToLookup(f => f.Set);
        foreach (var row in rows)
            row.PreviousOutput = index[row.Key].ToArray();
    }
}

// Own exactly one project-specific container. Only its payload is a mod.
// Staging and retirement stay beside it, on the same volume.
internal static class LooseBuild
{
    internal const string Payload = "Anima Output";
    private const string Manifest = "manifest.json";
    public static string Folder(string project) => project + ".build";

    private static void CheckLocation(string project, ProjectData data, string? launchData)
    {
        if (ProjectFile.Destination(project, data, launchData) != project)
            throw new ArgumentException("Use an absolute project path.");
        if (data.ProjectId == Guid.Empty) throw new InvalidDataException("Save this project before building.");
        string folder = Folder(project);
        bool Inside(string path) => path.Equals(folder, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(folder + "\\", StringComparison.OrdinalIgnoreCase);
        if (Inside(data.Root) || data.Sources.Any(s => Inside(s.Origin)))
            throw new InvalidDataException("Output overlaps a project input.");
    }

    private static void CheckPath(string path)
    {
        if (Inspector.Normalize(path) != path || !TextureSource.IsDds(path) || path != path.ToLowerInvariant())
            throw new InvalidDataException("Unsafe output path.");
    }

    private static bool Exists(string path)
    {
        try { File.GetAttributes(path); return true; }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
    }

    public static BuildRecord? Previous(string project, ProjectData data, string? launchData,
        CancellationToken token = default, IProgress<string>? progress = null)
    {
        CheckLocation(project, data, launchData);
        var folder = Folder(project);
        if (!Exists(folder)) return null;
        return Inspect(folder, project, data, token, progress);
    }

    // Each new index gets fresh ownership evidence. A missing or damaged
    // output still permits review, but cannot explain away a baseline change.
    public static void AttachForReview(TextureSet[] rows, string? project, Guid owner,
        string root, string? launchData, ProjectData? opened = null, IProgress<string>? progress = null)
    {
        if (project == null || owner == Guid.Empty) return;
        try
        {
            var data = opened ?? ProjectFile.Read(project, launchData: launchData).Data;
            if (data.ProjectId == owner && data.Root == root)
                Previous(project, data, launchData, progress: progress)?.Attach(rows);
        }
        catch (Exception ex) when (Bsa.ReadFailure(ex) || ex is JsonException)
        {
            // Export independently checks ownership and rejects the invalid output.
        }
    }

    private static BuildRecord Inspect(string folder, string project, ProjectData data, CancellationToken token,
        IProgress<string>? progress = null)
    {
        Inspector.Root(folder);
        string manifest = Inspector.RegularFile(Path.Combine(folder, Manifest));
        using var input = File.OpenRead(manifest);
        if (input.Length > 128 * 1024 * 1024) throw new InvalidDataException("Manifest too large.");
        var record = JsonSerializer.Deserialize<BuildRecord>(input);
        if (record == null || record.ProjectId != data.ProjectId || record.Project != project ||
            record.Root != data.Root || record.BuildId == Guid.Empty || record.Files == null)
            throw new InvalidDataException("Destination does not belong to this project.");

        var expected = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Manifest, Payload };
        string payload = Inspector.Root(Path.Combine(folder, Payload));
        for (int i = 0; i < record.Files.Length; i++)
        {
            var file = record.Files[i];
            progress?.Report($"Checking previous output · file {i + 1:N0} / {record.Files.Length:N0}");
            token.ThrowIfCancellationRequested();
            if (file == null || string.IsNullOrEmpty(file.Path)) throw new InvalidDataException("Invalid manifest entry.");
            CheckPath(file.Path);
            var relative = Path.Combine(Payload, file.Path);
            if (!file.Copies || file.Source == Guid.Empty || file.Set != TextureSource.Stem(file.Path) ||
                file.Hash == null || !expected.Add(relative) || Inspector.ReadAt(payload, file.Path).Sha256 != file.Hash)
                throw new InvalidDataException("Output missing, modified or conflicting.");
            for (var parent = Path.GetDirectoryName(relative); !string.IsNullOrEmpty(parent); parent = Path.GetDirectoryName(parent))
                expected.Add(parent);
        }

        // Reject extra files, empty directories and junctions before retirement.
        Stack<DirectoryInfo> todo = new();
        todo.Push(new DirectoryInfo(folder));
        while (todo.TryPop(out var dir))
            foreach (var entry in dir.EnumerateFileSystemInfos())
            {
                if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint) ||
                    !expected.Remove(Path.GetRelativePath(folder, entry.FullName)))
                    throw new InvalidDataException("Unexpected output entry.");
                if (entry is DirectoryInfo child) todo.Push(child);
            }
        if (expected.Count != 0) throw new InvalidDataException("Incomplete output.");
        return record;
    }

    public static ExportPlan Preview(string project, string digest, string? launchData, CancellationToken token,
        IProgress<string>? progress = null)
    {
        var saved = ProjectFile.Read(project, launchData: launchData);
        if (saved.Digest != digest) throw new IOException("Project changed. Reopen before building.");
        var prior = Previous(project, saved.Data, launchData, token, progress);
        return ExportPlan.Create(saved.Data, launchData, token, prior, progress);
    }

    public static string Publish(string project, string digest, string? launchData, ExportPlan preview,
        CancellationToken token = default, IProgress<int>? progress = null, IProgress<string>? checking = null)
    {
        var data = preview.Project.Data;
        CheckLocation(project, data, launchData);
        if (data.DifferentGame(launchData)) throw new InvalidDataException("Different launch root.");
        var folder = Folder(project);
        using var gate = new FileStream(folder + ".lock", FileMode.CreateNew, FileAccess.Write,
            FileShare.None, 1, FileOptions.DeleteOnClose);
        var current = Preview(project, digest, launchData, token, checking);
        if (!preview.Matches(current) || current.Project.Data.ProjectId != data.ProjectId)
            throw new IOException("Inputs changed after preview.");
        if (current.Files.Length == 0 && current.Blocked > 0)
            throw new InvalidDataException("No verified replacements. Resolve blocked sets first.");
        var record = new BuildRecord(data.ProjectId, project, data.Root, Guid.NewGuid(), current.Files);
        string stage = folder + "." + record.BuildId.ToString("N") + ".tmp";
        string retired = folder + ".previous";
        if (Exists(stage) || Exists(retired)) throw new IOException("Check the interrupted build before continuing.");
        var payload = Path.Combine(stage, Payload);
        Directory.CreateDirectory(payload);
        bool committed = false;
        try
        {
            var providers = current.Project.Sources.ToDictionary(s => s.Provider.Reference);
            int done = 0;
            foreach (var line in record.Files)
            {
                token.ThrowIfCancellationRequested();
                CheckPath(line.Path);
                var source = providers[line.Source];
                string target = Path.Combine(payload, line.Path);
                var directory = Path.GetDirectoryName(target)!;
                Directory.CreateDirectory(directory);
                Inspector.Root(directory);
                using (var stream = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    var sample = source.Lookup(line.Path, output: stream, token: token);
                    if (sample.Size == 0) throw new IOException("Cannot publish an empty DDS.");
                    if (sample.Sha256 == null || sample.Sha256 != line.Hash || sample.Member != line.Member)
                        throw new IOException("Approved map no longer matches.");
                }
                progress?.Report(++done);
            }
            using (var stream = new FileStream(Path.Combine(stage, Manifest), FileMode.CreateNew))
                JsonSerializer.Serialize(stream, record);
            var checkedBuild = Inspect(stage, project, data, token);
            if (checkedBuild.BuildId != record.BuildId || !checkedBuild.Files.SequenceEqual(record.Files))
                throw new IOException("Staged manifest changed.");

            // Detect changes during copying, including newly added companions.
            if (!current.Matches(Preview(project, digest, launchData, token)))
                throw new IOException("Inputs changed during build.");
            token.ThrowIfCancellationRequested();
            if (current.Prior != null) Directory.Move(folder, retired);
            try { Directory.Move(stage, folder); committed = true; }
            catch
            {
                if (current.Prior != null) Directory.Move(retired, folder);
                throw;
            }
            if (current.Prior != null) Clean(retired, current.Prior.Files);
            return Path.Combine(folder, Payload);
        }
        finally
        {
            if (!committed) Clean(stage, record.Files);
        }
    }

    // Never recursively delete a destination. Only remove named build entries,
    // then empty parents. A failed cleanup leaves evidence for manual inspection.
    private static void Clean(string folder, ExportLine[] files)
    {
        try
        {
            Inspector.Root(folder);
            string payload = Inspector.Root(Path.Combine(folder, Payload));
            HashSet<string> parents = [];
            foreach (var file in files)
            {
                CheckPath(file.Path);
                var target = Path.Combine(payload, file.Path);
                if (File.Exists(target)) File.Delete(Inspector.RegularFile(target));
                for (string? dir = Path.GetDirectoryName(target); dir != null && dir != payload; dir = Path.GetDirectoryName(dir))
                    parents.Add(dir);
            }
            foreach (var dir in parents.OrderByDescending(p => p.Length))
                if (Directory.Exists(dir)) Directory.Delete(Inspector.Root(dir));
            Directory.Delete(payload);
            string manifest = Path.Combine(folder, Manifest);
            if (File.Exists(manifest)) File.Delete(Inspector.RegularFile(manifest));
            Directory.Delete(folder);
        }
        catch (Exception ex) when (Bsa.ReadFailure(ex)) { }
    }
}
