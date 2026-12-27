using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Anima;

internal record ProjectFile(ProjectData Data, string Digest)
{
    public const string Extension = ".anima.json";
    private const int SizeLimit = 128 * 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,
        MaxDepth = 24
    };

    public static string Destination(string path, ProjectData data, string? launchData = null)
    {
        if (!Path.IsPathFullyQualified(path) || !path.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Choose a local .anima.json file.");
        path = Path.GetFullPath(path);
        string folder = Inspector.Root(Path.GetDirectoryName(path)!);
        string name = Inspector.Normalize(Path.GetFileName(path));
        if (name.Length <= Extension.Length) throw new ArgumentException("Enter a project name.");
        string[] reserved = ["Data", "Overwrite", "mods", "output", "generated", "artifacts", "profiles", "textures", "meshes"];
        bool Under(string parent) => path.StartsWith(Path.EndsInDirectorySeparator(parent) ? parent : parent + "\\",
            StringComparison.OrdinalIgnoreCase);
        bool InGame(string dataRoot) => Under(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(dataRoot))!);
        if (folder.Split('\\').Any(part => part.Contains(".anima.json.build", StringComparison.OrdinalIgnoreCase)) ||
            (data.Game && InGame(data.Root)) || (launchData != null && InGame(launchData)) ||
            folder.Split('\\').Intersect(reserved, StringComparer.OrdinalIgnoreCase).Any() || Under(data.Root) ||
            data.Sources.Any(s => s.Kind == "folder" ? Under(s.Origin) :
                string.Equals(folder, Path.GetDirectoryName(s.Origin), StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Keep projects outside asset, deployment and output folders.");
        return path;
    }

    private static ProjectFile Decode(string path)
    {
        Inspector.RegularFile(path);
        using var stream = File.OpenRead(path);
        if (stream.Length is 0 or > SizeLimit) throw new InvalidDataException("Project size is invalid.");
        byte[] bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        try
        {
            using var header = JsonDocument.Parse(bytes);
            if (header.RootElement.ValueKind != JsonValueKind.Object ||
                !header.RootElement.TryGetProperty("version", out var version) || version.GetInt32() != ProjectData.Current)
                throw new InvalidDataException("Unsupported or missing project version.");
            var data = JsonSerializer.Deserialize<ProjectData>(bytes, Json)!;
            data.Validate();
            return new(data, Convert.ToHexString(SHA256.HashData(bytes)));
        }
        catch (Exception ex) when (ex is JsonException or NullReferenceException or FormatException or InvalidOperationException)
        {
            throw new InvalidDataException("Malformed project. Open the backup or choose another file.", ex);
        }
    }

    public static ProjectFile Read(string path, bool backup = false, string? launchData = null)
    {
        var file = Decode(backup ? path + ".bak" : path);
        Destination(path, file.Data, launchData);
        return file;
    }

    // A stale editor must never rotate another writer's newer copy into the
    // backup. Save As uses a new name unless replacement was explicitly approved.
    public static string Save(string path, ProjectData data, string? expected, string? launchData = null)
    {
        data.Validate();
        path = Destination(path, data, launchData);
        string temp = Path.Combine(Path.GetDirectoryName(path)!, Guid.NewGuid().ToString("N") + Extension + ".tmp");
        string backup = path + ".bak";
        bool owned = false;
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                owned = true;
                JsonSerializer.Serialize(stream, data, Json);
                stream.Flush(flushToDisk: true);
            }
            var validated = Decode(temp);
            if (expected == null)
            {
                if (File.Exists(backup)) throw new IOException("A backup exists. Choose a new name.");
                File.Move(temp, path);
            }
            else
            {
                if (Read(path, launchData: launchData).Digest != expected) throw new IOException("Project changed on disk. Use Save As.");
                if (File.GetAttributes(path).HasFlag(FileAttributes.ReadOnly))
                    throw new UnauthorizedAccessException("Read-only project.");
                if (File.Exists(backup))
                {
                    Inspector.RegularFile(backup);
                    if (File.GetAttributes(backup).HasFlag(FileAttributes.ReadOnly))
                        throw new UnauthorizedAccessException("Read-only backup.");
                }
                if (validated.Digest == expected) return expected;
                File.Replace(temp, path, backup);
            }
            owned = false;
            return validated.Digest;
        }
        finally
        {
            if (owned)
            {
                try { File.Delete(temp); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
    }
}
