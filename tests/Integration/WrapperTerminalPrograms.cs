using System.Text;

namespace LinqLite.Integration.Tests;

// One site per chain, terminal and root: an added item or operand at a generic site, or behind an index link over a
// state that already holds a link, answered by a terminal other than Count, Sum and ToList.
internal static class WrapperTerminalPrograms
{
    // Behind an index link over a state that holds a link already, then two chains that answered every terminal
    // before, and at a generic site one added value or operand on the root, or one value behind a lambda.
    private static readonly string[] Opened =
    [
        "Skip(1).Where(H.X).Append(7)", "Skip(1).Select(H.Y).Prepend(7)", "Take(3).Where(H.X).Concat(new[] { 7, 8 })",
        "Skip(1).Where(H.X).Concat(new List<int> { 7, 8 })", "Append(6).Select(H.Y).Append(7)",
        "Concat(new[] { 6 }).Where(H.X).Prepend(7)", "Skip(1).Where(H.Grow).Concat(H.Grown)",
    ];

    private static readonly string[] Held = ["Where(H.X).Append(7)", "Select(H.Y).Prepend(7)"];

    private static readonly string[] OnTheRoot = ["Append(v)", "Prepend(v)", "Concat(o)", "Concat(l)"];

    private static readonly string[] Walked =
    [
        "Where(w).Append(v)", "Where(w).Prepend(v)", "Where(x).Append(v)", "Select(y).Prepend(v)",
    ];

    // Over a counted source System.Linq asks the count, so ElementAt and ToDictionary stay with it; ToDictionary
    // stays behind any Select.
    private static readonly string[] Counted = ["Select(s).Append(v)", "Select(s).Prepend(v)"];

    private static readonly string[] Terminals =
    [
        "ToArray()", "First()", "FirstOrDefault()", "Last()", "LastOrDefault()", "ElementAt(0)", "ElementAt(2)",
        "ElementAtOrDefault(-1)", "ElementAtOrDefault(9)", "Any()", "Contains(@V)", "First(@P)", "Any(@P)",
        "All(@P)", "Count(@P)", "Last(@P)", "LastOrDefault(@P)", "Single()", "SingleOrDefault(@P)", "Min()", "Max()",
        "Aggregate(@F)", "ToHashSet()", "ToDictionary(@K)",
    ];

    private const string Runtime = """
        static class H
        {
            public static readonly System.Text.StringBuilder Log = new();
            private static int calls;
            public static int Fails;
            public static List<int> Grown = new();

            private static void Enter(char link, object? x, int i)
            {
                Log.Append(link).Append(x).Append('@').Append(i).Append(' ');
                if (++calls == Fails) throw new InvalidOperationException();
            }

            public static bool W(int x) { Enter('w', x, -1); return x % 2 != 0 || x > 4; }
            public static int S(int x) { Enter('s', x, -1); return x + 1; }
            public static bool X(int x, int i) { Enter('x', x, i); return (x + i) % 3 != 0; }
            public static int Y(int x, int i) { Enter('y', x, i); return x + 2 * i; }
            public static bool P(int x) { Enter('p', x, -1); return x > 3; }
            public static int F(int t, int x) { Enter('f', x, -1); return t * 31 + x; }
            public static int K(int x) { Enter('k', x, -1); return x; }

            // Grows the operand of a Concat while the source ahead of it is walked.
            public static bool Grow(int x, int i)
            {
                Enter('g', x, i);
                if (x == 5) Grown.Add(x);
                return true;
            }

            private static string Show(object? value) => value switch
            {
                null => "null",
                int[] array => "[" + string.Join(",", array) + "]",
                HashSet<int> set => "{" + string.Join(",", set) + "}",
                Dictionary<int, int> map => "{" + string.Join(",", map.Keys) + "}",
                _ => value.ToString()!,
            };

            private static readonly int[]?[] Sources =
                [null, new int[0], new[] { 3 }, new[] { 0, 0 }, new[] { 3, 1, 4, 1, 5, 9 }];

            public static void Array<R>(string name, Func<int[], R> go) =>
                Every(name, v => go(v is null ? null! : (int[])v.Clone()));

            public static void List<R>(string name, Func<List<int>, R> go) =>
                Every(name, v => go(v is null ? null! : new List<int>(v)));

            private static void Every<R>(string name, Func<int[]?, R> go)
            {
                for (var source = 0; source < Sources.Length; source++)
                    Once(name + " s" + source, go, Sources[source], 0);
                for (var fail = 1; fail <= 3; fail++)
                    Once(name + " f" + fail, go, Sources[^1], fail);
            }

            private static void Once<R>(string name, Func<int[]?, R> go, int[]? source, int fails)
            {
                Log.Clear();
                Grown = new List<int> { 2 };
                calls = 0;
                Fails = fails;
                string outcome;
                try { outcome = Show(go(source)); }
                catch (Exception e) { outcome = e.GetType().Name + (e as ArgumentException)?.ParamName; }
                Console.WriteLine(name + " " + outcome + " | " + Log);
            }
        }

        """;

