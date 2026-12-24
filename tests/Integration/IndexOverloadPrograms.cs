using System.Text;

namespace LinqLite.Integration.Tests;

// One site per chain, terminal and root: Where (W), Select (S), index forms (X, Y), Skip (K),
// Take (T), Append (A), Prepend (P), Concat with an array (C) and with a list (D).
internal static class IndexOverloadPrograms
{
    public static readonly string[] Chains =
        [
            .. IndexChains.Of("WSXYKTAPCD", 2),
            "YWS", "XWY", "SXW", "WYW", "XWK", "YWT", "YSS", "WYS", "YSW", "XSY", "SKX", "WTY", "WKSX", "KYSW",
            "KXAY", "AXWT", "CXWK", "DXWT", "XPYWK", "KYK", "TYT", "SKYSKS", "XTKYK", "XSK", "YST", "XKS", "XKW",
            "YTK", "YKSK", "XSKSK", "XSTW", "WYK",
        ];

    private static readonly (string Call, string Slots)[] Terminals =
    [
        ("Count()", ""), ("Sum()", ""), ("ToList()", ""), ("Count(@P)", "6"), ("Any(@P)", "6"), ("All(@P)", "6"),
        ("Any()", ""), ("First()", ""), ("FirstOrDefault()", ""), ("Last()", ""), ("LastOrDefault()", ""),
        ("First(@P)", "6"), ("FirstOrDefault(@P)", "6"), ("Last(@P)", "6"), ("LastOrDefault(@P)", "6"),
        ("Single()", ""), ("SingleOrDefault()", ""), ("Single(@P)", "6"), ("SingleOrDefault(@P)", "6"),
        ("ElementAt(2)", ""), ("ElementAtOrDefault(9)", ""), ("Contains(5)", ""), ("ToArray()", ""), ("Min()", ""),
        ("Max()", ""), ("Aggregate(@F)", "7"), ("Aggregate(100, @F)", "7"), ("Aggregate(100, @F, @R)", "78"),
    ];

    private const string Runtime = """
        static class H
        {
            private static readonly System.Text.StringBuilder Log = new();
            private static readonly int[] Calls = new int[9];
            private static int fails = -1;
            private static int hooked = -1;
            private static Action? hook;

            private static void Enter(int link, int x, int i)
            {
                Log.Append(link).Append(':').Append(x).Append('@').Append(i).Append(' ');
                Calls[link]++;
                if (link == fails && Calls[link] == 2) throw new InvalidOperationException();
                if (link == hooked && Calls[link] == 1) hook!();
            }

            private static Func<int, bool> W(int link) => x => { Enter(link, x, -1); return x % 2 != 0 || x > 4; };

            private static Func<int, int> S(int link) => x => { Enter(link, x, -1); return x + 1; };

            private static Func<int, int, bool> X(int link) =>
                (x, i) => { Enter(link, x, i); return (x + i) % 3 != 0; };

            private static Func<int, int, int> Y(int link) => (x, i) => { Enter(link, x, i); return x + 2 * i; };

            private static Delegate?[] Build(string ops)
            {
                var d = new Delegate?[9];
                for (var link = 0; link < ops.Length; link++)
                {
                    d[link] = ops[link] switch
                    {
                        'W' => W(link), 'S' => S(link), 'X' => X(link), 'Y' => Y(link), _ => null,
                    };
                }

                d[6] = new Func<int, bool>(x => { Enter(6, x, -1); return x > 3; });
                d[7] = new Func<int, int, int>((t, x) => { Enter(7, x, -1); return t * 31 + x; });
                d[8] = new Func<int, int>(t => { Enter(8, t, -1); return t - 1; });
                return d;
            }

            public static string Show(int value) => value.ToString();

            public static string Show(bool value) => value ? "true" : "false";

            public static string Show(List<int> value) => "[" + string.Join(",", value) + "]/" + value.Capacity;

            public static string Show(int[] value) => "[" + string.Join(",", value) + "]";

            private static readonly int[]?[] Sources =
            [
                null, new int[0], new[] { 3 }, new[] { 0, 0, 0 },
                new[] { 6, 2, 8, 3, 1, 9, 4, 7, 5, 0, 11, 13, 12, 10, 15, 14, 16 }, new[] { 3, 1, 4, 1, 5, 9, 2, 6 },
            ];

            public static void Array(string name, string ops, string slots, Func<int[], Delegate?[], string> go) =>
                Every(name, ops, slots, go, v => v is null ? null! : (int[])v.Clone(), a => a[a.Length - 1] = 40);

            public static void List(string name, string ops, string slots, Func<List<int>, Delegate?[], string> go) =>
                Every(name, ops, slots, go, v => v is null ? null! : new List<int>(v), l => l.Add(40));

            private static void Every<TSource>(
                string name, string ops, string slots, Func<TSource, Delegate?[], string> go,
                Func<int[]?, TSource> make, Action<TSource> change) where TSource : IEnumerable<int>
            {
                for (var source = 0; source < Sources.Length; source++)
                    Once(name + " s" + source, ops, go, make(Sources[source]), -1);
                var many = Sources[^1];
                for (var link = 0; link < ops.Length; link++)
                {
                    if (ops[link] is not ('W' or 'S' or 'X' or 'Y')) continue;
                    Once(name + " null" + link, ops, go, make(many), link);
                    fails = link;
                    Once(name + " throw" + link, ops, go, make(many), -1);
                    var changed = make(many);
                    hooked = link;
                    hook = () => change(changed);
                    Once(name + " change" + link, ops, go, changed, -1);
                    hooked = link;
                    hook = () => Log.Append("in=" + go(make(many), Build(ops)) + " ");
                    Once(name + " again" + link, ops, go, make(many), -1);
                }

                foreach (var slot in slots)
                {
                    Once(name + " null" + slot, ops, go, make(many), slot - '0');
                    fails = slot - '0';
                    Once(name + " throw" + slot, ops, go, make(many), -1);
                }
            }

            private static void Once<TSource>(
                string name, string ops, Func<TSource, Delegate?[], string> go, TSource source, int nulled)
                where TSource : IEnumerable<int>
            {
                var d = Build(ops);
                if (nulled >= 0) d[nulled] = null;
                Log.Clear();
                System.Array.Clear(Calls);
                string outcome;
                try { outcome = go(source, d); }
                catch (Exception e) { outcome = e.GetType().Name + (e as ArgumentException)?.ParamName; }
                var after = source is null ? "" : string.Join(",", source);
                Console.WriteLine(name + " " + outcome + " | " + Log + "| " + after);
                fails = -1;
                hooked = -1;
            }
        }

        """;

