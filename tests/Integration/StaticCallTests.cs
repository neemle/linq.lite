using System.Text.RegularExpressions;
using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed partial class StaticCallTests
{
    private const string P = "x => T.P(x)";

    private const string Q = "x => T.Q(x)";

    private const string F = "x => T.F(x)";

    private const string Members = """

        static class S
        {
            public static T Say<T>(string name, T value) { Console.WriteLine(name); return value; }

            public static void Show(object? value) => Console.WriteLine(
                value is IEnumerable<int> many ? many.GetType() + ":" + string.Join(",", many) : value);

            public static void Try(Func<object?> call)
            {
                try { Show(call()); }
                catch (ArgumentException x) { Console.WriteLine(x.GetType().Name + " " + x.ParamName); }
                catch (InvalidOperationException x) { Console.WriteLine(x.GetType().Name); }
            }
        }

        static class Mine
        {
            public static int[] Where(int[] items, Func<int, bool> keep) => items;
            public static int Count(int[] items) => -1;
            public static int Sum(int[] first, int second) => first.Length + second;
        }
        """;

    public static TheoryData<string, string> Forms => new()
    {
        { "Enumerable.Count(Enumerable.Where(a, " + P + "))", "a.Where(" + P + ").Count()" },
        { "Enumerable.Where(a, " + P + ").Count()", "a.Where(" + P + ").Count()" },
        { "Enumerable.Count(a.Where(" + P + "))", "a.Where(" + P + ").Count()" },
        { "Enumerable.Select(a.Where(" + P + "), " + F + ").Sum()", "a.Where(" + P + ").Select(" + F + ").Sum()" },
        { "Enumerable.Count(predicate: " + Q + ", source: Enumerable.Select(selector: " + F + ", source: a))",
            "a.Select(" + F + ").Count(" + Q + ")" },
        { "Enumerable.Count(source: Enumerable.Select(source: a, " + F + "), " + Q + ")",
            "a.Select(" + F + ").Count(" + Q + ")" },
        { "global::System.Linq.Enumerable.Sum(System.Linq.Enumerable.Select(a, " + F + "))",
            "a.Select(" + F + ").Sum()" },
        { "E.First(E.Where(a, " + P + "))", "a.Where(" + P + ").First()" },
        { "Count(Where(a, " + P + "))", "a.Where(" + P + ").Count()" },
        { "Sum(Skip(Select(a, " + F + "), 1))", "a.Select(" + F + ").Skip(1).Sum()" },
        { "Where(a, " + P + ").Count()", "a.Where(" + P + ").Count()" },
        { "Enumerable.Count<int>(Enumerable.Where<int>(a, " + P + "))", "a.Where(" + P + ").Count()" },
        { "Count<int>(Select<int, int>(a, " + F + "))", "a.Select(" + F + ").Count()" },
        { "Enumerable.Count(Enumerable.Where(a, (x, i) => T.P(x) && i > 0))",
            "a.Where((x, i) => T.P(x) && i > 0).Count()" },
        { "Enumerable.Sum(Enumerable.Select(a, (x, i) => T.F(x) + i))", "a.Select((x, i) => T.F(x) + i).Sum()" },
        { "Enumerable.First(Enumerable.Take(count: 2, source: Enumerable.Skip(a, 1)))", "a.Skip(1).Take(2).First()" },
        { "Enumerable.Sum(Enumerable.Append(a, 4))", "a.Append(4).Sum()" },
        { "Enumerable.Sum(Enumerable.Prepend(element: 4, source: a))", "a.Prepend(4).Sum()" },
        { "Enumerable.Count(Enumerable.Concat(a, b))", "a.Concat(b).Count()" },
        { "Enumerable.Count(Enumerable.Concat(second: b, first: a))", "a.Concat(b).Count()" },
        { "Enumerable.Count(Enumerable.Where(new List<int>(a), " + P + "))",
            "new List<int>(a).Where(" + P + ").Count()" },
    };

    public static TheoryData<string> Terminals =>
        [.. Enum.GetValues<TerminalKind>().Select(kind => kind.ToString())];

    public static TheoryData<string> Raising => new(
    [
        "Enumerable.Count(Enumerable.Where((int[])null!, " + P + "))",
        "Enumerable.Count(Enumerable.Where(a, (Func<int, bool>)null!))",
        "Enumerable.Count(Enumerable.Select(selector: (Func<int, int>)null!, source: a))",
        "Enumerable.Count(predicate: null!, source: a.Where(" + P + "))",
        "Enumerable.Count(Enumerable.Concat((int[])null!, b))",
        "Enumerable.Count(Enumerable.Concat(second: (int[])null!, first: a))",
        "Enumerable.First(Enumerable.Where(a, x => x > 9))",
        "Enumerable.Single(Enumerable.Where(a, " + P + "))",
        "Enumerable.ElementAt(Enumerable.Where(a, " + P + "), 7)",
        "Enumerable.Aggregate(func: null!, source: a.Where(" + P + "))",
    ]);

    [Theory]
    [MemberData(nameof(Forms))]
    public void AStaticCallIsInterceptedWithTheTextOfTheExtensionForm(string call, string extension)
    {
        var result = Parity.Intercepted(Program("S.Show(" + call + ");"));
        var expected = Harness.Run(Program("S.Show(" + extension + ");"));

        Assert.Equal(Parity.InterceptorCount(expected), Parity.InterceptorCount(result));
        Assert.Equal(expected.GeneratedSources.Select(Unplaced), result.GeneratedSources.Select(Unplaced));
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void TheReportNamesTheStaticCallAsItNamesTheExtensionForm(string call, string extension)
    {
        var source = Program("S.Show(" + call + ");");
        var run = Harness.Report(source);

        var chain = Assert.Single(ReportReader.Chains(run.Report));
        var expected = Assert.Single(ReportReader.Chains(Harness.Report(Program("S.Show(" + extension + ");")).Report));
        Assert.Equal((expected.Outcome, expected.Chain), (chain.Outcome, chain.Chain));
        ReportAgreementTests.AssertAgreement(source, run);
    }

    [Theory]
    [MemberData(nameof(Terminals))]
    public void EveryTerminalWrittenAsAStaticCallIsIntercepted(string name)
    {
        var kind = Enum.Parse<TerminalKind>(name);
        var (first, second) = Arguments(kind);
        var method = "Enumerable." + TerminalForms.Method(kind);

        var positional = method + "(Enumerable.Where(a, " + P + ")" + first + ")";
        var named = method + "(" + second + "source: a.Where(" + P + "))";
        var result = Parity.Intercepted(Program("S.Try(() => " + positional + ");\nS.Try(() => " + named + ");"));

        Assert.Equal(4, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ArgumentsAreEvaluatedInTheWrittenOrder()
    {
        const string statement = """
            S.Show(Enumerable.Count(
                predicate: S.Say("last", (Func<int, bool>)(x => T.Q(x))),
                source: Enumerable.Select(
                    selector: S.Say("selector", (Func<int, int>)(x => T.F(x))),
                    source: Enumerable.Where(predicate: S.Say("where", (Func<int, bool>)(x => T.P(x))),
                        source: S.Say("root", a)))));
            """;

        var result = Parity.Intercepted(Program(statement));

        Assert.Equal(3, Parity.InterceptorCount(result));
        Assert.StartsWith(
            string.Join(Environment.NewLine, "last", "selector", "where", "root", "p1"),
            result.Output,
            StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Raising))]
    public void AStaticCallRaisesWhatSystemLinqRaises(string call) =>
        Parity.Intercepted(Program("S.Try(() => " + call + ");"));

    [Fact]
    public void AStaticCallOfAGenericMethodIsIntercepted()
    {
        const string generic = """

            static class G
            {
                public static int Kept<T>(T[] items, Func<T, bool> keep) =>
                    Enumerable.Count(Enumerable.Where(items, keep));

                public static List<T> Mapped<T>(List<T> items, Func<T, T> map) =>
                    Enumerable.ToList(Enumerable.Select(selector: map, source: items));
            }
            """;

        var result = Parity.Intercepted(Program(
            "S.Show(G.Kept(a, " + P + "));\nS.Show(G.Mapped(new List<int>(a), " + F + "));" + generic));

        Assert.Equal(4, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("Mine.Count(Mine.Where(a, " + P + "))")]
    [InlineData("Mine.Sum(a, 2)")]
    [InlineData("Mine.Sum(first: a, second: 2)")]
    public void AUserMethodWithALinqNameIsLeftAlone(string call)
    {
        var source = Program("S.Show(" + call + ");");

        Parity.Untouched(source);
        Assert.Empty(Harness.Report(source).Report);
    }

    [Fact]
    public void AUserMethodImportedByUsingStaticIsLeftAlone()
    {
        var source = Program("S.Show(Count(Where(a, " + P + ")));")
            .Replace("using static System.Linq.Enumerable;", "using static Mine;", StringComparison.Ordinal);

        Parity.Untouched(source);
        Assert.Empty(Harness.Report(source).Report);
    }

    [Theory]
    [InlineData("Enumerable.Count((IEnumerable<int>)a.Where(" + P + "))", "RootTypeNotSupported", "")]
    [InlineData("Enumerable.Range(0, 3)", "RootTypeNotSupported", "")]
    [InlineData("Range(0, 3)", "RootTypeNotSupported", "")]
    [InlineData("Empty<int>()", "RootTypeNotSupported", "")]
    [InlineData("Enumerable.Repeat(a, 2)", "RootTypeNotSupported", "")]
    [InlineData("Enumerable.Count(from x in a select T.F(x))", "QuerySyntax", "")]
    [InlineData("Enumerable.Count(a)", "LinkOutsideUnitTable", "Count")]
    [InlineData("Enumerable.Distinct(a.Where(" + P + "))", "LinkOutsideUnitTable", "Distinct")]
    public void AStaticCallThatStaysOnSystemLinqKeepsItsReason(string call, string reason, string link)
    {
        var source = Program("S.Show(" + call + ");");

        Parity.Untouched(source);
        var chain = ReportReader.Chains(Harness.Report(source).Report).OrderBy(entry => entry.Start).First();
        Assert.Equal((reason, link), (chain.Reason, chain.Link));
    }

    [Theory]
    [InlineData("Enumerable.Count(Enumerable.Where(v, x => x > 1))")]
    [InlineData("Enumerable.Where(v, x => x > 1).Count()")]
    [InlineData("Enumerable.Count(v.Where(x => x > 1))")]
    public void AStaticCallInsideAnExpressionTreeStaysOnSystemLinq(string body) =>
        ExpressionTreePrograms.StaysOnSystemLinq(
            ExpressionTreePrograms.Source(
                "Expression<Func<int[], int>> e = v => " + body + ";\nDump.Tree(e);\n"
                + "Console.WriteLine(e.Compile()(new[] { 1, 2, 3 }));"),
            "Where.Count");

    private static (string After, string Before) Arguments(TerminalKind kind) => TerminalForms.Argument(kind) switch
    {
        TerminalArgumentForm.Predicate => (", " + Q, "predicate: " + Q + ", "),
        TerminalArgumentForm.Index => (", 1", "index: 1, "),
        TerminalArgumentForm.Value => (", 3", "value: 3, "),
        TerminalArgumentForm.Fold => (", (t, x) => t + x", "func: (t, x) => t + x, "),
        TerminalArgumentForm.SeededFold => (", 7, (t, x) => t + x", "func: (t, x) => t + x, seed: 7, "),
        TerminalArgumentForm.SelectedFold => (
            ", 7, (t, x) => t + x, t => t + 1", "resultSelector: t => t + 1, func: (t, x) => t + x, seed: 7, "),
        _ => (string.Empty, string.Empty),
    };

    private static string Program(string statement) => ChainPrograms.Wrap(
            ChainPrograms.Array(3), "int[] b = { 6, 7 };\n" + statement + "\n_ = b.Length;" + Members)
        .Replace(
            "using System.Linq;",
            "using System.Linq;\nusing static System.Linq.Enumerable;\nusing E = System.Linq.Enumerable;",
            StringComparison.Ordinal);

    private static string Unplaced(string text) => Placement().Replace(text, "[InterceptsLocation]");

    [GeneratedRegex(@"\[InterceptsLocation\(\d+, ""[^""]+""\)\]")]
    private static partial Regex Placement();
}