    public static int Sites => 2 * Shapes().Sum(shape => shape.Terminals.Count);

    public static string Source()
    {
        var calls = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        var sites = new StringBuilder();
        var index = 0;
        foreach (var overList in new[] { false, true })
        {
            var root = overList ? "List" : "Array";
            foreach (var (chain, generic, terminals) in Shapes())
            {
                foreach (var terminal in terminals)
                {
                    calls.Append("H.").Append(root).Append("(\"").Append(index).Append("\", M").Append(index)
                        .Append(".Go);\n");
                    sites.Append(generic
                        ? GenericSite(index++, overList, chain, terminal)
                        : ClosedSite(index++, overList, chain, terminal));
                }
            }
        }

        return calls.Append('\n').Append(Runtime).Append(sites).ToString();
    }

    // The end of a sequence and the search for a value are not walked behind a link; a number is named to order it.
    private static IEnumerable<(string Chain, bool Generic, IReadOnlyList<string> Terminals)> Shapes()
    {
        string[] walked = [.. Terminals.Where(one => !Unwalked(one))];
        string[] reducing = ["Sum()", "Sum(@K)", "Average()", "Max(@K)", "MinBy(@K)", "LongCount()"];
        return Opened.Select(chain => (chain, false, (IReadOnlyList<string>)
                [.. Terminals.Where(one => !Ended(one)), .. reducing]))
            .Concat(Held.Select(chain => (chain, false, (IReadOnlyList<string>)Terminals)))
            .Concat(OnTheRoot.Select(chain => (chain, true, (IReadOnlyList<string>)Terminals)))
            .Concat(Walked.Select(chain => (chain, true, (IReadOnlyList<string>)[.. walked.Where(one =>
                !(chain.StartsWith("Select(", StringComparison.Ordinal) && Keyed(one)))])))
            .Concat(Counted.Select(chain => (chain, true, (IReadOnlyList<string>)[.. walked.Where(one =>
                !Keyed(one) && !one.StartsWith("ElementAt", StringComparison.Ordinal))])));
    }

    private static bool Keyed(string terminal) => terminal.StartsWith("ToDictionary", StringComparison.Ordinal);

    private static bool Ended(string terminal) => terminal is "Last()" or "LastOrDefault()" or "Contains(@V)";

    private static bool Unwalked(string terminal) => Ended(terminal) || terminal is "Min()" or "Max()";

    private static string Terminal(string terminal, string value, string p, string f, string k) => terminal
        .Replace("@V", value, StringComparison.Ordinal).Replace("@P", p, StringComparison.Ordinal)
        .Replace("@F", f, StringComparison.Ordinal).Replace("@K", k, StringComparison.Ordinal);

    private static string ClosedSite(int index, bool overList, string chain, string terminal) =>
        "static class M" + index + "\n{\n    // " + chain + "." + terminal + "\n    public static object? Go("
        + (overList ? "List<int>" : "int[]") + " a) =>\n        a." + chain + "."
        + Terminal(terminal, "7", "H.P", "H.F", "H.K") + ";\n}\n";

    private static string GenericSite(int index, bool overList, string chain, string terminal)
    {
        var root = overList ? "List<T>" : "T[]";
        return "static class M" + index + "\n{\n    // " + chain + "." + terminal + "\n    private static object? G<T>("
            + root + " a, T v, T[] o, List<T> l, Func<T, bool> w, Func<T, T> s, Func<T, int, bool> x, "
            + "Func<T, int, T> y, Func<T, bool> p, Func<T, T, T> f, Func<T, T> k) where T : notnull =>\n        a."
            + chain + "." + Terminal(terminal, "v", "p", "f", "k") + ";\n\n    public static object? Go("
            + (overList ? "List<int>" : "int[]") + " a) =>\n        G<int>(a, 1, new[] { 7, 8 }, "
            + "new List<int> { 7, 8 }, H.W, H.S, H.X, H.Y, H.P, H.F, H.K);\n}\n";
    }
}
