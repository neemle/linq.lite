using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DockerBuildCommandTests : IDisposable
{
    private static readonly string[] Arguments =
        ["-f", "docker/demo-aot.Dockerfile", "--build-arg", "CHANNEL=10.0", "--", "--target", "app", "-t", "img"];

    private static readonly string[] Fetch =
        ["build", "-f", "docker/demo-aot.Dockerfile", "--build-arg", "CHANNEL=10.0", "--target", "fetch", "."];

    private static readonly string[] Target =
    [
        "build", "-f", "docker/demo-aot.Dockerfile", "--build-arg", "CHANNEL=10.0",
        "--target", "app", "-t", "img", ".",
    ];

    private readonly StringWriter error = new();

    private readonly List<string[]> calls = [];

    [Fact]
    public void WhenEveryStepSucceedsEachRunsOnceAndNothingIsSaid()
    {
        var code = Run(0, 0);

        Assert.Equal(0, code);
        Assert.Equal([Fetch, Target], calls);
        Assert.Empty(error.ToString());
    }

    [Fact]
    public void AFetchThatFailsOnceIsTriedAgainAndTheRetryIsSaidWithTheStepAndItsExitCode()
    {
        var code = Run(17, 0, 0);

        Assert.Equal(0, code);
        Assert.Equal([Fetch, Fetch, Target], calls);
        var said = Assert.Single(error.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries));
        GateAssert.Names(said, "the fetch step");
        GateAssert.Names(said, "exit code 17");
        GateAssert.Names(said, "trying once more");
    }

    [Fact]
    public void AFetchThatFailsTwiceEndsWithTheSecondCodeAndTheTargetIsNotBuilt()
    {
        var code = Run(17, 18);

        Assert.Equal(18, code);
        Assert.Equal([Fetch, Fetch], calls);
    }

    [Fact]
    public void ATargetThatFailsIsNotTriedAgainAndNoRetryIsSaid()
    {
        var code = Run(0, 1);

        Assert.Equal(1, code);
        Assert.Equal([Fetch, Target], calls);
        Assert.Empty(error.ToString());
    }

    [Fact]
    public void ArgumentsWithoutTheSeparatorAreRefusedAndNothingIsBuilt()
    {
        var command = new DockerBuildCommand(Record, error, TimeSpan.Zero);

        var failure = Assert.Throws<ToolFailure>(() => command.Run(["--build-arg", "CHANNEL=10.0"]));

        GateAssert.Names(failure.Message, "usage: docker-build");
        Assert.Empty(calls);

        int Record(IReadOnlyList<string> arguments)
        {
            calls.Add([.. arguments]);
            return 0;
        }
    }

    public void Dispose()
    {
        error.Dispose();
    }

    private int Run(params int[] codes)
    {
        var next = new Queue<int>(codes);
        var command = new DockerBuildCommand(
            arguments =>
            {
                calls.Add([.. arguments]);
                return next.Dequeue();
            },
            error,
            TimeSpan.Zero);
        return command.Run(Arguments);
    }
}
