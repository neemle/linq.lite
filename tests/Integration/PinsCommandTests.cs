using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class PinsCommandTests
{
    private const string Older = "10.0.405-alpine3.24-aot";
    private const string Newer = "10.0.406-alpine3.24-aot";
    private const string Floating = "10.0-alpine-aot";

    [Fact]
    public void RefreshPinsTheStageToTheExactTagThatTheFloatingTagPointsAtAndKeepsEveryOtherLine()
    {
        var registry = Registry(Newer);
        using var workspace = new PinsWorkspace("10.0.100", PinsWorkspace.Stage("10.0", Older));
        var before = workspace.Dockerfile.Split('\n');

        var (code, output) = workspace.Run("refresh", registry);

        var after = workspace.Dockerfile.Split('\n');
        Assert.Equal(0, code);
        Assert.Equal(PinsWorkspace.Stage("10.0", Newer, FakeRegistry.DigestOf(Newer)), after[1]);
        Assert.Contains(Newer, output);
        Assert.Equal(before.Where((_, i) => i != 1), after.Where((_, i) => i != 1));
    }

    [Fact]
    public void ARefreshedDockerfilePassesTheCheckAndASecondRefreshChangesNothing()
    {
        var registry = Registry(Newer);
        using var workspace = new PinsWorkspace("10.0.100", PinsWorkspace.Stage("10.0", Older));
        workspace.Run("refresh", registry);
        var refreshed = workspace.Dockerfile;

        var check = workspace.Run("check", registry);
        var again = workspace.Run("refresh", registry);

        Assert.Equal(0, check.ExitCode);
        Assert.Equal(0, again.ExitCode);
        Assert.Contains("unchanged", again.Output);
        Assert.Equal(refreshed, workspace.Dockerfile);
    }

    [Fact]
    public void CheckFailsAndChangesNothingWhenTheStageCarriesNoDigest()
    {
        var registry = Registry(Older);
        using var workspace = new PinsWorkspace("10.0.100", PinsWorkspace.Stage("10.0", Older));
        var before = workspace.Dockerfile;

        var (code, output) = workspace.Run("check", registry);

        Assert.Equal(1, code);
        Assert.Contains("carries no digest", output);
        Assert.Equal(before, workspace.Dockerfile);
    }

    [Fact]
    public void CheckFailsWhenTheFloatingTagHasMovedPastTheStage()
    {
        var registry = Registry(Newer);
        using var workspace = new PinsWorkspace(
            "10.0.100",
            PinsWorkspace.Stage("10.0", Older, FakeRegistry.DigestOf(Older)));

        var (code, output) = workspace.Run("check", registry);

        Assert.Equal(1, code);
        Assert.Contains($"{Floating} has moved past {Older}", output);
    }

    [Fact]
    public void CheckFailsWhenTheTagOfTheStageNoLongerHasItsDigest()
    {
        var registry = Registry(Older);
        using var workspace = new PinsWorkspace(
            "10.0.100",
            PinsWorkspace.Stage("10.0", Older, FakeRegistry.DigestOf("another image")));

        var (code, output) = workspace.Run("check", registry);

        Assert.Equal(1, code);
        Assert.Contains("no longer has the digest of the stage", output);
    }

    [Fact]
    public void RefreshLeavesTheStageAloneWhenTheFloatingTagMovedToAnotherAlpineRelease()
    {
        var registry = Registry(Older);
        registry.Publish("10.0.405-alpine3.25-aot");
        registry.Point(Floating, "10.0.405-alpine3.25-aot");
        using var workspace = new PinsWorkspace("10.0.100", PinsWorkspace.Stage("10.0", Older));
        var before = workspace.Dockerfile;

        var (code, output) = workspace.Run("refresh", registry);

        Assert.Equal(0, code);
        Assert.Contains("another Alpine release", output);
        Assert.Equal(before, workspace.Dockerfile);
    }

    [Theory]
    [InlineData("check")]
    [InlineData("refresh")]
    public void AnUnreachableRegistryIsAFailureAndNeverAGreenCheckOrAnEdit(string subcommand)
    {
        var registry = Registry(Newer);
        registry.Unreachable = true;
        using var workspace = new PinsWorkspace("10.0.100", PinsWorkspace.Stage("10.0", Older));
        var before = workspace.Dockerfile;

        var (code, output) = workspace.Run(subcommand, registry);

        Assert.Equal(2, code);
        Assert.Contains("unreachable", output);
        Assert.Equal(before, workspace.Dockerfile);
    }

    [Fact]
    public void CheckFailsWhenTheCommittedFloorIsAboveTheSdkOfAnImage()
    {
        var registry = Registry(Older);
        using var workspace = new PinsWorkspace(
            "10.0.999",
            PinsWorkspace.Stage("10.0", Older, FakeRegistry.DigestOf(Older)));

        var (code, output) = workspace.Run("check", registry);

        Assert.Equal(1, code);
        Assert.Contains("below the global.json floor 10.0.999", output);
    }

    [Fact]
    public void CheckReportsAChannelOfTheMatrixThatHasNoStageAndIgnoresPrereleaseAndEndOfLifeChannels()
    {
        var registry = Registry(Older);
        registry.Publish("11.0.101-alpine3.24-aot");
        registry.Point("11.0-alpine-aot", "11.0.101-alpine3.24-aot");
        registry.Offer("11.0", "active");
        registry.Offer("12.0", "preview");
        using var one = new PinsWorkspace("10.0.100", PinsWorkspace.Stage("10.0", Older, FakeRegistry.DigestOf(Older)));
        using var both = new PinsWorkspace(
            "10.0.100",
            PinsWorkspace.Stage("10.0", Older, FakeRegistry.DigestOf(Older)),
            PinsWorkspace.Stage("11.0", "11.0.101-alpine3.24-aot", FakeRegistry.DigestOf("11.0.101-alpine3.24-aot")));

        var missing = one.Run("check", registry);
        var complete = both.Run("check", registry);

        Assert.Equal(1, missing.ExitCode);
        Assert.Contains("no stage sdk-11.0", missing.Output);
        Assert.Equal(0, complete.ExitCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("check refresh")]
    [InlineData("update")]
    public void AnythingButOneKnownSubcommandIsAUsageError(string words)
    {
        var args = words.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        using var workspace = new PinsWorkspace("10.0.100", PinsWorkspace.Stage("10.0", Older));
        using var http = new HttpClient(Registry(Older));
        using var output = new StringWriter();

        var code = PinsCommand.Execute(args, workspace.Root, http, output);

        Assert.Equal(2, code);
        Assert.Contains("usage: pins", output.ToString());
    }

    private static FakeRegistry Registry(string newest)
    {
        var registry = new FakeRegistry();
        registry.Publish(Older, "10.0.404-alpine3.24-aot", "10.0.406-alpine3.24-aot", "10.0.406-alpine3.25-aot");
        registry.Publish(newest);
        registry.Point(Floating, newest);
        registry.Offer("10.0", "maintenance");
        registry.Offer("9.0", "eol");
        return registry;
    }
}
