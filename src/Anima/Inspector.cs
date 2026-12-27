using System.Buffers;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Anima;

public record LooseFile(string Path, long? Size, string? Sha256)
{
    public string Status => Sha256 is null ? "unresolved" : "visible";
}

public static class Inspector
{
    internal const int PreviewLimit = 128 * 1024 * 1024;

    // Reject Win32 device aliases even with an extension or superscript digit.
    private static readonly Regex Device = new(
        @"^(CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|(?:COM|LPT)[0-9¹²³]) *(?:\.|$)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static LooseFile Inspect(string root, string relativePath, bool gameRoot)
    {
        string path = Normalize(relativePath);
        return ReadAt(Root(root, gameRoot), path);
    }

    internal static string Normalize(string relativePath)
    {
        var parts = relativePath.Replace('/', '\\').Split('\\');
        foreach (var part in parts)
        {
            if (string.IsNullOrWhiteSpace(part) || part.EndsWith('.') || part.EndsWith(' ') ||
                part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || Device.IsMatch(part))
                throw new ArgumentException("Expected a safe Data-relative path.");
        }

        return string.Join('\\', parts);
    }

    internal static string Root(string root, bool gameRoot = false)
    {
        if (string.IsNullOrWhiteSpace(root) || root.StartsWith(@"\\") || root.StartsWith("//") ||
            (Path.IsPathRooted(root) && !Path.IsPathFullyQualified(root)))
            throw new ArgumentException("Specify a local asset or game directory.");

        var current = Path.GetFullPath(root);
        if (current[1] != ':')
            throw new ArgumentException("Expected a local drive path.");

        if (gameRoot)
            current = Path.Combine(current, "Data");

        try
        {
            // Check from the volume down, before following any directory link.
            var directories = new Stack<DirectoryInfo>();
            for (var dir = new DirectoryInfo(current); dir != null; dir = dir.Parent)
                directories.Push(dir);
            foreach (var dir in directories)
                ValidateEntry(dir.FullName, directory: true);
        }
        catch (IOException e) when (e is DirectoryNotFoundException or FileNotFoundException)
        {
            throw new ArgumentException("Asset root or game Data directory does not exist.", e);
        }

        return current;
    }

    internal static string RegularFile(string path)
    {
        string full = Path.GetFullPath(path);
        string parent = Root(Path.GetDirectoryName(full) ?? throw new ArgumentException("Expected a file."));
        string name = Normalize(Path.GetFileName(full));
        try
        {
            ValidateEntry(Path.Combine(parent, name), directory: false);
        }
        catch (FileNotFoundException e)
        {
            throw new ArgumentException("Input file does not exist.", e);
        }
        return full;
    }

    // Callers validate the root once and pass only normalized relative names.
    internal static LooseFile ReadAt(string current, string normalized, Action<byte[]>? capture = null,
        Stream? output = null, CancellationToken token = default)
    {
        var parts = normalized.Split('\\');
        try
        {
            for (int i = 0; i < parts.Length; i++)
            {
                current = Path.Combine(current, parts[i]);
                ValidateEntry(current, directory: i < parts.Length - 1);
            }

            using var stream = File.OpenRead(current);
            return Hash(stream, normalized, stream.Length, capture, output, token);
        }
        catch (IOException e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(normalized, null, null);
        }
    }

    // Stage and hash the same bytes. Only image decoding needs a full buffer.
    internal static LooseFile Hash(Stream stream, string path, long length, Action<byte[]>? capture,
        Stream? output = null, CancellationToken token = default)
    {
        if (output != null || capture == null)
        {
            using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            // Avoid thousands of small synchronous disk reads during revalidation.
            var buffer = ArrayPool<byte>.Shared.Rent((int)Math.Clamp(length, 4096, 1024 * 1024));
            try
            {
                long remaining = length;
                while (remaining > 0)
                {
                    token.ThrowIfCancellationRequested();
                    int n = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
                    if (n == 0) throw new EndOfStreamException();
                    output?.Write(buffer, 0, n);
                    digest.AppendData(buffer, 0, n);
                    remaining -= n;
                }
                token.ThrowIfCancellationRequested();
                if (stream.ReadByte() != -1) throw new InvalidDataException("Source exceeds expected size.");
                return new(path, length, Convert.ToHexString(digest.GetHashAndReset()));
            }
            finally { ArrayPool<byte>.Shared.Return(buffer); }
        }
        if (length > PreviewLimit)
            throw new IOException("Preview exceeds 128 MiB.");
        byte[] bytes = new byte[checked((int)length)];
        stream.ReadExactly(bytes);
        var hash = Convert.ToHexString(SHA256.HashData(bytes));
        capture(bytes);
        return new(path, length, hash);
    }

    private static void ValidateEntry(string path, bool directory)
    {
        var flags = File.GetAttributes(path);
        if (flags.HasFlag(FileAttributes.ReparsePoint))
            throw new ArgumentException("Links and junctions are not supported.");
        if (flags.HasFlag(FileAttributes.Directory) != directory)
            throw new ArgumentException(directory ? "Expected a directory." : "Expected a file.");
    }
}
