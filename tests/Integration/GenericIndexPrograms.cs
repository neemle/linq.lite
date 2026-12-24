using System.Text;

namespace LinqLite.Integration.Tests;

// One generic site per chain, terminal and root: Where (W), Select (S) their index forms (X, Y), Skip (K), Take (T),
// Append (A), Prepend (P), Concat with an array (C) and with a list (D); small letters work on int.
internal static class GenericIndexPrograms
{
    private static readonly string[] Chains =
        [
            .. IndexChains.Of("WSXYKTAPCD", 2),
            "XWS", "XWXW", "SXW", "SXWS", "SXWSX", "YWS", "XWY", "SXS", "SXY", "SYW", "YWY", "SYWS", "YSXS", "WSYWYS",
            "SKX", "WTY", "SYWT", "SKY", "STXS", "KSTY", "WKSY", "SWKTXS", "SKWTY", "YWKSY",
            "YAY", "XAYAX", "AYW", "CXS", "SXA", "KYAX", "YAXS", "DYX", "SYPX", "YCY", "SYDY", "AXY", "WYCXS",
            "WYDXWY", "XSK", "XKS", "YKS", "YTW", "SXK",
        ];

    private static readonly string[] IntChains =
        [
            "y", "yw", "yx", "Xy", "SXWs", "XWsx", "Sy", "Yyw", "SXs", "ya", "Syax", "yax", "ycx", "ydxw", "Ayd",
        ];

    private static readonly (string Call, string Slots)[] Terminals =
    [
        ("Count()", ""), ("Count(@P)", "6"), ("Any()", ""), ("Any(@P)", "6"), ("All(@P)", "6"), ("First()", ""),
        ("First(@P)", "6"), ("FirstOrDefault()", ""), ("Last()", ""), ("LastOrDefault(@P)", "6"), ("Single()", ""),
        ("Single(@P)", "6"), ("ElementAt(2)", ""), ("ElementAtOrDefault(9)", ""), ("Contains(v)", ""),
        ("ToList()", ""), ("ToArray()", ""), ("Aggregate(@F)", "7"), ("Aggregate(v, @F)", "7"),
        ("Aggregate(100, @G)", "8"),
        ("Aggregate(100, @G, @R)", "89"),
    ];

    private static readonly Dictionary<char, string> Fixed = new()
    {
        ['K'] = ".Skip(1)",
        ['T'] = ".Take(3)",
        ['A'] = ".Append(v)",
        ['P'] = ".Prepend(v)",
        ['C'] = ".Concat(new T[] { v, v })",
        ['D'] = ".Concat(new List<T> { v, v })",
        ['a'] = ".Append(5)",
        ['c'] = ".Concat(new[] { 5, 8 })",
        ['d'] = ".Concat(new List<int> { 5, 8 })",
    };

    private static readonly (string Call, string Slots)[] IntTerminals =
        [("Sum()", ""), ("Min()", ""), ("Max()", ""), ("Count()", ""), ("ToList()", "")];

