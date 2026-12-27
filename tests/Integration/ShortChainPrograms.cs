using System.Text;
using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// One site per short chain and terminal: a letter is a link, and the counts of Skip and Take arrive at run time.
internal static class ShortChainPrograms
{
    private const int SitesInAPart = 240;

    private const string Short = "WSXACDEHKT";

    private static readonly string[] Yielding = ["I", "J", "B", "Y", "Q", "Z", "G"];

    private static readonly string[] Terminals =
        ["First()", "Last()", "Count()", "ElementAt(i)", "Any()", "ToArray()"];

    private static readonly string[] Positions =
        ["ElementAt(i)", "ElementAtOrDefault(i)", "First()", "FirstOrDefault()", "Any()"];

    private static readonly Dictionary<char, string> Links = new()
    {
        ['W'] = ".Where(p)",
        ['S'] = ".Select(f)",
        ['X'] = ".Select(x)",
        ['A'] = ".Append(7)",
        ['C'] = ".Concat(more)",
        ['D'] = ".Distinct()",
        ['E'] = ".Except(more)",
        ['H'] = ".TakeWhile(t)",
        ['I'] = ".Intersect(evens)",
        ['J'] = ".IntersectBy(evens, f)",
        ['B'] = ".ExceptBy(more, f)",
        ['Y'] = ".DistinctBy(f)",
        ['Q'] = ".SkipWhile(t)",
        ['Z'] = ".Zip(evens, g)",
        ['G'] = ".GroupJoin(evens, f, f, (o, found) => o + 1)",
        ['F'] = ".DefaultIfEmpty()",
        ['R'] = ".Reverse()",
    };

    private const string Runtime = """
        static class H
        {
            private static readonly System.Text.StringBuilder Log = new();
            private static readonly int[][] Counts =
                [[0, 0, 0, 0, 0, 0], [1, 1, 1, 1, 1, 1], [2, 0, 1, 3, 1, 2], [-1, 2, -1, 1, 9, 1],
                    [1, int.MaxValue, 1, 2, 1, 1]];

            public static string Show(object? value) => value is System.Collections.IEnumerable items
                ? "[" + string.Join(",", items.Cast<object>()) + "]"
                : value + "";

            private static int Enter(char name, int value)
            {
                Log.Append(name).Append(value);
                return value;
            }

            public static void Run(
                string name,
                Func<int[], int, Func<int, bool>, Func<int, int>, Func<int, int, int>, Func<int, bool>,
                    Func<int, int, int>, string> go)
            {
                Func<int, bool> p = v => Enter('p', v) % 3 != 0;
                Func<int, int> f = v => Enter('f', v) + 1;
                Func<int, int, int> x = (v, at) => Enter('x', v) * 3 + at;
                Func<int, bool> t = v => Enter('t', v) < 6;
                Func<int, int, int> g = (v, w) => Enter('g', v) + w;
                var line = new System.Text.StringBuilder(name);
                foreach (var c in Counts)
                {
                    foreach (var i in new[] { -1, 0, 2 })
                    {
                        Log.Clear();
                        try { line.Append(' ').Append(go(c, i, p, f, x, t, g)); }
                        catch (Exception e)
                        {
                            line.Append(' ').Append(e.GetType().Name + (e as ArgumentException)?.ParamName);
                        }

                        line.Append('|').Append(Log);
                    }
                }

                Console.WriteLine(line);
            }
        }

        """;

    public static int Parts => (Sites().Count + SitesInAPart - 1) / SitesInAPart;

    public static IReadOnlyList<(string Chain, string Terminal)> Part(int part) =>
        [.. Sites().Skip(part * SitesInAPart).Take(SitesInAPart)];

    public static IReadOnlyList<(string Chain, string Terminal)> OverOpaque() =>
        [.. Skipped([.. Yielding, "E", "H", "EW"], Positions)];

    // What the unit table refuses is left to System.Linq; every other site has to be intercepted.
    public static IReadOnlyList<string> Left(IReadOnlyList<(string Chain, string Terminal)> sites) =>
    [
        .. from placed in sites.Select((site, at) => (site.Chain, site.Terminal, Root: IsList(at)
               ? RootKind.List
               : RootKind.Array))
           let fold = UnitTable.Fold(placed.Root, placed.Chain.Select(Operator),
               Enum.Parse<TerminalKind>(placed.Terminal[..placed.Terminal.IndexOf('(')]))
           where !fold.Accepted
           select Parity.Left("a" + Written(placed.Chain) + "." + placed.Terminal, fold.Refusal.ToString()!),
    ];

