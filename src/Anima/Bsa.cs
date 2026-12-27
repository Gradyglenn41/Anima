using Mutagen.Bethesda;
using Mutagen.Bethesda.Archives;
using Mutagen.Bethesda.Archives.Exceptions;

namespace Anima;

// Keep member names and stream factories together. A member name is never a
// host filesystem path, even if a loose candidate has the same relative name.
internal static class Bsa
{
    public static IEnumerable<IArchiveFile> Index(string path)
    {
        using var input = File.OpenRead(path);
        Span<byte> signature = stackalloc byte[8];
        input.ReadExactly(signature);
        if (!signature[..4].SequenceEqual("BSA\0"u8) ||
            System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(signature[4..]) != 105)
            throw new InvalidDataException("Expected a Skyrim SE BSA.");
        var reader = Archive.CreateReader(GameRelease.SkyrimSE, path);
        return reader.Files;
    }

    public static LooseFile Read(IArchiveFile member, Action<byte[]>? capture = null,
        Stream? output = null, CancellationToken token = default)
    {
        using var stream = member.AsStream();
        var file = Inspector.Hash(stream, member.Path, member.Size, capture, output, token);
        if (stream.Position != member.Size)
            throw new InvalidDataException("Incomplete BSA entry.");
        return file;
    }

    public static bool ReadFailure(Exception e) => e is ArchiveException or IOException or
        InvalidDataException or UnauthorizedAccessException or ArgumentException or
        IndexOutOfRangeException or OverflowException or NotSupportedException;
}
