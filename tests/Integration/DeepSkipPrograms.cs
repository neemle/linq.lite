using System.Text;

namespace LinqLite.Integration.Tests;

// One site per chain, terminal, root and call form: Where (W), Select (S), Skip (K), Take (T) with counts at run time.
internal static class DeepSkipPrograms
{
    private static readonly string[] Chains =
    [
        "WKWKWK", "SKWKWK", "WKSKSK", "WSKSKSKS", "WKSKWKS", "WKSKSTWK", "SKSKWKSKW", "WKKWKSWK", "WKWKWKWKS",
        "WSKSKS",
    ];

    private static readonly string[] Terminals =
    [
        "Count()", "Sum()", "ToList()", "ToArray()", "Any()", "First()", "FirstOrDefault()", "Last()",
        "LastOrDefault()", "Single()", "SingleOrDefault()", "ElementAt(1)", "ElementAtOrDefault(2)", "Contains(7)",
        "Min()", "Max()", "Count(q)", "Any(q)", "All(q)", "First(q)", "FirstOrDefault(q)", "Last(q)",
        "LastOrDefault(q)", "Single(q)", "SingleOrDefault(q)", "Aggregate(g)", "Aggregate(1, g)",
        "Aggregate(1, g, f)",
    ];

    private static readonly string[] OverInt = ["Sum()", "Min()", "Max()"];

    private const string Runtime = """
        static class H
        {
            private static readonly System.Text.StringBuilder Log = new();
            private static int left;

            private static void Enter(string name, int x)
            {
                Log.Append(name).Append(x).Append(' ');
                if (--left == 0) throw new InvalidOperationException("boom");
            }

            public static string Show(object? value) => value is System.Collections.IEnumerable items
                ? "[" + string.Join(",", items.Cast<object>()) + "]"
                : value + "";

            public static void Run(
                string name, int skips,
                Func<int[], Func<int, bool>, Func<int, int>, Func<int, bool>, Func<int, int, int>, string> go)
            {
                Func<int, bool> p = x => { Enter("p", x); return x % 5 != 0; };
                Func<int, int> f = x => { Enter("f", x); return x + 1; };
                Func<int, bool> q = x => { Enter("q", x); return x > 6; };
                Func<int, int, int> g = (t, x) => { Enter("g", x); return t * 3 + x; };
                int[] values = [-1, 0, 1, 2];
                var hash = new HashCode();
                for (var mix = 0; mix < Math.Pow(values.Length, Math.Min(skips, 4)); mix++)
                {
                    var c = new int[skips];
                    for (int at = 0, rest = mix; at < skips; at++, rest /= values.Length)
                        c[at] = values[rest % values.Length];
                    foreach (var fail in new[] { 0, 3, 9 })
                    {
                        Log.Clear();
                        left = fail;
                        string outcome;
                        try { outcome = go(c, p, f, q, g); }
                        catch (Exception e) { outcome = e.GetType().Name + (e as ArgumentException)?.ParamName; }
                        var line = string.Join(",", c) + "/" + fail + " " + outcome + " | " + Log;
                        foreach (var letter in line) Total = Total * 31 + letter;
                        if (mix % 17 == 0) Console.WriteLine(name + " " + line);
                    }
                }

                Console.WriteLine(name + " " + Total);
            }

            private static ulong Total;
        }

        """;

    public static int Interceptors => Sites().Sum(site => site.Chain.Length + 1);

    public static string Source()
    {
        var calls = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        var sites = new StringBuilder();
        var index = 0;
        foreach (var (chain, call, list, open) in Sites())
        {
            var name = (open ? "open " : "closed ") + (list ? "list " : "array ") + chain + "." + call;
            calls.Append("H.Run(\"" + name + "\", " + chain.Count(link => link == 'K') + ", (c, p, f, q, g) => M")
                .Append(index + (open ? ".Go<int>(" : ".Go(") + (list ? "new List<int>(a)" : "a"))
                .Append(", c, p, f, q, g" + (open ? ", 7, 1" : string.Empty) + "));\n");
            sites.Append(Site(index++, chain, call, (list, open)));
        }

        const string Items = "int[] a = [3, 1, 4, 10, 5, 9, 2, 6];\n";
        return calls.Insert(calls.ToString().IndexOf("H.Run", StringComparison.Ordinal), Items)
            .Append('\n').Append(Runtime).Append(sites).ToString();
    }

    private static IEnumerable<(string Chain, string Call, bool List, bool Open)> Sites() =>
        from chain in Chains
        from call in Terminals
        from list in new[] { false, true }
        from open in new[] { false, true }
        where !open || !OverInt.Contains(call)
        select (chain, call, list, open);

    private static string Site(int index, string chain, string call, (bool List, bool Open) form)
    {
        var type = form.Open ? "T" : "int";
        var skips = 0;
        var links = string.Concat(chain.Select(link => link switch
        {
            'W' => ".Where(p)",
            'S' => ".Select(f)",
            'K' => ".Skip(c[" + skips++ + "])",
            _ => ".Take(4)",
        }));
        var terminal = form.Open
            ? call.Replace("(7)", "(seven)", StringComparison.Ordinal)
                .Replace("(1, ", "(one, ", StringComparison.Ordinal)
            : call;
        return "static class M" + index + "\n{\n    public static string Go" + (form.Open ? "<T>" : string.Empty) + "("
            + (form.List ? "List<" + type + ">" : type + "[]") + " a, int[] c, Func<" + type + ", bool> p, Func<" + type
            + ", " + type + "> f, Func<" + type + ", bool> q, Func<" + type + ", " + type + ", " + type + "> g"
            + (form.Open ? ", T seven, T one" : string.Empty) + ") =>\n        H.Show(a" + links + "." + terminal
            + ");\n}\n";
    }
}
