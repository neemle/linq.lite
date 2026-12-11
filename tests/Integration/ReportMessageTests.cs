using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReportMessageTests
{
    private const string Nested = """

        class Outer<T>
        {
            public class Inner
            {
            }
        }
        """;

    private const string Generic = """

        static class G
        {
            public static int Select<T>(T[] items, Func<T, T> f) => items.Select(f).Select(f).Count();
        }
        """;

    private static readonly string[] Defensive = ["LocationNotInterceptable", "TerminalNotEmitted"];

    public static TheoryData<string, string, string> Messages => new()
    {
        { "QuerySyntax", "Console.WriteLine((from x in a where T.P(x) select T.F(x)).Count());", "Refused [QuerySyntax] query.Count" },
        { "ChainShapeNotSupported", "int[]? n = a; Console.WriteLine(n?.Where(x => T.P(x)).Count());", "Refused [ChainShapeNotSupported] Where.Count" },
        { "ChainShapeNotSupported", "Console.WriteLine(a.Where(x => T.P(x)).Count().ToString());", "Refused [ChainShapeNotSupported] Where.Count" },
        { "LinkOutsideUnitTable", "Console.WriteLine(a.Where((x, i) => T.P(x) && i >= 0).Count());", "Refused [LinkOutsideUnitTable] Where.Count at link Where" },
        { "LinkOutsideUnitTable", "var kept = a.Where(x => T.P(x)).ToArray();", "Refused [LinkOutsideUnitTable] Where.ToArray at link ToArray" },
        { "NoTerminal", "foreach (var v in a.Where(x => T.P(x)).Select(x => T.F(x))) Console.WriteLine(v);", "Refused [NoTerminal] Where.Select" },
        { "RootTypeNotSupported", "IEnumerable<int> e = a; Console.WriteLine(e.Where(x => T.P(x)).Count());", "Refused [RootTypeNotSupported] Where.Count" },
        { "RootElementNotSupported", "(int, string)[] t = { (1, \"a\") }; Console.WriteLine(t.Where(e => e.Item1 > 0).Count());", "Refused [RootElementNotSupported] Where.Count" },
        { "TypeTextNotSupported", "Console.WriteLine(a.Select(x => new Outer<int>.Inner()).Count());" + Nested, "Refused [TypeTextNotSupported] Select.Count at link Select" },
        { "TypeNotNameable", "Console.WriteLine(a.Select(x => new { V = x }).Count());", "Refused [TypeNotNameable] Select.Count" },
        { "GenericPlanNotEmitted", "Console.WriteLine(G.Select(a, x => x));" + Generic, "Refused [GenericPlanNotEmitted] Select.Select.Count at link Select" },
    };

    [Theory]
    [MemberData(nameof(Messages))]
    public void RefusedChainCarriesTheReasonAndTheExactMessage(string reason, string statement, string message)
    {
        var run = Harness.Report(ChainPrograms.Wrap(ChainPrograms.Array(3), statement));
        var refused = Assert.Single(run.Report, d => d.Id == ReportDescriptors.RefusedId);

        Assert.Equal(reason, refused.Properties[ReportDescriptors.ReasonProperty]);
        Assert.Equal(message, refused.GetMessage(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void EveryClosedReasonHasAMessageTestExceptTheDefensiveOnes()
    {
        var tested = Messages.Select(row => row.Data.Item1).Distinct();

        Assert.Equal(Enum.GetNames<RefusalReason>().Order(), tested.Concat(Defensive).Order());
    }

    [Fact]
    public void DefensiveReasonsAreDocumentedAsDefensive()
    {
        var text = File.ReadAllText(Path.Combine(RepoRoot.Find(), "docs", "interception.md"));

        foreach (var reason in Defensive)
        {
            Assert.Contains("- `" + reason + "` (defensive):", text, StringComparison.Ordinal);
        }
    }
}
