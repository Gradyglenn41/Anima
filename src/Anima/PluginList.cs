using System.Text;

namespace Anima;

public record PluginList(string Status, string[] Enabled, string? EncodingName = null)
{
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

    internal static PluginList Visible()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return local.Length == 0 ? new("unavailable", []) :
            Read(Path.Combine(local, "Skyrim Special Edition", "plugins.txt"));
    }

    // MO2's Creation game plugin uses the system encoding on Windows.
    // Code page zero here means the Windows ACP, not .NET's UTF-8 default.
    public static PluginList Read(string path)
    {
        try
        {
            return Decode(File.ReadAllBytes(path), CodePagesEncodingProvider.Instance.GetEncoding(0)?.CodePage);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new("unavailable", []);
        }
    }

    public static PluginList Decode(ReadOnlySpan<byte> bytes, int? windowsCodePage)
    {
        bool bom = bytes.StartsWith(Encoding.UTF8.Preamble);
        if (bom) bytes = bytes[Encoding.UTF8.Preamble.Length..];
        if (bytes.Contains((byte)0)) return new("uncertain", []);

        string? utf = TryDecode(bytes, Utf8);
        if (bom || windowsCodePage == 65001)
            return Parse(utf, "utf-8");

        var codePage = windowsCodePage is > 0
            ? CodePagesEncodingProvider.Instance.GetEncoding(windowsCodePage.Value,
                EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)
            : null;
        string? local = codePage is null ? null : TryDecode(bytes, codePage);
        if (utf is null)
            return Parse(local, codePage?.WebName);

        // BOM-less UTF-8 can also be valid ANSI. Expose a tentative reading
        // without promoting it to reliable plugin or archive evidence.
        bool ambiguous = local != utf && utf.Any(c => c > 127);
        return Parse(utf, "utf-8", ambiguous);
    }

    private static string? TryDecode(ReadOnlySpan<byte> bytes, Encoding encoding)
    {
        try { return encoding.GetString(bytes); }
        catch (DecoderFallbackException) { return null; }
    }

    private static PluginList Parse(string? text, string? encoding, bool ambiguous = false)
    {
        if (text is null || text.Contains('\uFFFD')) return new("uncertain", []);
        string[] enabled = text.Split('\n', StringSplitOptions.TrimEntries)
            .Where(line => line.StartsWith('*') && line.Length > 1)
            .Select(line => line[1..].Trim()).ToArray();
        return new(ambiguous ? "uncertain" : "partial", enabled, encoding);
    }
}
