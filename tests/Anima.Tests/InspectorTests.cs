using System.Text.Json;

namespace Anima.Tests;

public sealed class InspectorTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("Anima Tests ").FullName;
    private const string Relative = @"textures\test\road.dds";
    private const string Alpha = "8ED3F6AD685B959EAD7022518E1AF76CD816F8E8EC7CCDDA1ED4018E8F2223F8";

    public void Dispose() => Directory.Delete(root, recursive: true);

    private string CreateAsset(string directory, string content = "alpha")
    {
        string file = Path.Combine(directory, Relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
        return file;
    }

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        return (Program.Run(args, output, error), output.ToString(), error.ToString());
    }

    [Fact]
    public void StandaloneNormalizesAndDoesNotModifyInputs()
    {
        var file = CreateAsset(root);
        var modified = File.GetLastWriteTimeUtc(file);
        var result = Run("inspect", "--path", "textures/test/road.dds", "--base", root);
        Assert.Equal(0, result.Code);
        Assert.Empty(result.Error);
        using var json = JsonDocument.Parse(result.Output);
        var value = json.RootElement;
        Assert.Equal("visible", value.GetProperty("status").GetString());
        Assert.Equal(Relative, value.GetProperty("path").GetString());
        Assert.Equal(5, value.GetProperty("size").GetInt64());
        Assert.Equal(Alpha, value.GetProperty("sha256").GetString());
        Assert.Equal("not-applicable", value.GetProperty("plugins").GetProperty("status").GetString());
        Assert.Equal("alpha", File.ReadAllText(file));
        Assert.Equal(modified, File.GetLastWriteTimeUtc(file));
        Assert.Equal(file, Assert.Single(Directory.GetFiles(root, "*", SearchOption.AllDirectories)));
    }

    [Fact]
    public void GameModeOnlyChecksDataEvenWhenBaseHasASimilarFile()
    {
        CreateAsset(root, "different");
        string data = Directory.CreateDirectory(Path.Combine(root, "Data")).FullName;
        Assert.Equal("unresolved", Inspector.Inspect(root, Relative, true).Status);
        CreateAsset(data);
        Assert.Equal(Alpha, Inspector.Inspect(root, Relative, true).Sha256);
        Assert.NotEqual(Alpha, Inspector.Inspect(root, Relative, false).Sha256);
    }

    [Fact]
    public void EqualContentDoesNotEstablishIdentity()
    {
        foreach (var folder in new[] { "A", "B" })
        {
            var path = Path.Combine(root, folder);
            CreateAsset(path);
            var result = Run("inspect", "--base", path, "--path", Relative);
            using var json = JsonDocument.Parse(result.Output);
            var value = json.RootElement;
            Assert.Equal(Alpha, value.GetProperty("sha256").GetString());
            Assert.Equal("unknown", value.GetProperty("provider").GetString());
            Assert.Equal("unknown", value.GetProperty("profile").GetString());
        }
    }

    [Fact]
    public void MissingLooseFileIsUnresolvedAndEmptyFileIsVisible()
    {
        var missing = Run("inspect", "--base", root, "--path", Relative);
        Assert.Equal(1, missing.Code);
        using var json = JsonDocument.Parse(missing.Output);
        Assert.Equal("unresolved", json.RootElement.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("sha256").ValueKind);
        CreateAsset(root, "");
        var empty = Inspector.Inspect(root, Relative, false);
        Assert.Equal(0L, empty.Size);
        Assert.Equal("visible", empty.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(@"..\secret.dds")]
    [InlineData("a/../secret.dds")]
    [InlineData(@"C:\outside.dds")]
    [InlineData("C:outside.dds")]
    [InlineData(@"\absolute.dds")]
    [InlineData(@"\\server\share\a.dds")]
    [InlineData(@"\\?\C:\a.dds")]
    [InlineData("road.dds:stream")]
    [InlineData("a//road.dds")]
    [InlineData("a./road.dds")]
    [InlineData("a /road.dds")]
    [InlineData("textures/NUL.dds")]
    [InlineData("COM¹.dds")]
    [InlineData("*.dds")]
    public void RejectsUnsafePathEvenIfParentIsAbsent(string path)
    {
        Assert.Equal(2, Run("inspect", "--base", root, "--path", path).Code);
    }

    [Fact]
    public void RejectsBadRootsAndDirectoriesAsFiles()
    {
        string file = CreateAsset(root);
        Assert.Equal(2, Run("inspect", "--game-root", root, "--path", Relative).Code);
        Assert.Equal(2, Run("inspect", "--base", file, "--path", Relative).Code);
        Assert.Equal(2, Run("inspect", "--base", root, "--path", "textures").Code);
        Assert.Equal(2, Run("inspect", "--base", Path.Combine(root, "absent"), "--path", Relative).Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("inspect --path road.dds")]
    [InlineData("inspect --base A --game-root B --path road.dds")]
    [InlineData("inspect --base A --base B")]
    [InlineData("inspect --path a --path b")]
    [InlineData("scan --base A --path b")]
    public void RejectsMalformedCommands(string line)
    {
        var result = Run(line.Split(' '));
        Assert.Equal(2, result.Code);
        Assert.Empty(result.Output);
        Assert.StartsWith("invalid:", result.Error);
    }

    [Fact]
    public void SharingViolationIsNotAbsence()
    {
        using var held = File.Open(CreateAsset(root), FileMode.Open, FileAccess.Read, FileShare.None);
        var result = Run("inspect", "--base", root, "--path", Relative);
        Assert.Equal(3, result.Code);
        Assert.StartsWith("read-error:", result.Error);
    }

    [Fact]
    public void PluginsArePartialAndRespectExplicitEnablementAndOrder()
    {
        var file = Path.Combine(root, "plugins.txt");
        Assert.Equal("unavailable", PluginList.Read(file).Status);
        File.WriteAllText(file, "# header\n*Second.esl\nDisabled.esp\n\n*First.esp\n");
        var list = PluginList.Read(file);
        Assert.Equal("partial", list.Status);
        Assert.Equal(new[] { "Second.esl", "First.esp" }, list.Enabled);
        File.WriteAllText(file, "*First.esp\n*Second.esl");
        Assert.Equal(new[] { "First.esp", "Second.esl" }, PluginList.Read(file).Enabled);
    }
}
