using System.Text.Json;

namespace Anima;

public static class Program
{
    private const string Usage = "Anima.exe inspect (--game-root <game> | --base <asset-root>) --path <relative> [--pause]";

    public static int Main(string[] args)
    {
        bool pause = args is [.., "--pause"];
        int code = Run(pause ? args[..^1] : args, Console.Out, Console.Error);
        if (pause && !Console.IsInputRedirected && !Console.IsOutputRedirected)
        {
            Console.Error.WriteLine("Press Enter to close.");
            Console.ReadLine();
        }
        return code;
    }

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        if (args is ["--help"] or ["inspect", "--help"] or ["compare", "--help"])
        {
            output.WriteLine(Usage);
            output.WriteLine(CompareUsage);
            return 0;
        }

        try
        {
            if (args is ["compare", ..])
                return Compare(args, output, error);

            var (mode, root, path) = args switch
            {
                ["inspect", "--path", var p, var option, var dir] => (option, dir, p),
                ["inspect", var option, var dir, "--path", var p] => (option, dir, p),
                _ => throw new ArgumentException(Usage)
            };
            if (mode is not ("--base" or "--game-root") || root.StartsWith("--") || path.StartsWith("--"))
                throw new ArgumentException(Usage);

            bool game = mode == "--game-root";
            var file = Inspector.Inspect(root, path, game);
            var plugins = game ? PluginList.Visible() : new PluginList("not-applicable", []);
            output.WriteLine(JsonSerializer.Serialize(new
            {
                mode = game ? "game-root" : "base",
                file.Status, file.Path, file.Size, file.Sha256,
                provider = "unknown", profile = "unknown", plugins
            }, JsonSerializerOptions.Web));
            return file.Sha256 is null ? 1 : 0;
        }
        catch (ArgumentException e)
        {
            error.WriteLine($"invalid: {e.Message}");
            return 2;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            error.WriteLine("read-error: cannot inspect the requested file or directory.");
            return 3;
        }
    }

    private const string CompareUsage =
        "Anima.exe compare (--game-root <game> [--game-ini <ini>] | --base <root> [--base-archive <relative.bsa>] ...) " +
        "--source <folder|file.dds|file.bsa> [--path <relative>] ... [--only <relative.dds>] [--pause]";

    private static int Compare(string[] args, TextWriter output, TextWriter error)
    {
        string? root = null;
        bool game = false;
        List<Candidate> sources = [];
        List<string> archives = [];
        string? only = null;
        string? ini = null;
        for (int i = 1; i < args.Length; i += 2)
        {
            if (i + 1 == args.Length || args[i + 1].StartsWith("--") || string.IsNullOrWhiteSpace(args[i + 1]))
                throw new ArgumentException(CompareUsage);
            string value = args[i + 1];
            switch (args[i])
            {
                case "--base" or "--game-root" when root is null:
                    root = value;
                    game = args[i] == "--game-root";
                    break;
                case "--source":
                    sources.Add(new(value));
                    break;
                case "--base-archive":
                    archives.Add(value);
                    break;
                case "--game-ini" when ini is null:
                    ini = value;
                    break;
                case "--only" when only is null:
                    only = value;
                    break;
                case "--path" when i >= 3 && args[i - 2] == "--source":
                    sources[^1] = sources[^1] with { Relative = value };
                    break;
                default:
                    throw new ArgumentException(CompareUsage);
            }
        }
        if (root is null || sources.Count == 0)
            throw new ArgumentException(CompareUsage);
        var report = Comparison.Compare(root, game, sources, only, archives, ini);
        output.WriteLine(JsonSerializer.Serialize(report, JsonSerializerOptions.Web));
        if (only != null && report.Textures.Length == 0)
            error.WriteLine("No matching candidate path for --only.");
        return report.HasErrors ? 3 : 0;
    }
}
