using LinqLite.Emit;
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

    public static TheoryData<string, string> Respelled => new()
    {
        { "maybe.Select(s => s ?? \"d\").Where<string?>(s => s != null).Count()", "Select.Where.Count" },
        { "maybe.Select(s => s ?? \"d\").First<string?>()", "Select.First" },
        { "maybe.Select(s => s ?? \"d\").Select<string?, int>(s => s == null ? 0 : 1).Sum()", "Select.Select.Sum" },
        { "maybe.Select(s => s ?? \"d\").Skip<string?>(1).ToList()", "Select.Skip.ToList" },
        { "maybe.Where(s => s != null).Take<string>(1).ToArray()", "Where.Take.ToArray" },
        { "maybe.Skip<string>(1).Select(s => s.Length).Sum()", "Skip.Select.Sum" },
        { "maybe.Where<string>(s => s is not null).Where<string?>(s => s != \"y\").Last<string>()",
            "Where.Where.Last" },
        { "new List<string?>(maybe).Where<string>(s => s is not null).ToArray<string?>()", "Where.ToArray" },
        { "numbers.Select(x => (a: x, b: x)).Where<(int c, int d)>(p => p.c > 0).Count()", "Select.Where.Count" },
        { "numbers.Select(x => (a: x, b: x)).Take<(int c, int d)>(1).First().c", "Select.Take.First" },
        { "numbers.Select(x => new List<(int a, int b)> { (x, x) }).Where<List<(int, int)>>(l => l.Count > 0).Count()",
            "Select.Where.Count" },
        { "maybe.Select(s => new[] { s }).Where<string[]>(r => r.Length > 0).ToList<string?[]>()",
            "Select.Where.ToList" },
        { "maybe.Select(s => s ?? \"d\").ToList<string?>().Count", "Select.ToList" },
        { "maybe.Select(s => s ?? \"d\").ToArray<string?>().Length", "Select.ToArray" },
        { "maybe.Select(s => s ?? \"d\").ToHashSet<string?>().Count", "Select.ToHashSet" },
        { "maybe.Select(s => s ?? \"d\").ToDictionary<string?, string>(s => s!).Count", "Select.ToDictionary" },
        { "maybe.Select(s => s ?? \"d\").ToDictionary<string?, string, int>(s => s!, s => s!.Length).Count",
            "Select.ToDictionary" },
        { "maybe.Select(s => s ?? \"d\").SequenceEqual<string?>(maybe)", "Select.SequenceEqual" },
        { "maybe.Select(s => s ?? \"d\").Sum<string?>(s => s!.Length)", "Select.Sum" },
        { "maybe.Select(s => s ?? \"d\").Min<string?>()", "Select.Min" },
        { "maybe.Select(s => s ?? \"d\").Max<string?>()", "Select.Max" },
        { "maybe.Where(s => s != null).Select<string?, int>(s => s!.Length).Sum()", "Where.Select.Sum" },
        { "numbers.Select(x => (a: x, b: x)).ToList<(int c, int d)>()[0].c", "Select.ToList" },
        { "numbers.Select(x => (a: x, b: x)).ToHashSet<(int c, int d)>().Count", "Select.ToHashSet" },
        { "numbers.Select(x => (a: x, b: x)).ToDictionary<(int c, int d), int>(p => p.c).Count",
            "Select.ToDictionary" },
        { "numbers.Select(x => (a: x, b: x)).SequenceEqual<(int c, int d)>(new[] { (1, 1), (2, 2) })",
            "Select.SequenceEqual" },
        { "numbers.Select(x => (a: x, b: x)).Sum<(int c, int d)>(p => p.c)", "Select.Sum" },
        { "numbers.Select(x => (a: x, b: x)).SequenceEqual(new[] { (1, 1), (2, 2) })", "Select.SequenceEqual" },
        { "maybe.Select(s => s ?? \"d\").Average<string?>(s => s!.Length)", "Select.Average" },
        { "numbers.Select(x => (a: x, b: x)).Average<(int c, int d)>(p => p.d)", "Select.Average" },
        { "numbers.Select(x => (a: x, b: x)).FirstOrDefault<(int c, int d)>((0, 0)).c", "Select.FirstOrDefault" },
        { "numbers.Select(x => (a: x, b: x)).Where(p => p.a > 9).LastOrDefault<(int c, int d)>((7, 7)).d",
            "Select.Where.LastOrDefault" },
    };

    public static TheoryData<string> Terminals =>
    [
        .. TerminalForms.Tabled.Where(kind => !TerminalForms.OverInt(kind) && !TerminalForms.Builds(kind))
            .Select(kind => kind.ToString()),
    ];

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
    [MemberData(nameof(Respelled))]
    public void ALinkOrTerminalThatReadsTheElementUnderAnotherSpellingIsIntercepted(string expression, string chain)
    {
        foreach (var context in new[] { "enable", "disable" })
        {
            var source = "#nullable " + context + "\n#pragma warning disable CS8619, CS8620\n"
                + SpellingOnlyElementPrograms.Statement("Show.Line(" + expression + ");");
            var written = context == "enable" ? source : source
                .Replace("string?", "string", StringComparison.Ordinal)
                .Replace("object?", "object", StringComparison.Ordinal);

            ContinuedTerminalRun.Intercepted(written, chain);
        }
    }

    [Theory]
    [MemberData(nameof(Terminals))]
    public void EveryTerminalThatReadsTheElementUnderAnotherSpellingIsIntercepted(string name)
    {
        var kind = Enum.Parse<TerminalKind>(name);
        var call = "." + TerminalForms.Method(kind);
        var annotated = call + "<string?" + Accumulators(kind) + ">(" + Arguments(kind, "\"x\"", "s.Length") + ")";
        var named = call + "<(int c, int d)" + Accumulators(kind) + ">(" + Arguments(kind, "(1, 1)", "s.c") + ")";
        string[] statements =
        [
            "Show.Try(() => maybe.Where(s => s != null).Select(s => s ?? \"d\")" + annotated + ");",
            "Show.Try(() => new List<string?>(maybe).Select(s => s ?? \"d\")" + annotated + ");",
            "Show.Try(() => maybe.Select(s => s ?? \"d\").Skip(1)" + annotated + ");",
            "Show.Try(() => numbers.Select(x => (a: x, b: x))" + named + ");",
        ];
        var method = TerminalForms.Method(kind);

        ContinuedTerminalRun.Intercepted(
            SpellingOnlyElementPrograms.Statement(string.Join("\n", statements)),
            "Where.Select." + method, "Select." + method, "Select.Skip." + method, "Select." + method);
    }

    private static string Accumulators(TerminalKind kind) => TerminalForms.Argument(kind) switch
    {
        TerminalArgumentForm.SeededFold => ", int",
        TerminalArgumentForm.SelectedFold => ", int, string",
        _ => string.Empty,
    };

    private static string Arguments(TerminalKind kind, string value, string read) => TerminalForms.Argument(kind) switch
    {
        TerminalArgumentForm.Predicate => "s => " + read.Replace("s.Length", "s!.Length", StringComparison.Ordinal)
            + " > 0",
        TerminalArgumentForm.Index => "1",
        TerminalArgumentForm.Value => value,
        TerminalArgumentForm.Fold => "(t, s) => s",
        TerminalArgumentForm.SeededFold => "0, (t, s) => t + 1",
        TerminalArgumentForm.SelectedFold => "0, (t, s) => t + 1, t => t + \"!\"",
        _ => string.Empty,
    };

    private static string[] Chains(string operators)
    {
        string[] terminals = ["ToList", "ToList", "Count", "First", "First"];
        return [.. terminals.Concat(terminals).Select(terminal => operators + "." + terminal)];
    }
}