    public static string Source(IReadOnlyList<(string Chain, string Terminal)> sites)
    {
        var calls = new StringBuilder("using System;\nusing System.Linq;\n\n")
            .Append("int[] a = [3, 1, 4, 1, 5, 9, 2, 6, 8, 3];\nint[] more = [4, 9, 11];\n")
            .Append("int[] evens = [2, 4, 6, 8, 10];\n");
        var methods = new StringBuilder();
        for (var at = 0; at < sites.Count; at++)
        {
            var list = IsList(at);
            var (chain, terminal) = sites[at];
            calls.Append("H.Run(\"" + chain + "." + terminal + "\", (c, i, p, f, x, t, g) => M" + at + ".Go(")
                .Append(list ? "new System.Collections.Generic.List<int>(a)" : "a")
                .Append(", more, evens, c, i, p, f, x, t, g));\n");
            methods.Append(Method(at, chain, terminal, list));
        }

        return calls.Append('\n').Append(Runtime).Append(methods).ToString();
    }

    private static List<(string Chain, string Terminal)> Sites() =>
    [
        .. Partitioned().SelectMany((chain, at) => Terminals.Where((_, place) => place % 2 == at % 2)
                .Select(terminal => (chain, terminal)))
            .Concat(Skipped(Upto(Short, 2), Terminals))
            .Concat(Skipped(Yielding, Positions))
            .Concat(Skipped(["", "E", "X"], Terminals, "F", "R"))
            .Distinct(),
    ];

    private static IEnumerable<string> Partitioned() =>
        Upto(Short, 3).Where(chain => chain.Contains('K') || chain.Contains('T'));

    private static IEnumerable<(string Chain, string Terminal)> Skipped(
        IEnumerable<string> bases, string[] terminals, params string[] after) =>
        from start in bases
        from skips in new[] { "KK", "KKK" }
        from end in after.Length == 0 ? [""] : after
        from terminal in terminals
        select (start + skips + end, terminal);

    private static IEnumerable<string> Upto(string links, int length) => length == 0
        ? [""]
        : Upto(links, length - 1).SelectMany(chain => chain.Length == length - 1
            ? links.Select(link => chain + link).Prepend(chain)
            : [chain]);

    private static bool IsList(int at) => (at + at / Terminals.Length) % 2 == 1;

    private static readonly Dictionary<char, OperatorKind> Operators = new()
    {
        ['W'] = OperatorKind.Where,
        ['S'] = OperatorKind.Select,
        ['X'] = OperatorKind.SelectIndexed,
        ['A'] = OperatorKind.Append,
        ['C'] = OperatorKind.Concat,
        ['D'] = OperatorKind.Distinct,
        ['E'] = OperatorKind.Except,
        ['H'] = OperatorKind.TakeWhile,
        ['K'] = OperatorKind.Skip,
        ['T'] = OperatorKind.Take,
        ['I'] = OperatorKind.Intersect,
        ['J'] = OperatorKind.IntersectBy,
        ['B'] = OperatorKind.ExceptBy,
        ['Y'] = OperatorKind.DistinctBy,
        ['Q'] = OperatorKind.SkipWhile,
        ['Z'] = OperatorKind.ZipSelector,
        ['G'] = OperatorKind.GroupJoin,
        ['F'] = OperatorKind.DefaultIfEmpty,
    };

    private static OperatorKind Operator(char link) => Operators.GetValueOrDefault(link, OperatorKind.Reverse);

    private static string Written(string chain)
    {
        var count = 0;
        return string.Concat(chain.Select(link => link switch
        {
            'K' => ".Skip(c[" + count++ + "])",
            'T' => ".Take(9 - c[" + count++ + "])",
            _ => Links[link],
        }));
    }

    private static string Method(int at, string chain, string terminal, bool list) =>
        "static class M" + at + "\n{\n    public static string Go("
            + (list ? "System.Collections.Generic.List<int>" : "int[]")
            + " a, int[] more, int[] evens, int[] c, int i, Func<int, bool> p, Func<int, int> f,\n"
            + "        Func<int, int, int> x, Func<int, bool> t, Func<int, int, int> g) =>\n        H.Show(a"
            + Written(chain) + "." + terminal + ");\n}\n";
}
