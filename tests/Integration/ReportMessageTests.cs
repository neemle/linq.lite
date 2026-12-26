using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReportMessageTests
{
    private const int OverTheLimit = ChainLimit.CallsBeforeTheLast + 1;

    private static readonly string[] ProvenByConsumerBuilds =
        ["LanguageVersionNotSupported", "LocationNotInterceptable"];

    private static readonly string[] OfAPlanBuiltByHandOnly = ["TerminalNotEmitted"];

    private static readonly string[] OfNoNameableType = ["RootElementNotSupported", "TypeTextNotSupported"];

    // No program is refused for it unless the emitter is wrong; ModelCheckTests proves the check behind it.
    private static readonly string[] OfADefectOnly = ["GeneratedCodeNotSound"];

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
        {
            "LinkOutsideUnitTable",
            "var kept = a.Where(x => T.P(x)).Cast<int>();",
            "Refused [LinkOutsideUnitTable] Where.Cast at link Cast"
        },
        { "NoTerminal", "foreach (var v in a.Where(x => T.P(x)).Select(x => T.F(x))) Console.WriteLine(v);",
            "Refused [NoTerminal] Where.Select" },
        { "RootTypeNotSupported", "IEnumerable<int> e = a; Console.WriteLine(e.Where(x => T.P(x)).Count());",
            "Refused [RootTypeNotSupported] Where.Count" },
        { "TypeNotNameable",
            "unsafe { var p = new int*[1][]; Console.WriteLine(p.Where(x => x != null).Count()); }",
            "Refused [TypeNotNameable] Where.Count" },
        { "ReservedNameTaken", "Console.WriteLine(a.Where(x => T.P(x)).Count());\nclass Neemle { }",
            "Refused [ReservedNameTaken] Where.Count" },
        {
            "ChainTooLong",
            "Run(a); static void Run<U>(U[] s) => Console.WriteLine(s"
                + string.Concat(Enumerable.Range(0, OverTheLimit).Select(link => ".Select(x => new N" + link + "())"))
                + ".Count());\n"
                + string.Concat(Enumerable.Range(0, OverTheLimit).Select(link => "sealed class N" + link + ";\n")),
            "Refused [ChainTooLong] " + string.Concat(Enumerable.Repeat("Select.", OverTheLimit)) + "Count"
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

        Assert.Equal(
            Enum.GetNames<RefusalReason>().Order(),
            tested.Concat(ProvenByConsumerBuilds).Concat(OfAPlanBuiltByHandOnly).Concat(OfNoNameableType)
                .Concat(OfADefectOnly).Order());
    }
}
