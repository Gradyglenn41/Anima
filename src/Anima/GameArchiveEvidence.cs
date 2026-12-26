using Mutagen.Bethesda;
using Mutagen.Bethesda.Archives;

namespace Anima;

// Evidence only. Neither an INI provided by the caller nor the visible plugin
// list proves the complete effective configuration of a running game.
public record GameArchiveEvidence(string Status, PluginList Plugins, string[] Ini,
    string[] Implicit, string[] Enabled)
{
    internal static GameArchiveEvidence Discover(string data, string ini, PluginList plugins)
    {
        if (!ini.EndsWith(".ini", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Supply a Skyrim INI file.");

        using var input = File.OpenRead(Inspector.RegularFile(ini));
        var configured = Archive.GetIniListings(GameRelease.SkyrimSE, input)
            .Select(name => name.String).Where(TextureSource.IsBsa).ToArray();
        List<string> implicitPlugins = ["Skyrim.esm", "Update.esm", "Dawnguard.esm",
            "HearthFires.esm", "Dragonborn.esm"];
        string ccc = Path.Combine(Path.GetDirectoryName(data)!, "Skyrim.ccc");
        if (File.Exists(ccc))
            implicitPlugins.AddRange(File.ReadLines(Inspector.RegularFile(ccc)).Select(s => s.Trim())
                .Where(s => s.Length > 0 && !s.StartsWith('#')));

        string[] Present(IEnumerable<string> names) => names
            .Where(name => IsName(name) && File.Exists(Path.Combine(data, name)))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        IEnumerable<string> Associated(IEnumerable<string> names)
        {
            foreach (string name in names)
            {
                if (!IsName(name) || Path.GetExtension(name).ToLowerInvariant() is not (".esm" or ".esp" or ".esl"))
                    continue;
                if (!File.Exists(Path.Combine(data, name))) continue;
                string stem = Path.GetFileNameWithoutExtension(name);
                yield return stem + ".bsa";
                yield return stem + " - Textures.bsa";
            }
        }

        return new("partial", plugins, Present(configured), Present(Associated(implicitPlugins)),
            plugins.Status == "partial" ? Present(Associated(plugins.Enabled)) : []);
    }

    private static bool IsName(string name) =>
        !name.Contains('\uFFFD') && Inspector.Normalize(name) == Path.GetFileName(name);

    internal IEnumerable<string> Names() =>
        Ini.Concat(Implicit).Concat(Enabled).Distinct(StringComparer.OrdinalIgnoreCase);
}
