using Xunit;

namespace LinqLite.Integration.Tests;

// An indexed overload hides the Append, Prepend or Concat below it from the states; a later operator still sits on it.
public sealed class LaterBehindAddedTests
{
    private static readonly string[] Sources =
    [
        "a.Append(9).Where((x, i) => q(x + i))",
        "a.Prepend(0).Select((x, i) => x + i)",
        "l.Concat(a).Where((x, i) => q(x))",
        "a.Append(9).Select(f).Where((x, i) => q(i))",
    ];

    private static readonly string[] Links =
    [
        "TakeWhile(q)", "TakeWhile((x, i) => q(i))", "SkipWhile(q)", "SkipWhile((x, i) => q(i))",
        "SelectMany(x => new[] { x, f(x) })", "Chunk(2)", "Join(a, x => x, y => y, (x, y) => x + y)",
        "Distinct()", "DistinctBy(f)", "Zip(a)",
    ];

    // Index holds its position in the walk of the parts, as the indexed overload does.
    [Fact]
    public void AnIndexOverThemIsInterceptedAndAnswersAsSystemLinqDoes()
    {
        var chains = Sources.SelectMany(source => new[]
        {
            source + ".Index().Count()",
            source + ".Index().ToList()",
        });

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "Index");
    }

    // Left to System.Linq, each of them: the program gets no generated source and the report says why.
    [Fact]
    public void TheCodeCompilesAndAnswersAsSystemLinqDoes()
    {
        var chains = Sources.SelectMany(source => Links.SelectMany(link => new[]
        {
            source + "." + link + ".Count()",
            source + "." + link + ".ToList()",
        }));
        var program = LaterOperatorPrograms.Wrap(chains);

        Parity.Untouched(program);
        var reported = ReportReader.Chains(Harness.Report(program).Report)
            .Where(chain => chain.Chain.EndsWith(".Count", StringComparison.Ordinal)
                || chain.Chain.EndsWith(".ToList", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(Sources.Length * Links.Length * 2, reported.Count);
        Assert.All(reported, chain => Assert.Equal("LinkOutsideUnitTable", chain.Reason));
    }
}
