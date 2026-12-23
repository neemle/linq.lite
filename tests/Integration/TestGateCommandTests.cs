using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class TestGateCommandTests : IDisposable
{
    private readonly DirectoryInfo work = Directory.CreateTempSubdirectory("test-gate-");

    [Fact]
    public void TwoCompleteProjectsPassAndTheOutputNamesTheListedAndRunCasesOfEach()
    {
        Write(ShardGateFixture.Both());
        using var output = new StringWriter();

        var code = Command(output, Needs("success", "success")).Run(Arguments());

        Assert.Equal(0, code);
        GateAssert.Names(output.ToString(), "- Allocation: test cases listed ");
        GateAssert.Names(output.ToString(), "- Integration: test cases listed ");
    }

    [Theory]
    [InlineData("failure")]
    [InlineData("cancelled")]
    [InlineData("skipped")]
    public void ALegThatDidNotSucceedFailsTheGateByNameEvenWhenEveryManifestIsThere(string result)
    {
        Write(ShardGateFixture.Both());
        using var output = new StringWriter();

        var failure = Assert.Throws<ToolFailure>(() => Command(output, Needs(result, "success")).Run(Arguments()));

        GateAssert.Names(failure.Message, $"test-alloc: {result}");
    }

    [Fact]
    public void ALegWhoseManifestIsMissingFailsTheGateEvenThoughEveryJobSucceeded()
    {
        Write(ShardGateFixture.Both());
        File.Delete(Path.Join(work.FullName, ShardFiles.Manifest("Allocation", 1)));
        using var output = new StringWriter();

        var failure = Assert.Throws<ToolFailure>(() => Command(output, Needs("success", "success")).Run(Arguments()));

        GateAssert.Names(failure.Message, "FAIL Allocation: shard 1 of 2 is missing");
    }

    [Fact]
    public void ACopiedManifestFileIsAnIndexTwiceAndTheCopiedOverLegIsMissing()
    {
        Write(ShardGateFixture.Both());
        var source = Path.Join(work.FullName, ShardFiles.Manifest("Integration", 0));
        File.Copy(source, Path.Join(work.FullName, ShardFiles.Manifest("Integration", 2)), true);
        using var output = new StringWriter();

        var failure = Assert.Throws<ToolFailure>(() => Command(output, Needs("success", "success")).Run(Arguments()));

        GateAssert.Names(failure.Message, "FAIL Integration: shard 0 appears more than once");
        GateAssert.Names(failure.Message, "FAIL Integration: shard 2 of 4 is missing");
    }

    [Fact]
    public void AProjectNobodyListedIsAFailureOfTheGate()
    {
        Write(ShardGateFixture.Integrations);
        using var output = new StringWriter();

        var failure = Assert.Throws<ToolFailure>(() => Command(output, Needs("success", "success")).Run(Arguments()));

        GateAssert.Names(failure.Message, "FAIL Allocation: no shard manifest was found");
    }

    [Fact]
    public void TheManifestsOfAnotherChannelDoNotPassTheGateOfThisOne()
    {
        Write(ShardGateFixture.Both());
        using var output = new StringWriter();
        var arguments = new[] { "11.0.x", work.FullName, "Allocation", "Integration" };

        var failure = Assert.Throws<ToolFailure>(() => Command(output, Needs("success", "success")).Run(arguments));

        GateAssert.Names(failure.Message, "is of channel 10.0.x, this gate is of channel 11.0.x");
    }

    [Fact]
    public void AnUnreadableNeedsValueIsRefusedBeforeAnyManifestIsRead()
    {
        Write(ShardGateFixture.Both());
        using var output = new StringWriter();

        var failure = Assert.Throws<ToolFailure>(() => Command(output, null).Run(Arguments()));

        GateAssert.Names(failure.Message, "the needs results are not set");
    }

    [Fact]
    public void ADirectoryThatDoesNotExistIsRefused()
    {
        using var output = new StringWriter();
        var arguments = new[] { ShardGateFixture.Channel, Path.Join(work.FullName, "none"), "Integration" };

        var failure = Assert.Throws<ToolFailure>(() => Command(output, Needs("success", "success")).Run(arguments));

        GateAssert.Names(failure.Message, "the manifest directory does not exist");
    }

    [Theory]
    [InlineData("")]
    [InlineData("10.0.x")]
    [InlineData("10.0.x somewhere")]
    public void TheGateNeedsAChannelADirectoryAndAtLeastOneProject(string arguments)
    {
        using var error = new StringWriter();

        var code = Commands.Run(["test-gate", .. arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries)], error);

        Assert.Equal(1, code);
        GateAssert.Names(error.ToString(), "usage: test-gate <channel> <manifest dir> <project> [<project> ...]");
    }

    public void Dispose()
    {
        work.Delete(true);
    }

    private static TestGateCommand Command(StringWriter output, string? needs)
    {
        return new TestGateCommand(new ToolContext(output, name => name == "NEEDS" ? needs : null));
    }

    private static string Needs(string alloc, string shard)
    {
        return $$$"""
            {"test-alloc":{"result":"{{{alloc}}}"},"test-shard":{"result":"{{{shard}}}"},
            "channels":{"result":"success"}}
            """;
    }

    private string[] Arguments()
    {
        return [ShardGateFixture.Channel, work.FullName, .. ShardGateFixture.Projects];
    }

    private void Write(IEnumerable<ShardManifest> manifests)
    {
        foreach (var manifest in manifests)
        {
            var file = ShardFiles.Manifest(manifest.Identity.Project, manifest.Index);
            ManifestFiles.Write(work.FullName, file, manifest);
        }
    }
}
