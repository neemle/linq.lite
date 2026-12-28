using System.Globalization;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ExpressionTreeChainTests
{
    private const string Chain = "v => v.Where(x => x > 1).Count()";

    private const string Typed = "(int[] v) => v.Where(x => x > 1).Count()";

    private const string Tree = "Expression<Func<int[], int>>";

    private const string Data = "int[] data = { 1, 2, 3 };\n";

    private const string Wrapped = """
        sealed class Wrapped : Expression
        {
            private Wrapped(Expression tree) => Tree = tree;

            public Expression Tree { get; }

            public static implicit operator Wrapped(Func<int[], int> run) =>
                new Wrapped(Constant(run(new[] { 1, 2, 3 })));
        }
        """;

    private const string Runners = """
        static class H
        {
            public static void Tree<TSource, TResult>(Expression<Func<TSource, TResult>> tree, TSource data)
            {
                Dump.Tree(tree);
                Console.WriteLine(Dump.Value(tree.Compile()(data)!));
            }

            public static void Call<TSource, TResult>(Func<TSource, TResult> run, TSource data) =>
                Console.WriteLine(Dump.Value(run(data)!));
        }
        """;

    private static readonly (string Chain, string Call)[] Terminals =
    [
        ("Where.Count", "Count()"),
        ("Where.Select.Sum", "Select(x => x.ToString()!.Length).Sum()"),
        ("Where.ToList", "ToList()"),
        ("Where.Count", "Count(x => x.ToString() != \"2\")"),
        ("Where.Any", "Any(x => x.ToString() != \"2\")"),
        ("Where.All", "All(x => x.ToString() != \"2\")"),
        ("Where.Any", "Any()"),
        ("Where.First", "First()"),
        ("Where.FirstOrDefault", "FirstOrDefault()"),
        ("Where.Last", "Last()"),
        ("Where.LastOrDefault", "LastOrDefault()"),
    ];

    public static TheoryData<bool, bool> Sites => new()
    {
        { false, false },
        { false, true },
        { true, false },
        { true, true },
    };

    public static TheoryData<string, string, string> DeclaredTargets => new()
    {
        { "local", Tree + " e = " + Chain + ";\n" + Show("e"), "" },
        { "field", Show("Trees.Field"), "static class Trees { public static " + Tree + " Field = " + Chain + "; }" },
        { "property", Show("Trees.Make"), "static class Trees { public static " + Tree + " Make => " + Chain + "; }" },
        { "return", Show("Trees.Make()"),
            "static class Trees { public static " + Tree + " Make() { return " + Chain + "; } }" },
        { "LambdaExpression", "LambdaExpression e = " + Typed + ";\nDump.Tree(e);", "" },
        { "Expression", "Expression e = " + Typed + ";\nDump.Tree(e);", "" },
        { "cast", "var e = (" + Tree + ")(" + Chain + ");\n" + Show("e"), "" },
        { "collection expression", Tree + "[] all = [" + Chain + "];\n" + Show("all[0]"), "" },
        { "collection initializer", "var all = new List<LambdaExpression> { " + Typed + " };\nDump.Tree(all[0]);", "" },
        { "conditional", Tree + " e = data.Length > 0 ? " + Chain + " : v => 0;\n" + Show("e"), "" },
        { "switch", Tree + " e = data.Length switch { 3 => " + Chain + ", _ => v => 0 };\n" + Show("e"), "" },
        { "tuple", "(" + Tree + " Kept, int Other) pair = (" + Chain + ", 1);\n" + Show("pair.Kept"), "" },
        { "anonymous object", "var o = new { Kept = (" + Tree + ")(" + Chain + ") };\n" + Show("o.Kept"), "" },
    };

    public static TheoryData<string, string, string> ArgumentTargets => new()
    {
        { "argument", "H.Take(" + Chain + ");",
            "static class H { public static void Take(" + Tree + " e) => Dump.Tree(e); }" },
        { "natural type argument", "Dump.Tree(" + Typed + ");", "" },
        { "generic argument", "H.Take(" + Chain + ");",
            "static class H { public static void Take<T>(Expression<Func<int[], T>> e) => Dump.Tree(e); }" },
        { "params", "H.Take(" + Chain + ", v => 0);",
            "static class H { public static void Take(params " + Tree + "[] all) "
            + "{ foreach (var e in all) Dump.Tree(e); } }" },
        { "constructor base argument", Show("new Derived().Kept"),
            "class Base(" + Tree + " tree) { public " + Tree + " Kept => tree; }\n"
            + "class Derived() : Base(" + Chain + ");" },
    };

    public static TheoryData<string, string, string, int> Depths => new()
    {
        { "captured root", "Expression<Func<int>> e = () => data.Where(x => x > 1).Count();\n"
            + "Dump.Tree(e);\nConsole.WriteLine(e.Compile()());", "", 1 },
        { "delegate lambda in the tree", Tree + " e = v => H.Apply(() => v.Where(x => x > 1).Count());\n" + Show("e"),
            "static class H { public static int Apply(Func<int> run) => run(); }", 1 },
        { "chain in a chain", Tree + " e = v => v.Where(x => v.Where(y => y > x).Count() > 0).Count();\n" + Show("e"),
            "", 2 },
        { "tree in a delegate", "Func<" + Tree + "> make = () => " + Chain + ";\n" + Show("make()"), "", 1 },
        { "tree in a tree", "Expression<Func<" + Tree + ">> outer = () => " + Chain + ";\n"
            + "Dump.Tree(outer);\nConsole.WriteLine(outer.Compile()().Compile()(data));", "", 1 },
        { "user conversion in a tree", "Expression<Func<Wrapped>> e = () => (Func<int[], int>)(" + Chain + ");\n"
            + "Dump.Tree(e);\nDump.Tree(e.Compile()().Tree);", Wrapped, 1 },
        { "list root", "Expression<Func<List<int>, int>> e = " + Chain + ";\n"
            + "Dump.Tree(e);\nConsole.WriteLine(e.Compile()(new List<int> { 1, 2, 3 }));", "", 1 },
        { "generic site", Show("Trees.Make<int>()"),
            "static class Trees { public static Expression<Func<T[], int>> Make<T>() where T : notnull =>\n"
            + "    v => v.Where(x => x.ToString() != \"1\").Count(); }", 1 },
    };

    public static TheoryData<string, string, string> OutsideTrees => new()
    {
        { "delegate lambda", "Func<int[], int> f = " + Chain + ";\nConsole.WriteLine(f(data));", "" },
        { "new delegate", "var f = new Func<int[], int>(" + Chain + ");\nConsole.WriteLine(f(data));", "" },
        { "local function", "int Run(int[] v) => v.Where(x => x > 1).Count();\nConsole.WriteLine(Run(data));", "" },
        { "lambda held as object", "object o = " + Typed + ";\nConsole.WriteLine(((Func<int[], int>)o)(data));", "" },
        { "lambda held as Delegate", "Delegate d = " + Typed + ";\nConsole.WriteLine(d.DynamicInvoke(data));", "" },
        { "lambda that creates a tree", "Console.WriteLine(data.Where(x => H.Holds(y => y > 1, x)).Count());",
            "static class H { public static bool Holds(Expression<Func<int, bool>> e, int x) => e.Compile()(x); }" },
        { "delegate converted by a user operator",
            "Wrapped held = (Func<int[], int>)(" + Chain + ");\nDump.Tree(held.Tree);", Wrapped },
        { "natural type converted by a user operator",
            "var held = (Wrapped)(" + Typed + ");\nDump.Tree(held.Tree);", Wrapped },
    };

    public static TheoryData<string, string, string, string> QueriesOverMemory => new()
    {
        { "where and select", "from r in rows where r.Where(x => x > 1).Count() > 0 "
            + "select r.Where(x => x > 2).Count()", "Where.Count", "Where.Count" },
        { "let and orderby", "from r in rows let n = r.Where(x => x > 1).Count() "
            + "orderby r.Where(x => x > 2).Count() select n", "Where.Count", "Where.Count" },
        { "second from", "from r in rows from x in r.Where(x => x > 1).ToList() "
            + "where r.Where(x => x > 2).Count() > 0 select x", "Where.ToList", "Where.Count" },
        { "group and into", "from r in rows group r.Where(x => x > 1).ToList() by r.Where(x => x > 2).Count() "
            + "into g select g.Key", "Where.ToList", "Where.Count" },
        { "join keys", "from a in rows join b in rows on a.Where(x => x > 1).Count() "
            + "equals b.Where(x => x > 2).Count() select a.Length + b.Length", "Where.Count", "Where.Count" },
        { "select of a second from", "from r in rows from x in r.Where(x => x > 1).ToList() "
            + "select x + r.Where(x => x > 2).Count()", "Where.ToList", "Where.Count" },
        { "select of a join", "from a in rows join b in rows on a.Length equals b.Length "
            + "select a.Where(x => x > 1).Count() + b.Where(x => x > 2).Count()", "Where.Count", "Where.Count" },
    };

    public static TheoryData<string, string> EagerBesideAQuery => new()
    {
        { "join inner sequence", "from r in new[] { 2, 3 }.AsQueryable() "
            + "join s in data.Where(x => x > 1).ToList() on r equals s select r" },
        { "source of the first from", "from r in (data.Where(x => x > 1).ToList()).AsQueryable() "
            + "where r > 0 select r" },
    };

    public static TheoryData<string, string, string, string> OtherReasons => new()
    {
        { "v.Count()", "LinkOutsideUnitTable", "Count", "Count" },
        { "v.Append(1).Distinct().Sum()", "LinkOutsideUnitTable", "Distinct", "Append.Distinct.Sum" },
        { "v.Select(x => (long)x).ToLookup(x => x)", "LinkOutsideUnitTable", "ToLookup", "Select.ToLookup" },
        { "((IList<int>)v).Where(x => x > 1).Count()", "RootTypeNotSupported", "", "Where.Count" },
        { "v.Where(x => x > 1)", "NoTerminal", "", "Where" },
        { "(from x in v select x).Where(x => x > 1).Count()", "QuerySyntax", "", "query.Where.Count" },
    };

    [Theory]
    [MemberData(nameof(Sites))]
    public void ChainInATreeStaysOnSystemLinqForEveryTerminal(bool overList, bool generic) =>
        ExpressionTreePrograms.StaysOnSystemLinq(Matrix(overList, generic, "Tree"), Names());

    [Theory]
    [MemberData(nameof(Sites))]
    public void SameChainInADelegateIsInterceptedForEveryTerminal(bool overList, bool generic) =>
        ExpressionTreePrograms.IsIntercepted(Matrix(overList, generic, "Call"), Names());

    [Theory]
    [MemberData(nameof(DeclaredTargets))]
    [MemberData(nameof(ArgumentTargets))]
    public void ChainInATreeStaysOnSystemLinqForEveryTargetForm(string name, string statements, string declarations)
    {
        Assert.NotEmpty(name);

        ExpressionTreePrograms.StaysOnSystemLinq(
            ExpressionTreePrograms.Source(Data + statements, declarations), "Where.Count");
    }

    [Theory]
    [MemberData(nameof(Depths))]
    public void ChainInATreeStaysOnSystemLinqAtEveryDepth(
        string name,
        string statements,
        string declarations,
        int chains)
    {
        Assert.NotEmpty(name);

        ExpressionTreePrograms.StaysOnSystemLinq(
            ExpressionTreePrograms.Source(Data + statements, declarations),
            [.. Enumerable.Repeat("Where.Count", chains)]);
    }

    [Theory]
    [MemberData(nameof(OutsideTrees))]
    public void ChainThatIsNotTurnedIntoATreeIsIntercepted(string name, string statements, string declarations)
    {
        Assert.NotEmpty(name);

        ExpressionTreePrograms.IsIntercepted(
            ExpressionTreePrograms.Source(Data + statements, declarations), "Where.Count");
    }

    [Fact]
    public void DelegateNamedExpressionIsStillIntercepted() =>
        ExpressionTreePrograms.IsIntercepted(
            ExpressionTreePrograms.Source(
                """
                System.Linq.Expressions.Consumer.Expression run =
                    values => values.Where(x => x > 1).Count();
                Console.WriteLine(run(new[] { 1, 2, 3 }));
                """,
                """
                namespace System.Linq.Expressions
                {
                    static class Consumer
                    {
                        public delegate int Expression(int[] values);
                    }
                }
                """),
            "Where.Count");

    [Theory]
    [MemberData(nameof(QueriesOverMemory))]
    public void ChainsInTheClausesOfAQueryOverMemoryAreIntercepted(
        string name,
        string query,
        string first,
        string second)
    {
        Assert.NotEmpty(name);

        ExpressionTreePrograms.IsIntercepted(
            ExpressionTreePrograms.Source(
                "int[][] rows = { new[] { 1, 2, 3 }, new[] { 4 } };\nvar q = " + query + ";\n"
                + "Console.WriteLine(Dump.Value(q));"),
            first,
            second);
    }

    [Theory]
    [MemberData(nameof(EagerBesideAQuery))]
    public void ChainEvaluatedEagerlyBesideAQueryIsIntercepted(string name, string query)
    {
        Assert.NotEmpty(name);

        ExpressionTreePrograms.IsIntercepted(
            ExpressionTreePrograms.Source(
                Data + "var q = " + query + ";\nDump.Tree(q.Expression);\nConsole.WriteLine(Dump.Value(q));"),
            "Where.ToList");
    }

    [Fact]
    public void OuterChainIsInterceptedWhileTheChainInTheTreeInsideItsLambdaIsRefused()
    {
        var source = ExpressionTreePrograms.Source(
            Data + "Console.WriteLine(data.Select(x => H.Run(() => data.Where(y => y > x).Count())).Sum());",
            "static class H { public static int Run(Expression<Func<int>> e) "
            + "{ Dump.Tree(e.Body); return e.Compile()(); } }");

        var run = Harness.Report(source);

        Parity.AssertSame(Harness.Classic(source), run.Result);
        ReportAgreementTests.AssertAgreement(source, run);
        Assert.Equal(
            [("Intercepted", string.Empty, "Select.Sum"), ("Refused", "ChainShapeNotSupported", "Where.Count")],
            ReportReader.Chains(run.Report).Select(e => (e.Outcome, e.Reason, e.Chain)));
    }

    [Theory]
    [MemberData(nameof(OtherReasons))]
    public void ChainRefusedForAnotherCauseKeepsItsReasonInAndOutOfATree(
        string body,
        string reason,
        string link,
        string chain)
    {
        foreach (var target in new[] { "Expression<Func<int[], object>>", "Func<int[], object>" })
        {
            AssertRefusedAlone(target + " e = v => " + body + ";", reason, link, chain);
        }
    }

    // TUnwritten0 is the name the plan gives the anonymous type, so the consumer's own parameter hides it.
    [Theory]
    [InlineData("Expression<Func<TUnwritten0[], object>>")]
    [InlineData("Func<TUnwritten0[], object>")]
    public void ChainOverATypeThatCannotBeNamedKeepsThatReasonInAndOutOfATree(string target) => AssertRefusedAlone(
        "Hidden<int>(); static void Hidden<TUnwritten0>() { " + target
            + " e = v => v.Select(x => new { V = x }).Select(y => y.V).Count(); }",
        "TypeNotNameable",
        string.Empty,
        "Select.Select.Count");

    private static void AssertRefusedAlone(string statements, string reason, string link, string chain)
    {
        var run = Harness.Report(ExpressionTreePrograms.Source(statements));

        var entry = Assert.Single(ReportReader.Chains(run.Report));
        Assert.Equal(("Refused", reason, link, chain), (entry.Outcome, entry.Reason, entry.Link, entry.Chain));
        Assert.Empty(run.Result.Diagnostics);
        Assert.Empty(run.Result.GeneratedSources);
    }

    [Fact]
    public void EntryForAChainInATreeCarriesWhatAnyRefusedEntryCarries()
    {
        var inTree = Entry(Tree + " e = " + Chain + ";");
        var ordinary = Entry(Data + "IEnumerable<int> d = data; Console.WriteLine(d.Where(x => x > 1).Count());");

        Assert.Equal(ordinary.Id, inTree.Id);
        Assert.Equal(ordinary.Severity, inTree.Severity);
        Assert.Equal("RootTypeNotSupported", ordinary.Properties[ReportDescriptors.ReasonProperty]);
        Assert.Equal(
            ordinary.Properties.SetItem(ReportDescriptors.ReasonProperty, "ChainShapeNotSupported")
                .OrderBy(pair => pair.Key, StringComparer.Ordinal),
            inTree.Properties.OrderBy(pair => pair.Key, StringComparer.Ordinal));
        Assert.Equal(
            ordinary.GetMessage(CultureInfo.InvariantCulture)
                .Replace("RootTypeNotSupported", "ChainShapeNotSupported", StringComparison.Ordinal),
            inTree.GetMessage(CultureInfo.InvariantCulture));
    }

    private static Microsoft.CodeAnalysis.Diagnostic Entry(string statements) => Assert.Single(
        Harness.Report(ExpressionTreePrograms.Source(statements)).Report,
        diagnostic => diagnostic.Id != ReportDescriptors.SummaryId);

    private static string Show(string tree) =>
        "Dump.Tree(" + tree + ");\nConsole.WriteLine(" + tree + ".Compile()(data));";

    private static string[] Names() => [.. Terminals.Select(terminal => terminal.Chain)];

    private static string Matrix(bool overList, bool generic, string runner)
    {
        var element = generic ? "T" : "int";
        var type = overList ? "List<" + element + ">" : element + "[]";
        var values = overList ? "new List<int> { 1, 2, 3 }" : "new[] { 1, 2, 3 }";
        var calls = string.Join("\n", Terminals.Select(terminal =>
            "H." + runner + "((" + type + " v) => v.Where(x => x.ToString() != \"1\")." + terminal.Call + ", data);"));

        return generic
            ? ExpressionTreePrograms.Source(
                "Generic.Run(" + values + ");",
                Runners + "\nstatic class Generic { public static void Run<T>(" + type + " data) where T : notnull\n{\n"
                + calls + "\n} }")
            : ExpressionTreePrograms.Source(type + " data = " + values + ";\n" + calls, Runners);
    }
}