    public static int Interceptors => 2 * Chains.Sum(chain => Answered(chain).Count() * (chain.Length + 1));

    // A chain that ends with an added item or operand answers Count, Sum and ToList.
    private static IEnumerable<(string Call, string Slots)> Answered(string chain) =>
        "APCD".Contains(chain[^1]) ? Terminals.Take(3) : Terminals;

    public static string Source()
    {
        var calls = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        var sites = new StringBuilder();
        var index = 0;
        foreach (var overList in new[] { false, true })
        {
            foreach (var chain in Chains)
            {
                foreach (var (call, slots) in Answered(chain))
                {
                    var name = (overList ? "list." : "array.") + chain + "." + call;
                    calls.Append(overList ? "H.List(\"" : "H.Array(\"").Append(name).Append("\", \"").Append(chain)
                        .Append("\", \"").Append(slots).Append("\", M").Append(index).Append(".Go);\n");
                    sites.Append(Site(index++, overList, chain, call));
                }
            }
        }

        return calls.Append('\n').Append(Runtime).Append(sites).ToString();
    }

    private static string Site(int index, bool overList, string chain, string call)
    {
        var links = string.Concat(chain.Select(Link));
        var terminal = call.Replace("@P", "(Func<int, bool>)d[6]!", StringComparison.Ordinal)
            .Replace("@F", "(Func<int, int, int>)d[7]!", StringComparison.Ordinal)
            .Replace("@R", "(Func<int, int>)d[8]!", StringComparison.Ordinal);
        return "static class M" + index + "\n{\n    public static string Go(" + (overList ? "List<int>" : "int[]")
            + " a, Delegate?[] d) =>\n        H.Show(a" + links + "." + terminal + ");\n}\n";
    }

    private static string Link(char letter, int link) => letter switch
    {
        'W' => ".Where((Func<int, bool>)d[" + link + "]!)",
        'S' => ".Select((Func<int, int>)d[" + link + "]!)",
        'X' => ".Where((Func<int, int, bool>)d[" + link + "]!)",
        'Y' => ".Select((Func<int, int, int>)d[" + link + "]!)",
        'K' => ".Skip(1)",
        'A' => ".Append(7)",
        'P' => ".Prepend(7)",
        'C' => ".Concat(new[] { 7, 8 })",
        'D' => ".Concat(new List<int> { 7, 8 })",
        _ => ".Take(3)",
    };
}
