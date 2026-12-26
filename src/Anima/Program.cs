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
        if (args is ["--help"] or ["inspect", "--help"])
        {
            output.WriteLine(Usage);
            return 0;
        }

        try
        {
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
            var plugins = game ? ReadPlugins() : new PluginList("not-applicable", []);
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

    private static PluginList ReadPlugins()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return local.Length == 0 ? new("unavailable", []) :
            PluginList.Read(Path.Combine(local, "Skyrim Special Edition", "plugins.txt"));
    }
}
