using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pfim;

namespace Anima.Viewer;

internal record Preview(Provider Provider, Sample Sample, BitmapSource? Image, string Detail)
{
    // One capture and decode across Overview, Inspect and batch review.
    private static readonly SemaphoreSlim Decoder = new(1);
    private int width, height, decodedTarget;

    public bool NeedsDetail(PreviewArea area) => Image != null &&
        Math.Min(area.Target(width, height), Math.Max(width, height)) != decodedTarget;

    public static Preview Load(string path, string root, TextureSource? source, long? expectedSize = null,
        int target = 8192, CancellationToken token = default, PreviewArea? area = null)
    {
        Decoder.Wait(token);
        try { return Read(path, root, source, expectedSize, target, token, area); }
        finally { Decoder.Release(); }
    }

    private static Preview Read(string path, string root, TextureSource? source, long? expectedSize,
        int target, CancellationToken token, PreviewArea? area)
    {
        var provider = source?.Provider ?? new Provider(0, root, "baseline");
        byte[]? data = null;
        // Still compare fresh hashes when the known map is too large to decode.
        Action<byte[]>? capture = expectedSize > Inspector.PreviewLimit ? null : bytes => data = bytes;
        Sample sample;
        try
        {
            if (source is null)
            {
                var file = Inspector.ReadAt(root, path, capture);
                sample = new(0, file.Status, file.Size, file.Sha256);
            }
            else sample = source.Lookup(path, capture);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            sample = new(provider.Id, "read-error");
        }
        token.ThrowIfCancellationRequested();
        if (sample.Size == 0) return new(provider, sample, null, "Empty DDS");
        if (sample.Sha256 != null && sample.Size > Inspector.PreviewLimit)
            return new(provider, sample, null, "Preview exceeds 128 MiB");
        if (sample.Status != "visible" || data is null)
            return new(provider, sample, null, sample.Status switch
            {
                "unresolved" => "Unresolved · no visible loose file",
                "missing" => "Missing from this source",
                "ambiguous" => "Ambiguous member path",
                _ when provider.Kind == "bsa" => "Archive read failed · refresh after changes",
                _ => "Read failed or file exceeds 128 MiB"
            });
        try
        {
            if (data.Length < 128 || !data.AsSpan(0, 4).SequenceEqual("DDS "u8))
                return new(provider, sample, null, "Invalid DDS header");
            using var input = new MemoryStream(data);
            var header = new DdsHeader(input);
            if (header.Width is 0 or > 8192 || header.Height is 0 or > 8192 ||
                header.Depth > 1 || header.MipMapCount > 15 || header.Caps2 != 0)
                return new(provider, sample, null, "Unsupported dimensions or texture type");
            if (data.AsSpan(84, 4).SequenceEqual("DX10"u8) &&
                (data.Length < 148 || BitConverter.ToUInt32(data, 132) != 3 ||
                 (BitConverter.ToUInt32(data, 136) & 4) != 0 || BitConverter.ToUInt32(data, 140) != 1))
                return new(provider, sample, null, "Expected one 2D texture");
            int w = (int)header.Width, h = (int)header.Height;
            if (area.HasValue) target = area.Value.Target(w, h);
            var level = DdsPreview.Level(data, target, out int mip);
            using var dds = Dds.Create(level, new PfimConfig());
            var format = dds.Format switch
            {
                ImageFormat.Rgba32 => PixelFormats.Bgr32,
                ImageFormat.Rgb24 => PixelFormats.Bgr24,
                ImageFormat.Rgb8 => PixelFormats.Gray8,
                _ => throw new NotSupportedException()
            };
            var image = BitmapSource.Create(dds.Width, dds.Height, 96, 96, format, null, dds.Data, dds.Stride);
            image.Freeze();
            string encoding = dds.Header10?.DxgiFormat.ToString() ?? dds.Header.PixelFormat.FourCC.ToString();
            if ((uint)header.PixelFormat.FourCC == 0) encoding = dds.Format.ToString();
            var output = DdsPreview.Fit(image, target);
            string detail = mip > 0 ? $"Mip {mip} · " : output != image ? "Scaled · " : "Native · ";
            detail += $"{output.PixelWidth} × {output.PixelHeight}";
            if (output != image || mip > 0) detail += $" of {header.Width} × {header.Height}";
            return new(provider, sample, output, $"{detail}   ·   {encoding}")
                { width = w, height = h, decodedTarget = Math.Min(target, Math.Max(w, h)) };
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return new(provider, sample, null, "Unsupported or damaged DDS");
        }
    }
}
