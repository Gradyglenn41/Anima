using System.Text;

namespace Anima.Tests;

public class PluginEncodingTests
{
    private const string Text = "# Test\r\n*Été.esp\r\nDisabled.esp\r\n*Crème.esl\n";

    [Theory]
    [InlineData(true, 1252, "partial")]
    [InlineData(false, 1252, "uncertain")]
    [InlineData(false, 65001, "partial")]
    public void Utf8PreservesEnabledOrder(bool bom, int page, string expected)
    {
        byte[] prefix = bom ? Encoding.UTF8.GetPreamble() : [];
        var result = PluginList.Decode([.. prefix, .. Encoding.UTF8.GetBytes(Text)], page);
        Assert.Equal(expected, result.Status);
        Assert.Equal(["Été.esp", "Crème.esl"], result.Enabled);
    }

    [Fact]
    public void Windows1252UsesSystemEncodingWhenUtf8IsInvalid()
    {
        byte[] bytes = CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetBytes(Text);
        var result = PluginList.Decode(bytes, 1252);
        Assert.Equal("partial", result.Status);
        Assert.Equal("windows-1252", result.EncodingName);
        Assert.Equal(["Été.esp", "Crème.esl"], result.Enabled);
    }

    [Fact]
    public void InvalidBomPayloadDoesNotSilentlyFallBack()
    {
        var result = PluginList.Decode([0xef, 0xbb, 0xbf, 42, 0xe9], 1252);
        Assert.Equal("uncertain", result.Status);
        Assert.Empty(result.Enabled);
    }
}
