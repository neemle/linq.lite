// Provenance: LINQ-377, FULL, round 1.
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChainLimitAttackTests
{
    private const string Usings =
        "using System;\nusing System.Linq;\n";

    private static string Projection(int filters) =>
        ".Select(x => new { x })"
        + string.Concat(Enumerable.Repeat(
            ".Where(y => y.x > 0)", filters));

    [Theory]
    [InlineData("", "NoTerminal")]
    [InlineData(".CountBy(y => y.x)", "LinkOutsideUnitTable")]
    public void UnsupportedEndDoesNotWarn(
        string end, string expectedReason)
    {
        var token = TestContext.Current.CancellationToken;
        token.ThrowIfCancellationRequested();

        var filters = ChainLimit.CallsBeforeTheLast
            + (end.Length == 0 ? 1 : 0);
        var source = Usings
            + "var sequence = new[] { 1 }"
            + Projection(filters) + end + ";\n"
            + "Console.WriteLine(sequence is not null);\n";

        var run = Harness.Report(source);

        token.ThrowIfCancellationRequested();
        Assert.DoesNotContain(run.Report,
            d => d.Id == ReportDescriptors.ChainTooLongId);
        var chain = Assert.Single(ReportReader.Chains(run.Report));
        Assert.Equal(expectedReason, chain.Reason);
    }

    [Fact]
    public void ExpressionTreeDoesNotWarn()
    {
        var token = TestContext.Current.CancellationToken;
        token.ThrowIfCancellationRequested();

        var source = Usings
            + "using System.Linq.Expressions;\n"
            + "Expression<Func<int[], int>> expression = data => data"
            + Projection(ChainLimit.CallsBeforeTheLast)
            + ".Count();\n"
            + "Console.WriteLine(expression.Parameters.Count);\n";

        var run = Harness.Report(source);

        token.ThrowIfCancellationRequested();
        Assert.DoesNotContain(run.Report,
            d => d.Id == ReportDescriptors.ChainTooLongId);
        var chain = Assert.Single(ReportReader.Chains(run.Report));
        Assert.Equal("ChainShapeNotSupported", chain.Reason);
    }

    [Fact]
    public void DuplicateArrayRootDoesNotWarn()
    {
        var token = TestContext.Current.CancellationToken;
        token.ThrowIfCancellationRequested();

        var twin = Usings
            + "file static class Init\n{\n"
            + "    internal static int Run() => new[] { 1 }"
            + Projection(ChainLimit.CallsBeforeTheLast)
            + ".Count();\n}\n";

        var run = Harness.Report(
            ["System.Console.WriteLine();\n", twin, twin], null);

        token.ThrowIfCancellationRequested();
        Assert.DoesNotContain(run.Report,
            d => d.Id == ReportDescriptors.ChainTooLongId);

        var chains = ReportReader.Chains(run.Report);
        Assert.Equal(2, chains.Length);
        Assert.All(chains, chain =>
            Assert.Equal(("LocationNotInterceptable", "Select"),
                (chain.Reason, chain.Link)));
    }
}
