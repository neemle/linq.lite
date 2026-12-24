using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SpellingOnlyElementTests
{
    private const string Texts = "null, \"x\"";

    private const string Class = "\"d\"|<T>(T?[] a, List<T?> b, T d) where T : class";

    public static TheoryData<string, string, string, string, string> Closed => new()
    {
        { "string?", Texts, "Select(s => s ?? \"d\")", "Select", ".Length" },
        { "string?", Texts, "Where(s => s != null).Select(s => s!)", "Where.Select", ".Length" },
        { "string", "\"x\", \"yy\"", "Select(s => (string?)s)", "Select", "?.ToString()" },
        { "string?", Texts, "Select(s => s ?? \"d\").Select(s => (string?)s).Select(s => s ?? \"e\")",
            "Select.Select.Select", ".Length" },
        { "string?", Texts, "Select(s => s ?? \"d\").Where(s => s.Length > 0)", "Select.Where", ".Length" },
        { "List<string?>", "new() { null, \"x\" }", "Select(r => r.ConvertAll(s => s ?? \"d\"))",
            "Select", ".Count" },
        { "List<string>", "new() { \"x\" }", "Select(r => r.ConvertAll(s => (string?)s))",
            "Select", ".Count" },
        { "string?[]", "new string?[] { null, \"x\" }", "Select(r => Array.ConvertAll(r, s => s ?? \"d\"))",
            "Select", ".Length" },
        { "string[]", "new[] { \"x\" }", "Select(r => Array.ConvertAll(r, s => (string?)s))",
            "Select", ".Length" },
        { "int", "1, 2", "Select(x => (a: x, b: x + 1)).Select(p => (c: p.a, d: p.b))", "Select.Select", ".d" },
        { "int", "1, 2", "Select(x => (x, x + 1)).Select(p => (c: p.Item1, d: p.Item2))", "Select.Select", ".d" },
        { "int", "1, 2",
            "Select(x => new List<(int a, int b)> { (x, x) }).Select(l => l.ConvertAll(p => (c: p.a, d: p.b)))",
            "Select.Select", ".Count" },
        { "int", "1, 2", "Select(x => (s: (string?)\"s\", n: x)).Select(p => (t: p.s!, m: p.n))",
            "Select.Select", ".t.Length" },
        { "int", "1, 2", "Select(x => ((int a, int b)?)(x, x + 1)).Select(p => p!.Value)", "Select.Select", ".b" },
        { "int?", "1, null", "Select(x => x ?? 0)", "Select", ".CompareTo(1)" },
        { "int", "1, 2", "Select(x => (int?)x)", "Select", ".HasValue" },
        { "List<int?>", "new() { 1, null }", "Select(r => r.ConvertAll(x => x ?? 0))", "Select", ".Count" },
        { "int?", "1, null",
            "Select(x => x?.ToString()).Select(s => s ?? \"d\").Select(s => (int?)s.Length).Select(x => x ?? 0)",
            "Select.Select.Select.Select", ".CompareTo(1)" },
    };

    public static TheoryData<string, string, string, string, string, string> Generic => new()
    {
        { "string?", Texts, Class, "Select(x => x ?? d)", "Select", ".ToString()" },
        { "string?", Texts, Class, "Where(x => x != null).Select(x => x!).Where(x => x != d)",
            "Where.Select.Where", ".ToString()" },
        { "int?", "null, 2", "7|<T>(T?[] a, List<T?> b, T d) where T : struct", "Select(x => x ?? d)",
            "Select", ".ToString()" },
        { "int", "1, 2", "3|<T>(T[] a, List<T> b, T d)", "Select(x => (a: x, b: d)).Select(p => (c: p.a, d: p.b))",
            "Select.Select", ".ToString()" },
    };

    [Theory]
    [MemberData(nameof(Closed))]
    public void ElementsOfOneRunTimeTypeAreInterceptedWhetherContinuedOrNot(
        string element,
        string values,
        string stages,
        string operators,
        string member)
    {
        var source = SpellingOnlyElementPrograms.Closed(element, values, stages, member);

        ContinuedTerminalRun.Intercepted(source, Chains(operators));
    }

    [Theory]
    [MemberData(nameof(Generic))]
    public void GenericSitesWithElementsSpelledInTwoWaysAreIntercepted(
        string element,
        string values,
        string method,
        string stages,
        string operators,
        string member)
    {
        var source = SpellingOnlyElementPrograms.Generic(element, values, method, stages, member);

        ContinuedTerminalRun.Intercepted(source, Chains(operators));
    }

    [Fact]
    public void SitesThatDifferOnlyInAnnotationsOrTupleNamesCompileInOneProgram()
    {
        var source = SpellingOnlyElementPrograms.SitesThatDifferOnlyInSpelling;

        ContinuedTerminalRun.Intercepted(
            source,
            "Where.Count", "Where.Count", "Select.ToList", "Select.ToList", "Select.ToList", "Select.ToList",
            "Select.First", "Select.First", "Select.First");
    }

    [Theory]
    [InlineData("maybe.Select(s => s ?? \"d\").Where<string?>(s => s != null).Count()",
        "Where", "Select.Where.Count")]
    [InlineData("maybe.Select(s => s ?? \"d\").First<string?>()", "First", "Select.First")]
    [InlineData("maybe.Select(s => s ?? \"d\").FirstOrDefault<string?>()", "FirstOrDefault", "Select.FirstOrDefault")]
    [InlineData("numbers.Select(x => (a: x, b: x)).Where<(int c, int d)>(p => p.c > 0).Count()",
        "Where", "Select.Where.Count")]
    public void LinkWithAnExplicitTypeArgumentSpelledDifferentlyStaysRefused(
        string expression,
        string link,
        string chain)
    {
        var source = SpellingOnlyElementPrograms.Statement("Show.Line(" + expression + ");");

        Parity.Untouched(source);
        var entry = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(("Refused", "LinkOutsideUnitTable", link, chain),
            (entry.Outcome, entry.Reason, entry.Link, entry.Chain));
    }

    private static string[] Chains(string operators)
    {
        string[] terminals = ["ToList", "ToList", "Count", "First", "First"];
        return [.. terminals.Concat(terminals).Select(terminal => operators + "." + terminal)];
    }
}
