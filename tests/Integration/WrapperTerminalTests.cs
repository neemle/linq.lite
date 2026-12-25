using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class WrapperTerminalTests
{
    [Fact]
    public void EveryTerminalBehindAnAddedItemOrOperandIsInterceptedAndAnswersAsSystemLinq()
    {
        var source = WrapperTerminalPrograms.Source();

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
        var chains = ReportReader.Chains(Harness.Report(source).Report).ToList();
        Assert.Equal(WrapperTerminalPrograms.Sites, chains.Count);
        Assert.All(chains, chain => Assert.Equal(string.Empty, chain.Reason));
    }

    // System.Linq answers these from the added value or from a count, without the walk the generated code would do.
    [Theory]
    [InlineData("a.Skip(1).Where((x, i) => i > 0).Append(1).Last()", "LinkOutsideUnitTable")]
    [InlineData("a.Skip(1).Where((x, i) => i > 0).Append(1).Contains(1)", "LinkOutsideUnitTable")]
    public void AnAnswerThatDoesNotWalkThePartsLeavesTheChain(string chain, string reason)
    {
        var source = ChainPrograms.Wrap(ChainPrograms.Array(3), "Console.WriteLine(" + chain + ");");

        var refused = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(reason, refused.Reason);
        Parity.Untouched(source);
    }
}
