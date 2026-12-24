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

    private const string Open = """

        static class Folds
        {
            public static T Last<T>(T[] a, T seed) => a.Skip(1).Select(x => x).Aggregate(seed, (t, x) => x);
        }
        """;

    private const int OverTheLimit = ChainLimit.CallsBeforeTheLast + 1;

    private static readonly string[] ProvenByConsumerBuilds =
        ["LanguageVersionNotSupported", "LocationNotInterceptable"];

    public static TheoryData<string, string, string> Messages => new()
    {
        { "QuerySyntax", "Console.WriteLine((from x in a where T.P(x) select T.F(x)).Count());",
            "Refused [QuerySyntax] query.Count" },
        {
            "ChainShapeNotSupported",
            "System.Linq.Expressions.Expression<Func<int[], int>> e = v => v.Where(x => x > 1).Count();\n"
                + "Console.WriteLine(e);",
            "Refused [ChainShapeNotSupported] Where.Count"
        },
        { "LinkOutsideUnitTable", "Console.WriteLine(a.Skip(1).Where((x, i) => T.P(x) && i >= 0).Count());",
            "Refused [LinkOutsideUnitTable] Skip.Where.Count at link Where" },
        {
            "LinkOutsideUnitTable",
            "var kept = a.Where(x => T.P(x)).Distinct();",
            "Refused [LinkOutsideUnitTable] Where.Distinct at link Distinct"
        },
        { "NoTerminal", "foreach (var v in a.Where(x => T.P(x)).Select(x => T.F(x))) Console.WriteLine(v);",
            "Refused [NoTerminal] Where.Select" },
        { "RootTypeNotSupported", "IEnumerable<int> e = a; Console.WriteLine(e.Where(x => T.P(x)).Count());",
            "Refused [RootTypeNotSupported] Where.Count" },
        { "RootElementNotSupported",
            "Outer<int>.Inner[] t = { new() }; Console.WriteLine(t.Where(e => e != null).Count());" + Nested,
            "Refused [RootElementNotSupported] Where.Count" },
        { "TypeTextNotSupported", "Console.WriteLine(a.Select(x => new Outer<int>.Inner()).Count());" + Nested,
            "Refused [TypeTextNotSupported] Select.Count at link Select" },
        { "TypeNotNameable", "Console.WriteLine(a.Select(x => new { V = x }).Count());",
            "Refused [TypeNotNameable] Select.Count" },
        { "ReservedNameTaken", "Console.WriteLine(a.Where(x => T.P(x)).Count());\nclass Neemle { }",
            "Refused [ReservedNameTaken] Where.Count" },
        {
            "TerminalNotEmitted",
            "Console.WriteLine(Folds.Last(a, 0));" + Open,
            "Refused [TerminalNotEmitted] Skip.Select.Aggregate at link Aggregate"
        },
        {
            "CodeSize",
            "Console.WriteLine(a" + string.Concat(Enumerable.Repeat(".Where(x => T.P(x)).Skip(1)", 3)) + ".Count());",
            "Refused [CodeSize] Where.Skip.Where.Skip.Where.Skip.Count at link Skip"
        },
        {
            "ChainTooLong",
            "Console.WriteLine(a" + string.Concat(Enumerable.Repeat(".Where(x => T.P(x))", OverTheLimit))
                + ".Count());",
            "Refused [ChainTooLong] " + string.Concat(Enumerable.Repeat("Where.", OverTheLimit)) + "Count"
        },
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
    public void EveryClosedReasonHasAMessageTestOrAConsumerBuild()
    {
        var tested = Messages.Select(row => row.Data.Item1).Distinct();

        Assert.Equal(Enum.GetNames<RefusalReason>().Order(), tested.Concat(ProvenByConsumerBuilds).Order());
    }
}
