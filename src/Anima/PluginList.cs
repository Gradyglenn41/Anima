namespace Anima;

public record PluginList(string Status, string[] Enabled)
{
    // SSE plugins.txt exposes explicit entries only. Its presence does not prove
    // that a particular profile is active or that this installation owns it.
    public static PluginList Read(string path)
    {
        try
        {
            var enabled = File.ReadLines(path)
                .Select(line => line.Trim())
                .Where(line => line.StartsWith('*') && line.Length > 1)
                .Select(line => line[1..].Trim())
                .ToArray();
            return new("partial", enabled);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new("unavailable", []);
        }
    }
}
