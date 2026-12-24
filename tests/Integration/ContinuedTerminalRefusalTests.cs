using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ContinuedTerminalRefusalTests
{
    private const string Holder = """

        class Holder
        {
            public int[] Items;
        }
        """;

    private const string Shape = "ChainShapeNotSupported";

    private const string Outside = "LinkOutsideUnitTable";

    public static TheoryData<string, string> ConditionallyAccessed => new()
    {
        { "h?.Items.Where(x => T.P(x)).Count().ToString()", "Where.Count" },
        { "h?.Items.Where(x => T.P(x)).ToList().Count", "Where.ToList" },
        { "h?.Items.Where(x => T.P(x)).First().ToString()", "Where.First" },
        { "h?.Items.Select(x => T.F(x)).Sum().CompareTo(T.F(1))", "Select.Sum" },
        { "h?.Items.Where(x => T.P(x)).ToList().Where(x => T.Q(x)).Count()", "Where.ToList Where.Count" },
        { "n?.Where(x => T.P(x)).Count().ToString()", "Where.Count" },
    };

    public static TheoryData<string, string, string, string> OtherCauses => new()
    {
        { "IEnumerable<int> e = a; Console.WriteLine(e.Where(x => T.P(x)).Count().ToString());",
            "RootTypeNotSupported", "", "Where.Count" },
        { "Console.WriteLine(a.Select(x => new { V = x }).Select(y => y.V).First());", "TypeNotNameable", "",
            "Select.Select.First" },
        { "(int, string)[] t = { (1, \"a\") }; Console.WriteLine(t.Where(e => e.Item1 > 0).Count().ToString());",
            "RootElementNotSupported", "", "Where.Count" },
        { "Console.WriteLine(a.Where(x => T.P(x)).FirstOrDefault(-1).ToString());",
            Outside, "FirstOrDefault", "Where.FirstOrDefault" },
        { "Console.WriteLine(a.First().ToString());", Outside, "First", "First" },
        { "Console.WriteLine(a.ToList().Count);", Outside, "ToList", "ToList" },
        { "Console.WriteLine(a.Where(x => T.P(x)).GetEnumerator().MoveNext());", "NoTerminal", "", "Where" },
        { "Console.WriteLine((from x in a select x).Where(x => T.P(x)).Count().ToString());",
            "QuerySyntax", "", "query.Where.Count" },
    };

    [Theory]
    [MemberData(nameof(ConditionallyAccessed))]
    public void ContinuedChainHungOffAConditionalAccessStaysOnSystemLinq(string expression, string chains)
    {
        var source = ChainPrograms.Wrap(
            ChainPrograms.Array(3),
            "foreach (var h in new[] { new Holder { Items = a }, null })\n{\n"
            + "    var n = h?.Items;\n    Console.WriteLine(" + expression + ");\n}" + Holder).Replace(
            "using System;", "#nullable disable\nusing System;", StringComparison.Ordinal);

        Parity.Untouched(source);
        var entries = ReportReader.Chains(Harness.Report(source).Report);

        Assert.Equal(
            chains.Split(' ').Select(chain => ("Refused", Shape, chain)),
            entries.Select(entry => (entry.Outcome, entry.Reason, entry.Chain)));
    }

    [Theory]
    [MemberData(nameof(OtherCauses))]
    public void ContinuedChainThatIsRefusedForAnotherCauseReportsThatCause(
        string statement,
        string reason,
        string link,
        string chain)
    {
        var source = ChainPrograms.Wrap(ChainPrograms.Array(3), statement);

        Parity.Untouched(source);
        var entry = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(("Refused", reason, link, chain), (entry.Outcome, entry.Reason, entry.Link, entry.Chain));
    }

    [Fact]
    public void CallOnAContinuedToListIsItsOwnChainWithItsOwnOutcome()
    {
        var source = ChainPrograms.Wrap(
            ChainPrograms.Array(3), "Console.WriteLine(a.Where(x => T.P(x)).ToList().Count());");

        var result = Parity.Intercepted(source);

        Assert.Equal(2, Parity.InterceptorCount(result));
        Assert.Equal(
            [("Intercepted", string.Empty, "Where.ToList"), ("Refused", Outside, "Count")],
            ReportReader.Chains(Harness.Report(source).Report)
                .OrderBy(entry => entry.Chain == "Count")
                .Select(entry => (entry.Outcome, entry.Reason, entry.Chain)));
    }

    [Fact]
    public void ContinuedChainInsideAnExpressionTreeStaysOnSystemLinq() =>
        ExpressionTreePrograms.StaysOnSystemLinq(
            ExpressionTreePrograms.Source(
                """
                Expression<Func<int[], string>> e = v => v.Where(x => x > 1).Count().ToString();
                Dump.Tree(e);
                Console.WriteLine(e.Compile()(new[] { 1, 2, 3 }));
                """),
            "Where.Count");
}
