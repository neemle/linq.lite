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
        "TakeWhile(q)", "TakeWhile((x, i) => q(i))", "SkipWhile(q)", "SkipWhile((x, i) => q(i))", "Index()",
        "SelectMany(x => new[] { x, f(x) })", "Chunk(2)", "Join(a, x => x, y => y, (x, y) => x + y)",
        "Distinct()", "DistinctBy(f)", "Zip(a)",
    ];

    [Fact]
    public void TheCodeCompilesAndAnswersAsSystemLinqDoes()
    {
        var chains = Sources.SelectMany(source => Links.SelectMany(link => new[]
        {
            source + "." + link + ".Count()",
            source + "." + link + ".ToList()",
        }));
        var program = LaterOperatorPrograms.Wrap(chains);

        var classic = Harness.Classic(program);
        var generated = Harness.Run(program);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Parity.AssertSame(classic, generated);
    }
}
