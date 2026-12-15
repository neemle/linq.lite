using System.Text;

namespace LinqLite.Integration.Tests;

internal static class MatchTerminalPrograms
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n"
        + "using System.Text;\n\n";

    private const string Runtime = """
        static class H
        {
            private static readonly StringBuilder trace = new();
            private static int[]? array;
            private static List<int>? list;
            private static int change;
            private static int changeAt;
            private static int calls;
            public static int Target;

            public static bool W(int x) => Enter("w", x) != 3;

            public static bool G(int x) => Enter("g", x) % 100 >= Target;

            public static bool P(int x) => Enter("p", x) % 100 >= Target;

            public static int S(int x) => Enter("s", x) + 100;

            public static string Show(object? value) => value?.ToString() ?? "null";

            public static void Run(string label, int[] values, int target, Func<int[], string> go) =>
                Once(label, values, target, -1, 0, items => go(items), false);

            public static void Run(string label, int[] values, int target, Func<List<int>, string> go) =>
                Once(label, values, target, -1, 0, items => go(list!), true);

            public static void Changed(string label, int[] values, int target, Func<int[], string> go, int changes) =>
                Every(label, values, target, items => go(items), false, changes);

            public static void Changed(
                string label, int[] values, int target, Func<List<int>, string> go, int changes) =>
                Every(label, values, target, items => go(list!), true, changes);

            private static void Every(
                string label, int[] values, int target, Func<int[], string> go, bool overList, int changes)
            {
                for (var at = 1; at <= values.Length * 3; at++)
                    for (var kind = 0; kind < changes; kind++)
                        Once(label + " " + at + "." + kind, values, target, kind, at, go, overList);
            }

            private static void Once(
                string label, int[] values, int target, int kind, int at, Func<int[], string> go, bool overList)
            {
                var items = (int[])values.Clone();
                array = overList ? null : items;
                list = overList ? new List<int>(items) : null;
                Target = target;
                change = kind;
                changeAt = at;
                calls = 0;
                trace.Clear();
                string outcome;
                try { outcome = "= " + go(items); }
                catch (Exception e)
                {
                    outcome = "! " + e.GetType().FullName + "|" + (e as ArgumentException)?.ParamName + "|" + e.Message;
                }

                var after = list is null ? string.Join(",", items) : string.Join(",", list);
                Console.WriteLine(label + ":" + trace + " " + outcome + " [" + after + "]");
            }

            private static int Enter(string tag, int value)
            {
                trace.Append(' ').Append(tag).Append(value);
                calls++;
                if (calls == changeAt && change >= 0) Apply();
                return value;
            }

            private static void Apply()
            {
                if (array is not null)
                {
                    array[change == 0 ? array.Length - 1 : array.Length / 2] = change == 0 ? 7 : 3;
                    return;
                }

                switch (change)
                {
                    case 0: list!.Add(7); break;
                    case 1: list!.Insert(0, 6); break;
                    case 2: if (list!.Count > 0) list.RemoveAt(0); break;
                    case 3: if (list!.Count > 0) list.RemoveAt(list.Count - 1); break;
                    case 4: list!.Clear(); break;
                    default: if (list!.Count > 0) list[list.Count - 1] = 7; break;
                }
            }
        }
        """;

    public const int ListChanges = 6;

    public const int ArrayChanges = 2;

    public static readonly (string Name, string Terminal, bool Takes)[] Forms =
    [
        ("first", "First", true),
        ("firstordefault", "FirstOrDefault", true),
        ("last", "Last", true),
        ("lastordefault", "LastOrDefault", true),
        ("single", "Single", false),
        ("singleordefault", "SingleOrDefault", false),
        ("single-match", "Single", true),
        ("singleordefault-match", "SingleOrDefault", true),
    ];

    private static readonly (string Name, string Matching, string Only)[] Chains =
    [
        ("where", ".Where(x => H.W(x))", ".Where(x => H.G(x))"),
        ("select", ".Select(x => H.S(x))", ".Select(x => H.S(x))"),
        ("where-select", ".Where(x => H.W(x)).Select(x => H.S(x))", ".Where(x => H.G(x)).Select(x => H.S(x))"),
        ("select-where", ".Select(x => H.S(x)).Where(x => H.W(x))", ".Select(x => H.S(x)).Where(x => H.G(x))"),
        ("select-select", ".Select(x => H.S(x)).Select(x => H.S(x))", ".Select(x => H.S(x)).Select(x => H.S(x))"),
    ];

    public static int Sites => Forms.Length * Chains.Length * 2 * 2;

    public static int Interceptors =>
        Chains.Sum(chain => Forms.Sum(form => Parity.Links("a" + Chain(chain, form.Takes)) + 1)) * 2 * 2;

    public static string Source(Func<string, string> statements)
    {
        var classes = new StringBuilder();
        var calls = new StringBuilder();
        var index = 0;
        foreach (var overList in new[] { false, true })
        {
            foreach (var generic in new[] { false, true })
            {
                foreach (var chain in Chains)
                {
                    foreach (var form in Forms)
                    {
                        classes.Append(Declaration(index, chain, form, overList, generic));
                        var label = (overList ? "list." : "array.") + (generic ? "generic." : "closed.")
                            + chain.Name + "." + form.Name;
                        var go = "S" + index + ".Go" + (generic ? "<int>" : string.Empty);
                        calls.Append(statements(label).Replace("@GO@", go, StringComparison.Ordinal));
                        index++;
                    }
                }
            }
        }

        return Header + calls + "\n" + Runtime + "\n" + classes;
    }

    private static string Chain((string Name, string Matching, string Only) chain, bool takes) =>
        takes ? chain.Matching : chain.Only;

    private static string Declaration(
        int index,
        (string Name, string Matching, string Only) chain,
        (string Name, string Terminal, bool Takes) form,
        bool overList,
        bool generic)
    {
        var element = generic ? "E" : "int";
        var links = Chain(chain, form.Takes);
        var text = generic
            ? links.Replace("H.W(x)", "H.W(V(x))", StringComparison.Ordinal)
                .Replace("H.G(x)", "H.G(V(x))", StringComparison.Ordinal)
                .Replace("H.S(x)", "(E)(object)H.S(V(x))", StringComparison.Ordinal)
            : links;
        var argument = form.Takes ? (generic ? "x => H.P(V(x))" : "x => H.P(x)") : string.Empty;
        var root = overList ? "List<" + element + ">" : element + "[]";
        var accessor = generic ? "    static int V<E>(E x) => (int)(object)x!;\n\n" : string.Empty;
        return "static class S" + index + "\n{\n" + accessor
            + "    public static string Go" + (generic ? "<E>" : string.Empty) + "(" + root + " a)\n"
            + "        => H.Show(a" + text + "." + form.Terminal + "(" + argument + "));\n}\n";
    }
}
