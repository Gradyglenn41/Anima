using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Anima.Viewer;

// Pixel bounds of one image surface, before the linked zoom transform.
internal readonly record struct PreviewArea(double Width, double Height, double Zoom, int Panes)
{
    public int Target(int width, int height)
    {
        double fit = Math.Min(Width / width, Height / height);
        return DdsPreview.Target(Math.Max(width, height) * fit * Zoom, Panes, Zoom > 1);
    }
}

internal static class DdsPreview
{
    // Keep the original DDS and its hash untouched. Pfim decodes one existing
    // level using a private single-image header. Never synthesize pixels here.
    public static byte[] Level(byte[] original, int target, out int level)
    {
        level = 0;
        int Read(int offset) => BitConverter.ToInt32(original, offset);
        int width = Read(16), height = Read(12), levels = Read(28);
        if (levels <= 1 || Read(4) != 124 || Read(76) != 32 || (Read(80) & 4) == 0)
            return original;
        int start = 128;
        int block = System.Text.Encoding.ASCII.GetString(original, 84, 4) switch
        {
            "DXT1" or "ATI1" or "BC4U" or "BC4S" => 8,
            "DXT3" or "DXT5" or "ATI2" or "BC5U" or "BC5S" => 16,
            "DX10" => Read(128) switch
            {
                71 or 72 or 80 or 81 => 8,
                74 or 75 or 77 or 78 or 83 or 84 or 95 or 96 or 98 or 99 => 16,
                _ => 0
            },
            _ => 0
        };
        if (block == 0) return original;
        if (original.AsSpan(84, 4).SequenceEqual("DX10"u8)) start += 20;
        int offset = start;
        int Bytes() => checked(((width + 3) / 4) * ((height + 3) / 4) * block);
        while (level + 1 < levels && Math.Max(width, height) / 2 >= target)
        {
            offset = checked(offset + Bytes());
            width = Math.Max(1, width / 2);
            height = Math.Max(1, height / 2);
            level++;
        }
        int length = Bytes();
        if (offset > original.Length - length) throw new InvalidDataException("Truncated DDS level.");
        byte[] single = new byte[start + length];
        original.AsSpan(0, start).CopyTo(single);
        original.AsSpan(offset, length).CopyTo(single.AsSpan(start));
        void Set(int index, int value) => BitConverter.TryWriteBytes(single.AsSpan(index), value);
        Set(8, Read(8) & ~0x20000);
        Set(12, height);
        Set(16, width);
        Set(20, length);
        Set(28, 1);
        Set(108, 0x1000);
        return single;
    }

    public static int Target(double pixels, int panes, bool zoomed)
    {
        int limit = zoomed ? (panes <= 2 ? 8192 : 4096) : (panes <= 2 ? 4096 : 2048);
        int edge = 256;
        while (edge < limit && edge < pixels) edge *= 2;
        return edge;
    }

    // A TransformedBitmap retains its source. Copy reduced pixels out before
    // handing anything to the UI or the bounded thumbnail cache.
    public static BitmapSource Fit(BitmapSource image, int edge)
    {
        double ratio = (double)edge / Math.Max(image.PixelWidth, image.PixelHeight);
        if (ratio >= 1) return image;
        var small = new TransformedBitmap(image, new ScaleTransform(ratio, ratio));
        int stride = (small.PixelWidth * small.Format.BitsPerPixel + 7) / 8;
        byte[] pixels = new byte[stride * small.PixelHeight];
        small.CopyPixels(pixels, stride, 0);
        var copy = BitmapSource.Create(small.PixelWidth, small.PixelHeight, 96, 96, small.Format, null, pixels, stride);
        copy.Freeze();
        return copy;
    }
}
