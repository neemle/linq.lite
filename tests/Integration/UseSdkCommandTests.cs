using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UseSdkCommandTests
{
    [Theory]
    [InlineData("10.0.x", "10.0.0")]
    [InlineData("11.0.x", "11.0.0")]
    public void TheChannelIsWrittenAsItsFirstVersionAndTheSdkIsAskedForItsVersion(string channel, string version)
    {
        var root = Directory.CreateTempSubdirectory("use-sdk").FullName;
        var calls = new List<string>();
        var command = new UseSdkCommand(call =>
        {
            calls.Add(call.File + " " + string.Join(' ', call.Arguments));
            return new ProcessResult(7, "", "");
        });

        var code = command.Execute([channel], root);

        Assert.Equal(7, code);
        Assert.Equal(["dotnet --version"], calls);
        Assert.Equal(
            "{\"sdk\":{\"version\":\"" + version + "\",\"rollForward\":\"latestFeature\"}}\n",
            File.ReadAllText(Path.Join(root, "global.json")));
    }

    [Theory]
    [InlineData()]
    [InlineData("10.0.x", "extra")]
    [InlineData("10")]
    [InlineData("10.0.x\"}")]
    [InlineData("")]
    public void ABadArgumentWritesNothingAndExitsTwo(params string[] args)
    {
        var root = Directory.CreateTempSubdirectory("use-sdk").FullName;
        using var error = new StringWriter();

        Assert.Equal(2, new UseSdkCommand(error: error).Execute(args, root));
        Assert.Empty(Directory.GetFiles(root));
        Assert.Contains("usage: use-sdk <channel>", error.ToString(), StringComparison.Ordinal);
    }
}
