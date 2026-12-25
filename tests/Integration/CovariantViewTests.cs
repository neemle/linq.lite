using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// A link or a terminal that reads a sequence of string as one of object, where the source is a List<T> or a stage.
public sealed class CovariantViewTests
{
    private const string Usings = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Sources = """
        string[] a = { "a", "bb", "ccc", "d" };
        var l = new List<string>(a);
        List<string> derived = new Derived { "a", "bb", "ccc" };
        List<string> own = new Own { "a", "bb", "ccc" };

        """;

    private const string Support = """

        static class T
        {
            private static readonly List<string> Log = new();

            public static R Seen<R>(string link, object? value, R result)
            {
                Log.Add(link + value);
                return result;
            }

            public static void Show(Func<object?> call)
            {
                Log.Clear();
                string text;
                try { text = Text(call()); }
                catch (Exception e) { text = e.GetType().Name + " " + (e as ArgumentException)?.ParamName; }
                Console.WriteLine(text + " " + string.Join(",", Log));
            }

            private static string Text(object? value) =>
                value is not System.Collections.IEnumerable items || value is string
                    ? value?.ToString() ?? "null"
                    : value.GetType() + " " + value.GetType().GetProperty("Capacity")?.GetValue(value) + "["
                        + string.Join(";", Each(items)) + "]";

            private static IEnumerable<object?> Each(System.Collections.IEnumerable items)
            {
                foreach (var item in items)
                {
                    yield return item;
                }
            }
        }

        class Derived : List<string>;

        class Own : List<string>, IEnumerable<string>
        {
            IEnumerator<string> IEnumerable<string>.GetEnumerator()
            {
                yield return "own";
                yield return "owner";
            }
        }
        """;

    private static readonly (string Name, string Call)[] Before =
    [
        ("Where", """.Where(x => T.Seen("w", x, x.Length > 1))"""),
        ("Select", """.Select(x => T.Seen("s", x, x + "!"))"""),
        ("Where", """.Where((x, i) => T.Seen("i", x, i != 1))"""),
        ("Select", """.Select((x, i) => T.Seen("j", x, x + i))"""),
    ];

    private static readonly (string Name, string Call)[] Partitions =
    [
        ("Skip", ".Skip(1)"),
        ("Skip.Take", ".Skip(1).Take(2)"),
        ("Select.Skip", """.Select(x => T.Seen("s", x, x + "!")).Skip(1)"""),
        ("Where.Skip", """.Where(x => T.Seen("w", x, x.Length > 1)).Skip(1)"""),
        ("Skip.Select", """.Skip(1).Select(x => T.Seen("s", x, x + "!"))"""),
        ("Skip.Where", """.Skip(1).Where(x => T.Seen("w", x, x.Length > 1))"""),
        ("Where.Take.Select", """.Where(x => T.Seen("w", x, x.Length > 1)).Take(2).Select(x => x + "?")"""),
    ];

    private static readonly (string Name, string Call)[] Views =
    [
        ("Where", """.Where<object>(x => T.Seen("W", x, !x.Equals("bb")))"""),
        ("Select", """.Select<object, object>(x => T.Seen("S", x, x))"""),
        ("Where", """.Where<object>((x, i) => T.Seen("I", x, i != 2))"""),
        ("Select", """.Select<object, object>((x, i) => T.Seen("J", x, x))"""),
    ];

    private static readonly TerminalKind[] Kinds =
        [.. TerminalForms.Tabled.Where(kind => !TerminalForms.OverInt(kind) && !TerminalForms.Builds(kind))];

    public static TheoryData<string> Roots => new("a", "l", "derived", "own");

