// The four lanes of the new core together: every sink over every root, with the size switch off and on.
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.Integration;

public sealed class CoreJoinTests
{
    private static readonly Dictionary<string, string> Switched = new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
        ["LinqLiteCore"] = "true",
    };

    [Fact]
    public void EverySinkOverEveryRootAnswersAsSystemLinqDoes()
    {
        var source = CoreJoinPrograms.Every();

        var run = Parity.AssertIntercepted(Harness.Classic(source), Harness.Run(source, Switched));

        Assert.Equal(CoreJoinPrograms.Sites, run.GeneratedSources.Count(
            text => text.Contains(" Walk(", StringComparison.Ordinal)));
    }

    [Fact]
    public void UnderTheSizeSwitchTheCoreAnswersAsThatSystemLinqDoes() =>
        SizeOptHost.AssertSame(CoreJoinPrograms.Every(), Switched);
}