    private const string Runtime = """
        static class H
        {
            private static readonly System.Text.StringBuilder Log = new();
            private static readonly int[] Calls = new int[10];
            private static int fails = -1;
            private static int hooked = -1;
            private static Action? hook;

            public static string One<T>(T value) => value?.ToString() ?? "none";

            public static string Many<T>(List<T> value) => "[" + string.Join(",", value) + "]/" + value.Capacity;

            public static string Many<T>(T[] value) => "[" + string.Join(",", value) + "]";

            private static void Enter(int link, int x, int i)
            {
                Log.Append(link).Append(':').Append(x).Append('@').Append(i).Append(' ');
                Calls[link]++;
                if (link == fails && Calls[link] == 2) throw new InvalidOperationException();
                if (link == hooked && Calls[link] == 1) hook!();
            }

            private static Delegate?[] Build<T>(string ops, Func<int, T> make, Func<T, int> key)
            {
                var d = new Delegate?[10];
                for (var link = 0; link < ops.Length; link++)
                {
                    var at = link;
                    d[link] = ops[link] switch
                    {
                        'W' => new Func<T, bool>(x => { Enter(at, key(x), -1); return key(x) % 2 != 0; }),
                        'S' => new Func<T, T>(x => { Enter(at, key(x), -1); return make(key(x) + 1); }),
                        's' => new Func<T, int>(x => { Enter(at, key(x), -1); return key(x) + 1; }),
                        'X' => new Func<T, int, bool>(
                            (x, i) => { Enter(at, key(x), i); return (key(x) + i) % 3 != 0; }),
                        'Y' => new Func<T, int, T>((x, i) => { Enter(at, key(x), i); return make(key(x) + 2 * i); }),
                        'y' => new Func<T, int, int>((x, i) => { Enter(at, key(x), i); return key(x) + 2 * i; }),
                        'K' or 'T' or 'A' or 'P' or 'C' or 'D' or 'a' or 'c' or 'd' => null,
                        'w' => new Func<int, bool>(x => { Enter(at, x, -1); return x > 3; }),
                        _ => new Func<int, int, bool>((x, i) => { Enter(at, x, i); return (x + i) % 3 != 0; }),
                    };
                }

                d[6] = new Func<T, bool>(x => { Enter(6, key(x), -1); return key(x) > 3; });
                d[7] = new Func<T, T, T>((t, x) => { Enter(7, key(x), -1); return make(key(t) * 31 + key(x)); });
                d[8] = new Func<int, T, int>((t, x) => { Enter(8, key(x), -1); return t * 31 + key(x); });
                d[9] = new Func<int, int>(t => { Enter(9, t, -1); return t - 1; });
                return d;
            }

            private static readonly int[]?[] Sources =
            [
                null, new int[0], new[] { 3 }, new[] { 0, 0, 0 },
                new[] { 6, 2, 8, 3, 1, 9, 4, 7, 5, 0, 11, 13, 12, 10, 15, 14, 16 }, new[] { 3, 1, 4, 1, 5, 9, 2, 6 },
            ];

            public static void Array<T>(
                string name, string ops, string slots, Func<T[]?, Delegate?[], T, string> go,
                Func<int, T> make, Func<T, int> key) =>
                Every(name, ops, slots, go, v => v is null ? null : System.Array.ConvertAll(v, x => make(x)),
                    a => a![a.Length - 1] = make(40), make, key);

            public static void List<T>(
                string name, string ops, string slots, Func<List<T>?, Delegate?[], T, string> go,
                Func<int, T> make, Func<T, int> key) =>
                Every(name, ops, slots, go,
                    v => v is null ? null : new List<T>(System.Array.ConvertAll(v, x => make(x))),
                    l => l!.Add(make(40)), make, key);

            private static void Every<TSource, T>(
                string name, string ops, string slots, Func<TSource?, Delegate?[], T, string> go,
                Func<int[]?, TSource?> source, Action<TSource?> change, Func<int, T> make, Func<T, int> key)
                where TSource : class, IEnumerable<T>
            {
                name += " " + typeof(T).Name;
                void Once(string label, TSource? items, int nulled)
                {
                    var d = Build(ops, make, key);
                    if (nulled >= 0) d[nulled] = null;
                    Log.Clear();
                    System.Array.Clear(Calls);
                    string outcome;
                    try { outcome = go(items, d, make(5)); }
                    catch (Exception e) { outcome = e.GetType().Name + (e as ArgumentException)?.ParamName; }
                    var after = items is null ? "" : string.Join(",", items);
                    Console.WriteLine(name + label + " " + outcome + " | " + Log + "| " + after);
                    fails = -1;
                    hooked = -1;
                }

                for (var at = 0; at < Sources.Length; at++)
                    Once(" s" + at, source(Sources[at]), -1);
                var many = Sources[^1];
                for (var link = 0; link < ops.Length; link++)
                {
                    if ("KTAPCDacd".Contains(ops[link])) continue;
                    Once(" null" + link, source(many), link);
                    fails = link;
                    Once(" throw" + link, source(many), -1);
                    var changed = source(many);
                    hooked = link;
                    hook = () => change(changed);
                    Once(" change" + link, changed, -1);
                    hooked = link;
                    hook = () => Log.Append("in=" + go(source(many), Build(ops, make, key), make(5)) + " ");
                    Once(" again" + link, source(many), -1);
                }

                foreach (var slot in slots)
                {
                    Once(" null" + slot, source(many), slot - '0');
                    fails = slot - '0';
                    Once(" throw" + slot, source(many), -1);
                }
            }
        }

        """;