    [Theory]
    [MemberData(nameof(Roots))]
    public void ALinkThatReadsAWiderElementIsInterceptedWithEveryTerminal(string root)
    {
        var stages = Before.ToList();
        if (root != "a")
        {
            stages.Add((string.Empty, string.Empty));
        }

        AssertIntercepted(
            root,
            from stage in stages
            from view in Views
            from kind in Kinds
            select ((stage.Name + "." + view.Name).TrimStart('.'), stage.Call + view.Call, kind, string.Empty));
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void ATerminalThatReadsAWiderElementIsInterceptedBehindEveryPairOfLinks(string root) =>
        AssertIntercepted(
            root,
            from first in Before
            from second in Before.Append((Name: string.Empty, Call: string.Empty))
            from kind in Kinds
            select ((first.Name + "." + second.Name).TrimEnd('.'), first.Call + second.Call, kind, "object"));

    [Theory]
    [MemberData(nameof(Roots))]
    public void ALinkThatReadsAWiderElementBehindAPartitionIsIntercepted(string root) =>
        AssertIntercepted(
            root,
            from partition in Partitions
            from view in Views
            from kind in Kinds
            select (partition.Name + "." + view.Name, partition.Call + view.Call, kind, string.Empty));

    [Theory]
    [MemberData(nameof(Roots))]
    public void ATerminalThatReadsAWiderElementBehindAPartitionIsIntercepted(string root) =>
        AssertIntercepted(
            root,
            from partition in Partitions
            from kind in Kinds
            select (partition.Name, partition.Call, kind, "object"));

    [Fact]
    public void AGenericSiteThatReadsAWiderElementBehindALinkStaysOnSystemLinq()
    {
        var source = Usings + """
            Run.Go(new List<string> { "a", "bb" });

            static class Run
            {
                public static void Go<U>(List<U> l) where U : class
                {
                    Console.WriteLine(l.Where(x => true).Count<object>());
                    Console.WriteLine(l.Where(x => true).Select<object, U>(x => l[0]).Count());
                    Console.WriteLine(l.Count<object>());
                }
            }
            """;

        var chains = ReportReader.Chains(Harness.Report(source).Report);

        Assert.Equal(3, chains.Length);
        Assert.All(chains, chain => Assert.Equal(
            (ReportDescriptors.RefusedId, "LinkOutsideUnitTable"), (chain.Id, chain.Reason)));
        Parity.Untouched(source);
    }

    [Fact]
    public void AGenericSiteWhoseFirstLinkReadsAWiderElementWalksTheSequence()
    {
        var source = Usings + Sources + """
            Run.Go(l);
            Run.Go(derived);
            Run.Go(own);
            Run.Go(new List<string>());
            Run.Go(new List<object> { "o", "pp" });
            Run.Go((List<string>)null!);

            static class Run
            {
                public static void Go<U>(List<U> l) where U : class
                {
                    T.Show(() => l.Where<object>(x => T.Seen("w", x, true)).Count());
                    T.Show(() => l.Where<object>(x => T.Seen("w", x, true)).ToList());
                    T.Show(() => l.Where<object>(x => T.Seen("w", x, true)).Last());
                    T.Show(() => l.Where<object>(x => true).Where(x => T.Seen("v", x, true)).ToArray());
                    T.Show(() => l.Select<object, object>(x => T.Seen("s", x, x)).ToArray());
                    T.Show(() => l.Select<object, object>(x => T.Seen("s", x, x)).Count());
                    T.Show(() => l.Where<object>((x, i) => T.Seen("i", x, i < 1)).First());
                    T.Show(() => l.Select<object, U>(x => (U)x).Aggregate(0, (n, x) => n + 1));
                    T.Show(() => l.Where<object>((Func<object, bool>)null!).Count());
                    T.Show(() => l.Where<object>(x => T.Seen("t", x, true)).Skip(1).Take(1).ToArray());
                    T.Show(() => l.Where<object>(x => true).Aggregate(0, (n, x) => n + 1, n => T.Seen("r", n, n)));
                }
            }

            """ + Support;

        ContinuedTerminalRun.Intercepted(
            source,
            [
                "Where.Count", "Where.ToList", "Where.Last", "Where.Where.ToArray", "Select.ToArray",
                "Select.Count", "Where.First", "Select.Aggregate", "Where.Count", "Where.Skip.Take.ToArray",
                "Where.Aggregate",
            ]);
    }

    private static void AssertIntercepted(
        string root,
        IEnumerable<(string Name, string Call, TerminalKind Kind, string Read)> rows)
    {
        var chains = rows.ToList();
        var source = Usings + Sources
            + string.Concat(chains.Select(row => "T.Show(() => " + root + row.Call + "."
                + TerminalForms.Method(row.Kind) + Spelled(row.Kind, row.Read) + ");\n"))
            + Support;

        ContinuedTerminalRun.Intercepted(
            source, [.. chains.Select(row => row.Name + "." + TerminalForms.Method(row.Kind))]);
    }

    private static string Spelled(TerminalKind kind, string read)
    {
        var (types, arguments) = TerminalForms.Argument(kind) switch
        {
            TerminalArgumentForm.Predicate => (read, """x => T.Seen("p", x, x.ToString()!.Length > 1)"""),
            TerminalArgumentForm.Index => (read, "1"),
            TerminalArgumentForm.Value => (read, """(object)"ccc" """),
            TerminalArgumentForm.Fold => (read, """(t, x) => T.Seen("f", x, x)"""),
            TerminalArgumentForm.SeededFold => (And(read, "int"), """0, (n, x) => T.Seen("f", x, n + 1)"""),
            TerminalArgumentForm.SelectedFold =>
                (And(read, "int, int"), """0, (n, x) => T.Seen("f", x, n + 1), n => n * 2"""),
            _ => (read, string.Empty),
        };
        return (types.Length == 0 ? string.Empty : "<" + types + ">") + "(" + arguments + ")";
    }

    private static string And(string read, string further) => read.Length == 0 ? read : read + ", " + further;
}
