using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// The three Aggregate overloads over one chain per partition state: the start value, one call per delivered element in
// order, the result selector once, and the delegate checks before any call.
public sealed class PartitionFoldTests
{
    private const string Unseeded = "Aggregate(W.F)";

    private const string Seeded = "Aggregate(100, W.F)";

    private const string Selected = "Aggregate(100, W.F, W.R)";

    // Each chain hands on 3 and then 4, and Upto is the element that fills its limit.
    private static readonly ArmedRow[] Limited =
    [
        new(".Skip(2).Take(2)", 4, From: 3),
        new(".Select(W.U).Skip(2).Take(2)", 4, From: 3),
        new(".Skip(2).Take(2).Select(W.U)", 4, From: 3),
        new(".Skip(1).Take(3).Where(W.P)", 4, From: 2),
        new(".Where(W.P).Skip(1).Take(2)", 4),
        new(".Where(W.P).Select(W.U).Skip(1).Take(2)", 4),
        new(".Select(W.U).Where(W.P).Skip(1).Take(2)", 4),
        new(".Where(W.P).Skip(1).Where(W.Q).Take(2)", 4),
        new(".Where(W.P).Take(3).Where(W.Q).Skip(1)", 4),
        new(".Where(W.P).Skip(1).Take(2).Select(W.U)", 4),
        new(".Where(W.P).Take(3).Select(W.U).Skip(1)", 4),
    ];

    private static readonly ArmedRow[] One =
    [
        new(".Take(1)", 1),
        new(".Select(W.U).Take(1)", 1),
        new(".Where(W.P).Take(1)", 1),
        new(".Where(W.P).Take(1).Select(W.U)", 1),
        new(".Where(W.P).Take(1).Where(W.Q)", 1),
    ];

    private static readonly ArmedRow[] Empty =
    [
        new(".Skip(9)"),
        new(".Take(0)"),
        new(".Select(W.U).Skip(9)"),
        new(".Where(W.P).Take(0)"),
        new(".Where(W.P).Take(2).Skip(2)"),
        new(".Where(W.P).Take(2).Select(W.U).Skip(2)"),
    ];

    private static readonly ArmedRow[] PastTheEnd =
    [
        new(".Where(W.P).Skip(9)", 5),
        new(".Where(W.P).Skip(9).Select(W.U)", 5),
    ];

    private static readonly string[] Checked =
    [
        ".Skip(1).Take(3)",
        ".Select(W.U).Skip(1)",
        ".Skip(1).Where(W.P)",
        ".Where(W.P).Skip(1).Take(2)",
        ".Where(W.P).Skip(1).Where(W.Q).Take(2)",
        ".Where(W.P).Skip(1).Select(W.U)",
        ".Where(W.P).Select(W.U).Skip(0)",
        ".Select(W.U).Skip(-1)",
        ".Take(0)",
        ".Where(W.P).Take(0)",
        ".Where(W.P).Take(2).Skip(2)",
    ];

    [Theory]
    [InlineData(Unseeded, " = 13 ", " f3,4")]
    [InlineData(Seeded, " = 913 ", " f303,4")]
    [InlineData(Selected, " = 1913 ", " f303,4 r913")]
    public void EachDeliveredElementIsFoldedOnceAndNothingRunsAfterTheLimit(
        string terminal,
        string answer,
        string last)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(Limited, terminal));

        Assert.All(lines, line => Assert.Contains(answer, line, StringComparison.Ordinal));
        Assert.All(lines, line => Assert.EndsWith(last, line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(Unseeded, " = 1", 0)]
    [InlineData(Seeded, " = 301", 1)]
    [InlineData(Selected, " = 1301", 1)]
    public void OneElementIsTheAnswerOfTheUnseededFormWithNoCallOfTheFunction(string terminal, string answer, int calls)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(One, terminal));

        Assert.All(lines, line => Assert.Contains(answer, line, StringComparison.Ordinal));
        Assert.All(lines, line => Assert.Equal(calls, line.Split(" f").Length - 1));
    }

    [Theory]
    [InlineData(Unseeded, " ! InvalidOperationException ", "")]
    [InlineData(Seeded, " = 100", "")]
    [InlineData(Selected, " = 1100", " r100")]
    public void NoElementRaisesOrGivesTheSeedAndTheResultSelectorRunsOnce(string terminal, string answer, string result)
    {
        var none = ArmedPrograms.Lines(ArmedPrograms.Answered(Empty, terminal));
        var past = ArmedPrograms.Lines(ArmedPrograms.Answered(PastTheEnd, terminal));

        Assert.All(none, line => Assert.EndsWith(answer + result, line, StringComparison.Ordinal));
        Assert.All(past, line => Assert.EndsWith(
            answer + " p1 p2 p3 p4 p5" + result, line, StringComparison.Ordinal));
    }

    // The same call site runs with a missing delegate and then with real ones.
    [Theory]
    [InlineData("a@.Aggregate(f!)", "func")]
    [InlineData("a@.Aggregate(100, f!)", "func")]
    [InlineData("a@.Aggregate(100, f!, r!)", "func")]
    [InlineData("a@.Aggregate(100, W.F, r!)", "resultSelector")]
    public void ANullDelegateRaisesBeforeAnyCallAndTheSiteAnswersAgain(string form, string parameter)
    {
        var calls = new StringBuilder();
        var sites = new StringBuilder("\nstatic class S\n{\n");
        var links = 0;
        foreach (var (site, type, chain) in Sites())
        {
            var call = form.Replace("@", chain, StringComparison.Ordinal);
            links += Parity.Links(call);
            var name = (type == "int[]" ? "array" : "list") + chain;
            var run = "() => S.Run" + site + "(" + (type == "int[]" ? "array" : "list");
            calls.Append("T.Write(\"null " + name + "\", 1, 0, 0, " + run + ", null, null));\n")
                .Append("T.Write(\"again " + name + "\", 1, 5, 0, " + run + ", W.F, W.R));\n");
            sites.Append("    public static int Run" + site + "(" + type + " a, Func<int, int, int>? f, "
                + "Func<int, int>? r) =>\n        " + call + ";\n\n");
        }

        var result = Parity.Intercepted(ArmedPrograms.Program(calls.ToString()) + sites.Append("}\n"));

        Assert.Equal(links, Parity.InterceptorCount(result));
        var lines = ArmedPrograms.Lines(result);
        Assert.DoesNotContain(lines, line => line.Contains("NotSupportedException", StringComparison.Ordinal));
        Assert.All(
            lines.Where(line => line.StartsWith("null ", StringComparison.Ordinal)),
            line => Assert.EndsWith(" ! ArgumentNullException " + parameter, line, StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith("again ", StringComparison.Ordinal)
            && line.Contains(" f", StringComparison.Ordinal));
    }

    private static IEnumerable<(int Site, string Type, string Chain)> Sites() =>
        from type in new[] { "int[]", "List<int>" }
        from chain in Checked.Index()
        select (chain.Index + (type == "int[]" ? 0 : Checked.Length), type, chain.Item);
}