    public static int Interceptors =>
        2 * Sites().Sum(site => site.Chain.Length + 1);

    // A chain that ends with an added item or operand answers Count, Sum and ToList.
    private static bool Answered(string chain, string call) =>
        !"APCDacd".Contains(chain[^1]) || call is "Count()" or "Sum()" or "ToList()";

    public static string Source()
    {
        var calls = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        var sites = new StringBuilder();
        var all =
            from overList in new[] { false, true }
            from entry in Sites()
            select (overList, entry.Chain, entry.Call, entry.Slots);
        var index = 0;
        foreach (var (overList, chain, call, slots) in all)
        {
            var name = (overList ? "list." : "array.") + chain + "." + call;
            calls.Append(Run(index, overList, name, chain, slots, "int", "n => n, x => x"))
                .Append(Run(index, overList, name, chain, slots, "string", "n => n.ToString(), x => int.Parse(x)"));
            sites.Append(Site(index++, overList, chain, call));
        }

        return calls.Append('\n').Append(Runtime).Append(sites).ToString();
    }

    private static IEnumerable<(string Chain, string Call, string Slots)> Sites() =>
        (from chain in Chains
         from terminal in Terminals
         where Answered(chain, terminal.Call)
         select (chain, terminal.Call, terminal.Slots))
        .Concat(
            from chain in IntChains
            from terminal in IntTerminals
            where Answered(chain, terminal.Call)
            select (chain, terminal.Call, terminal.Slots));

    private static string Run(
        int index, bool overList, string name, string chain, string slots, string type, string element)
    {
        var go = index % 2 == 0 ? "M" + index + ".Go<" + type + ">" : "M" + index + "<" + type + ">.Go";
        return (overList ? "H.List<" : "H.Array<") + type + ">(\"" + name + "\", \"" + chain + "\", \"" + slots
            + "\", " + go + ", " + element + ");\n";
    }

    private static string Site(int index, bool overList, string chain, string call)
    {
        var links = string.Concat(chain.Select(Link));
        var terminal = call.Replace("@P", "(Func<T, bool>)d[6]!", StringComparison.Ordinal)
            .Replace("@F", "(Func<T, T, T>)d[7]!", StringComparison.Ordinal)
            .Replace("@G", "(Func<int, T, int>)d[8]!", StringComparison.Ordinal)
            .Replace("@R", "(Func<int, int>)d[9]!", StringComparison.Ordinal);
        var shown = call.StartsWith("To", StringComparison.Ordinal) ? "H.Many(" : "H.One(";
        var (type, method) = index % 2 == 0 ? (string.Empty, "<T>") : ("<T>", string.Empty);
        return "static class M" + index + type + "\n{\n    public static string Go" + method + "("
            + (overList ? "List<T>?" : "T[]?") + " a, Delegate?[] d, T v) =>\n        " + shown + "a!" + links + "."
            + terminal + ");\n}\n";
    }

    private static string Link(char letter, int link) =>
        letter == 'K' ? ".Skip(1)" : letter == 'T' ? ".Take(3)" : Delegated(letter, link);

    private static string Delegated(char letter, int link)
    {
        if (Fixed.TryGetValue(letter, out var written))
        {
            return written;
        }

        var (method, types) = letter switch
        {
            'W' => ("Where", "T, bool"),
            'S' => ("Select", "T, T"),
            's' => ("Select", "T, int"),
            'X' => ("Where", "T, int, bool"),
            'Y' => ("Select", "T, int, T"),
            'y' => ("Select", "T, int, int"),
            'w' => ("Where", "int, bool"),
            _ => ("Where", "int, int, bool"),
        };
        return "." + method + "((Func<" + types + ">)d[" + link + "]!)";
    }
}
