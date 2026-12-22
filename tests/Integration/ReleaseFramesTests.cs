using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReleaseFramesTests
{
    private const string Chain = """
        P.Capture = true;
        var count = new[] { 1, 2, 3 }.Where(x => P.Touch(x)).Count();
        Console.WriteLine("frames " + P.Prefixes.Count);

        static partial class P
        {
            public static bool Touch(int x)
            {
                Enter(0, K.Normal);
                return x > 1;
            }
        }

        """;

    [Fact]
    public void TheStackOfALambdaOfAGeneratedChainShowsAFrameOfAGeneratedTypeToTheReleaseChecks()
    {
        var source = ReleaseInvariantRuntime.Header + Chain + ReleaseInvariantRuntime.Support;

        var result = Harness.Run(source);

        Assert.Empty(result.Diagnostics);
        Assert.Null(result.Failure);
        Assert.NotEmpty(result.GeneratedSources);
        var frames = Assert.Single(result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        Assert.StartsWith("frames ", frames, StringComparison.Ordinal);
        Assert.NotEqual("frames 0", frames);
    }
}
