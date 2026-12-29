using System.Net;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChannelsCommandTests
{
    private const string Index = """
        {"releases-index":[
         {"channel-version":"12.0","support-phase":"preview"},
         {"channel-version":"11.0","support-phase":"active"},
         {"channel-version":"9.0","support-phase":"maintenance"},
         {"channel-version":"7.0","support-phase":"eol"}]}
        """;

    [Fact]
    public void TheMatrixIsTheFloorAndTheLatestReleasedChannelOnOutputAndInTheStepOutputs()
    {
        var file = Path.Join(Directory.CreateTempSubdirectory("channels").FullName, "outputs");

        var (code, output, _, _) = Run((_, _) => (HttpStatusCode.OK, Index), file);

        Assert.Equal(0, code);
        Assert.Equal("sdks=[\"10.0.x\",\"11.0.x\"]" + Environment.NewLine, output);
        Assert.Equal("sdks=[\"10.0.x\",\"11.0.x\"]\n", File.ReadAllText(file));
    }

    [Fact]
    public void TheBranchesAreTheReleaseBranchOfEveryChannelAndMainWithTheLatestSdk()
    {
        using var output = new StringWriter();
        var command = new ChannelsCommand(
            () => new HttpClient(new StubHttp((_, _) => (HttpStatusCode.OK, Index))),
            new ToolContext(output, _ => null));

        Assert.Equal(0, command.Run(["branches"]));
        Assert.Equal(
            "legs=[{\"branch\":\"release/10.0\",\"sdk\":\"10.0.x\"},{\"branch\":\"release/11.0\",\"sdk\":\"11.0.x\"},"
                + "{\"branch\":\"main\",\"sdk\":\"11.0.x\"}]" + Environment.NewLine,
            output.ToString());
    }

    [Fact]
    public void AFailedFetchIsTriedFourTimesAndExitsTwo()
    {
        var (code, output, error, asked) = Run((_, _) => (HttpStatusCode.BadGateway, ""), null);

        Assert.Equal(2, code);
        Assert.Equal(4, asked);
        Assert.Equal("", output);
        Assert.StartsWith("channels: ", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("{\"releases-index\":{}}")]
    [InlineData("{\"releases-index\":[1]}")]
    [InlineData("{\"releases-index\":[{\"support-phase\":\"active\"}]}")]
    [InlineData("{\"releases-index\":[{\"support-phase\":\"active\",\"channel-version\":null},{\"support-phase\":"
        + "\"active\",\"channel-version\":\"11.0\"}]}")]
    [InlineData("{\"releases-index\":[{\"support-phase\":\"active\",\"channel-version\":\"ten\"},{\"support-phase\":"
        + "\"active\",\"channel-version\":\"11.0\"}]}")]
    [InlineData("{\"releases-index\":[{\"support-phase\":\"active\",\"channel-version\":\"99999999999.0\"},"
        + "{\"support-phase\":\"active\",\"channel-version\":\"11.0\"}]}")]
    [InlineData("{\"releases-index\":[{\"support-phase\":\"eol\",\"channel-version\":\"11.0\"}]}")]
    public void AnUnexpectedAnswerExitsTwoAndPrintsNoMatrix(string body)
    {
        var (code, output, error, _) = Run((_, _) => (HttpStatusCode.OK, body), null);

        Assert.Equal(2, code);
        Assert.Equal("", output);
        Assert.StartsWith("channels: ", error, StringComparison.Ordinal);
    }

    [Fact]
    public void AnArgumentIsAUsageError()
    {
        using var error = new StringWriter();

        Assert.Equal(2, new ChannelsCommand(error: error).Run(["x"]));
        Assert.Contains("usage: channels", error.ToString(), StringComparison.Ordinal);
    }

    private static (int Code, string Output, string Error, int Asked) Run(
        Func<string, int, (HttpStatusCode, string)> answer, string? file)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var stub = new StubHttp(answer);
        var context = new ToolContext(output, name => name == "GITHUB_OUTPUT" ? file : null);
        var command = new ChannelsCommand(() => new HttpClient(stub), context, error, TimeSpan.Zero);
        var code = command.Run([]);
        return (code, output.ToString(), error.ToString(), stub.Asked.Count);
    }
}
