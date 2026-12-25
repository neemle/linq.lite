namespace LinqLite.Integration.Tests;

// A consumer that runs each chain twice, as the fluent chain the generator takes and as static calls, which the test
// turns into calls through function pointers, over every source and mishap, and prints the runs that differ.
internal static class SizeOptPrograms
{
    public const string Switched = "size-optimised True";

    // W is a Where, v a Select to int, s a Select to string, K a Skip, T a Take.
    public static readonly string[] Pairs =
        ["W", "v", "s", "WW", "Wv", "Ws", "vW", "vv", "vs", "sW", "sv", "ss"];

    // The third link of a chain decides which selectors Last and ElementAt defer.
    public static readonly string[] Deferring = ["vss", "vsv", "vsW", "vWs", "vWv", "Wss", "Wsv", "WWs"];

    public static readonly string[] Deferred =
        ["Last()", "LastOrDefault()", "ElementAt(n)", "ElementAtOrDefault(n)", "Count()", "First()"];

    // What stands before and behind a Skip or a Take: each class it can read, and each link that can follow it.
    private static readonly string[] Before = ["", "W", "v", "s", "Ws", "vs", "vW", "vWs", "K", "T"];

    private static readonly string[] Behind = ["", "W", "v", "s", "K", "T"];

    // Every run of Skips here may be idle by itself.
    private static readonly string[] Interleaved = ["vKvKvK", "sKsKsK"];

    private static readonly string[] Turning =
    [
        "Count()", "First()", "Any()", "ToArray()", "ToList()", "Contains(@v)", "FirstOrDefault()", "Single()",
        "Count(@p)", "Last(@p)", "Aggregate(0L, @g)",
    ];

    private static readonly string[] OfInt = ["Sum()", "Min()", "Max()"];

    // A is an Append, P a Prepend; a Concat takes c an array, e an empty array, l a list, o a List<T> subclass.
    private static readonly Dictionary<char, string> Wrappers = new()
    {
        ['A'] = "Append(Note.Of(\"A\", 9))",
        ['P'] = "Prepend(Note.Of(\"P\", 9))",
        ['c'] = "Concat(new[] { 7, 8 })",
        ['e'] = "Concat(new int[0])",
        ['l'] = "Concat(new List<int> { 7, 8 })",
        ['o'] = "Concat(Note.Subclass())",
    };

    // R is a Take of a range from the start, F one from the end, M one with both ends the call gives.
    private static readonly Dictionary<char, string> Counting = new()
    {
        ['K'] = "Skip(k)",
        ['T'] = "Take(t)",
        ['R'] = "Take(1..3)",
        ['F'] = "Take(^3..)",
        ['M'] = "Take(k..^t)",
    };

    private static readonly string[] Ranging =
    [
        "R", "F", "M", "WR", "WF", "RW", "FW", "Rv", "Fv", "Rs", "vR", "KR", "RK", "RT", "RR", "WKF", "WFv", "RWv",
    ];

    // a is a Select to an anonymous type: the terminal then names the carrier.
    private static readonly string[] Naming = ["a", "Wa", "va", "sa", "Ka", "Ta", "WKa", "aK", "aT", "WaT", "vaK"];

    // X is an index Where, Y an index Select: a Skip or a Take behind one of them.
    private static readonly string[] Indexes =
        ["XK", "XT", "YK", "YT", "XKv", "YTW", "vXK", "WYT", "KXT", "vKXv", "XKX", "sYK"];

    private static readonly string[] Wrapped = ["A", "P", "c", "e", "l", "o", "AP", "cc", "lP", "Al", "oc"];

    // Links behind a wrapper, which are the same classes in both modes, and links before one.
    private static readonly string[] Over =
    [
        "AW", "Pv", "cs", "AWv", "Pvs", "lWK", "cvT", "AK", "PT", "ePW", "oWv", "WA", "vP", "sc", "WvAW", "vvc",
        "Wlv", "vePW", "Avv", "PvK",
    ];

    private static readonly string[] Whole =
    [
        "Count()", "Any()", "First()", "FirstOrDefault()", "Last()", "LastOrDefault()", "Single()", "SingleOrDefault()",
        "ElementAt(n)", "ElementAtOrDefault(n)", "Contains(@v)", "ToArray()", "ToList()", "Count(@p)", "Any(@p)",
        "All(@p)", "First(@p)", "FirstOrDefault(@p)", "Last(@p)", "LastOrDefault(@p)", "Single(@p)",
        "SingleOrDefault(@p)", "Aggregate(@f)", "Aggregate(0L, @g)", "Aggregate(0L, @g, sum => sum + 1)",
    ];

    private const string Support = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine("size-optimised " + (AppContext.TryGetSwitch(
            "System.Linq.Enumerable.IsSizeOptimized", out var on) && on));
        Chains.Run();
        Console.WriteLine("runs " + (Note.Runs > 0) + ", differences " + Note.Differences);

        static class Note
        {
            private static readonly List<string> Trace = [];
            private static int calls;
            private static int raiseAt;
            private static int changeAt;
            private static Action? change;

            public static int Runs;
            public static int Differences;

            public static T Of<T>(string name, T value)
            {
                Trace.Add(name + "(" + value + ")");
                calls++;
                if (calls == raiseAt) throw new FormatException();
                if (calls == changeAt) change?.Invoke();
                return value;
            }

            public static void OverArray(string id, int count, Func<int[], int, int, int, object?> fluent,
                Func<int[], int, int, int, object?> written)
            {
                foreach (var length in new[] { 0, 1, 5 })
                    foreach (var raise in new[] { 0, 1, 2, 5 })
                        foreach (var (n, k, t) in Numbers(count))
                        {
                            Compare(id + " array " + length, raise, 0, (n, k, t),
                                () => fluent(Items(length), n, k, t), () => written(Items(length), n, k, t));
                        }
            }

            public static void OverList(string id, int count, Func<List<int>, int, int, int, object?> fluent,
                Func<List<int>, int, int, int, object?> written)
            {
                foreach (var source in new[] { "empty", "one", "five", "grown", "cut", "subclass" })
                    foreach (var (raise, changed) in new[] { (0, 0), (2, 0), (0, 1), (0, 2), (0, 4) })
                        foreach (var (n, k, t) in Numbers(count))
                        {
                            Compare(id + " list " + source, raise, changed, (n, k, t),
                                () => fluent(Listed(source), n, k, t), () => written(Listed(source), n, k, t));
                        }
            }

            public static List<int> Subclass() => new Odd();

            private static (int, int, int)[] Numbers(int count) => count == 0
                ? [(0, 0, 0), (2, 0, 0), (9, 0, 0), (-1, 0, 0)]
                : [(0, 1, 3), (1, 0, 2), (0, 2, 1), (1, -1, 9), (0, 7, 0), (2, 1, int.MaxValue), (0, int.MaxValue, 2)];

            private static int[] Items(int length) => [.. Enumerable.Range(1, length)];

            private static List<int> Listed(string source)
            {
                List<int> list = source switch
                {
                    "empty" => [],
                    "one" => [1],
                    "subclass" => new Odd(),
                    _ => [1, 2, 3, 4, 5],
                };
                change = source switch
                {
                    "grown" => () => list.Add(9),
                    "cut" => () => list.RemoveAt(0),
                    _ => null,
                };
                return list;
            }

            private static void Compare(string id, int raise, int changed, (int, int, int) numbers,
                Func<object?> fluent, Func<object?> written)
            {
                var (one, other) = (Once(raise, changed, fluent), Once(raise, changed, written));
                Runs++;
                if (one == other) return;
                if (++Differences <= 40)
                {
                    Console.WriteLine(id + " raise " + raise + " change " + changed + " " + numbers
                        + "\n  generated " + one + "\n  library   " + other);
                }
            }

            private static string Once(int raise, int changed, Func<object?> chain)
            {
                (calls, raiseAt, changeAt) = (0, raise, changed);
                Trace.Clear();
                string result;
                try { result = Text(chain()); }
                catch (Exception raised)
                {
                    result = raised.GetType().Name + " " + (raised as ArgumentException)?.ParamName;
                }

                return result + " after " + string.Join(" ", Trace);
            }

            private static string Text(object? value) => value is IEnumerable items and not string
                ? value.GetType().Name + Room(value) + " " + string.Join(",", items.Cast<object?>())
                : value?.ToString() ?? "null";

            private static string Room(object value) =>
                value.GetType().GetProperty("Capacity") is { } room ? " of " + room.GetValue(value) : string.Empty;

            private sealed class Odd : List<int>, IEnumerable<int>, IList<int>
            {
                public Odd() : base([1, 2, 3]) { }

                IEnumerator<int> IEnumerable<int>.GetEnumerator()
                {
                    yield return 10;
                    yield return 20;
                }

                int IList<int>.this[int index] { get => base[index] * 100; set => base[index] = value; }
            }
        }
        """;

    // The covering rows: every terminal behind each pair of links, the deferring ones behind the longer chains.
    public static string Closed() => Source(
    [
        .. Pairs.SelectMany(chain => Ends(chain).Select(end => (chain, end))),
        .. Deferring.SelectMany(chain => Deferred.Select(end => (chain, end))),
    ]);

    // Every head has Last and ElementAt, which tell the forms apart, and two more terminals in turn.
    public static string Counted()
    {
        var heads =
            from before in Before
            from count in new[] { "K", "T" }
            from behind in Behind
            select before + count + behind;
        var turned = heads.SelectMany((chain, at) => new[]
        {
            (chain, "Last()"), (chain, "ElementAt(n)"), (chain, Turning[2 * at % Turning.Length]),
            (chain, Turning[((2 * at) + 1) % Turning.Length]),
        });
        return Source([.. turned, .. Interleaved.SelectMany(chain => Deferred.Select(end => (chain, end)))]);
    }

    // The item of an Append or a Prepend is a noted call, which may change the list before the link reads it.
    public static string Wrapping() =>
        Source([.. Wrapped.SelectMany(chain => Ends(string.Empty).Select(end => (chain, end)))]);

    public static string Ranged() =>
        Source([.. Ranging.SelectMany(chain => Ends(chain).Select(end => (chain, end)))]);

    public static string Named() => Source(
        [.. Naming.SelectMany(chain => Whole.Where(end => !end.Contains('@')).Select(end => (chain, end)))]);

    public static string Indexed() =>
        Source([.. Indexes.SelectMany(chain => Ends(chain).Select(end => (chain, end)))]);

    public static string LinksBehindWrappers() =>
        Source([.. Over.SelectMany(chain => Ends(chain).Select(end => (chain, end)))]);

    // Over a generated root a count behind a Where or a Select: where it moves the bounds and where it is kept.
    private static readonly string[] Behinds =
    [
        "vK", "vT", "sK", "sT", "WK", "WT", "vKv", "sKs", "vsK", "WsK", "KvK", "sTK", "vsTK", "vKK", "vKT", "sKTv",
        "sKWs",
    ];

    private static readonly string[] Kept =
        ["Count()", "Any()", "First()", "Last()", "ElementAt(n)", "ElementAtOrDefault(n)", "ToArray()", "ToList()"];

    public static string GeneratedCounted(string root) => Source(
        [.. Behinds.SelectMany(chain => Kept.Select(end => (chain, end)))], [("OverArray", "int[]")], root);

    // A wrapper over a generated root or over links that are one class in both libraries, and a generated operand.
    private static readonly string[] Parts =
    [
        "Append(Note.Of(\"A\", 9))", "Prepend(Note.Of(\"P\", 9))", "Concat(new[] { 7, 8 })", "Concat(new int[0])",
        "Concat(Enumerable.Range(5, n < 0 ? 0 : 2))", "Concat(Enumerable.Repeat(4, k < 0 ? 0 : 2))",
        "Where(x => Note.Of(\"w\", x) % 4 != 0).Append(9).Where(x => Note.Of(\"v\", x) > 0)",
        "Append(9).Concat(source).Prepend(0)", "Skip(k).Concat(source)",
        "Where(x => Note.Of(\"w\", x) % 4 != 0).Concat(new List<int> { 7 })",
    ];

    private static readonly string[] Sequential =
    [
        "Count()", "Sum()", "Last()", "ElementAt(n)", "Any()", "First()", "FirstOrDefault()", "Contains(3)",
        "ToArray()", "ToList()",
    ];

    // The list shows its Capacity, which tells a list grown by Add from one made to its count.
    public static string EnumeratedParts(string root)
    {
        var calls = new List<string>();
        var methods = new List<string>();
        foreach (var (part, end) in Parts.SelectMany(part => Sequential.Select(end => (part, end))))
        {
            var name = "C" + calls.Count;
            var parameters = "(int[] source, int n, int k, int t) => ";
            var shown = end == "ToList()" ? "Shown(" : "(object?)(";
            var made = root;
            foreach (var call in Split(part))
            {
                made = Called(made, call);
            }

            calls.Add("        Note.OverArray(\"w" + calls.Count + " " + end.Split('(')[0] + "\", 1, " + name
                + "_fluent, " + name + "_static);");
            methods.Add("    private static object? " + name + "_fluent" + parameters + shown + root + "." + part + "."
                + end + ");");
            methods.Add("    private static object? " + name + "_static" + parameters + shown + Called(made, end)
                + ");");
        }

        return Support + "\n\nstatic class Chains\n{\n    public static void Run()\n    {\n"
            + string.Join("\n", calls) + "\n    }\n\n" + string.Join("\n\n", methods) + "\n\n"
            + "    private static object Shown(List<int> list) =>\n"
            + "        list.Capacity + \":\" + string.Join(\",\", list);\n}\n";
    }

    // The links of a chain written as one text, each from its name to the dot before the next one.
    private static IEnumerable<string> Split(string part)
    {
        var (depth, from) = (0, 0);
        for (var at = 0; at < part.Length; at++)
        {
            depth += part[at] == '(' ? 1 : part[at] == ')' ? -1 : 0;
            if (depth == 0 && part[at] == '.')
            {
                yield return part[from..at];
                from = at + 1;
            }
        }

        yield return part[from..];
    }

    // A generated root takes its count from the array of the run; Skip and Take move its bounds before any lambda.
    public static string Generated(string root)
    {
        string[] moved = ["", "K", "T", "KW", "Tv"];
        var rows =
            from chain in Pairs.Concat(moved)
            from end in Ends(chain)
            select (chain, end);
        return Source([.. rows], [("OverArray", "int[]")], root);
    }

    public static IEnumerable<string> Ends(string chain) =>
        IsNumber(chain, chain.Length) ? Whole.Concat(OfInt) : Whole;

    public static string Source(IReadOnlyList<(string Chain, string End)> rows) =>
        Source(rows, [("OverArray", "int[]"), ("OverList", "List<int>")], "source");

    private static string Source(
        IReadOnlyList<(string Chain, string End)> rows,
        (string Root, string Type)[] roots,
        string from)
    {
        var calls = new List<string>();
        var methods = new List<string>();
        foreach (var (root, type) in roots)
        {
            foreach (var (chain, end) in rows)
            {
                var name = "C" + calls.Count;
                var parameters = "(" + type + " source, int n, int k, int t) => ";
                var counted = chain.Count(letter => letter is 'K' or 'T' or 'M');
                calls.Add("        Note." + root + "(\"" + chain + "." + end.Split('(')[0] + "\", " + counted + ", "
                    + name + "_fluent, " + name + "_static);");
                methods.Add(
                    "    private static object? " + name + "_fluent" + parameters + Fluent(from, chain, end) + ";");
                methods.Add(
                    "    private static object? " + name + "_static" + parameters + Static(from, chain, end) + ";");
            }
        }

        return Support + "\n\nstatic class Chains\n{\n    public static void Run()\n    {\n"
            + string.Join("\n", calls) + "\n    }\n\n" + string.Join("\n\n", methods) + "\n}\n";
    }

    // The call of a link or a terminal, as a member of the source or as a static call over it.
    public static string Called(string source, string call)
    {
        var open = call.IndexOf('(');
        var rest = call[(open + 1)..];
        return "Enumerable." + call[..open] + "(" + source + (rest == ")" ? string.Empty : ", ") + rest;
    }

    private static string Fluent(string from, string chain, string end) =>
        from + string.Concat(chain.Select((letter, at) => "." + Link(letter, chain, at))) + "." + End(chain, end);

    private static string Static(string from, string chain, string end)
    {
        var made = from;
        for (var at = 0; at < chain.Length; at++)
        {
            made = Called(made, Link(chain[at], chain, at));
        }

        return Called(made, End(chain, end));
    }

    public static string Link(char letter, string chain, int at) => Counting.GetValueOrDefault(letter)
        ?? Wrapper(letter, IsNumber(chain, at))
        ?? Lambda(letter, IsNumber(chain, at), "Note.Of(\"" + letter + at + "\", x)");

    // Behind a Select to a string the array a Concat takes holds strings.
    private static string? Wrapper(char letter, bool number) => !number && letter == 'c'
        ? "Concat(new[] { \"7\", \"8\" })"
        : Wrappers.GetValueOrDefault(letter);

    private static string Lambda(char letter, bool number, string seen) => letter switch
    {
        'W' => "Where(x => " + seen + (number ? " % 4 != 0)" : ".Length != 4)"),
        'v' => "Select(x => " + seen + (number ? " + 1)" : ".Length)"),
        's' => "Select(x => " + seen + " + \"-\")",
        'a' => "Select(x => new { Id = " + seen + " })",
        _ => Indexing(letter, seen, number),
    };

    private static string Indexing(char letter, string seen, bool number) => letter == 'X'
        ? "Where((x, i) => " + seen + (number ? " % 4 != i)" : ".Length != i)")
        : "Select((x, i) => " + seen + (number ? " + i)" : ".Length + i)");

    public static string End(string chain, string end)
    {
        var number = IsNumber(chain, chain.Length);
        return end
            .Replace("@v", number ? "3" : "\"3-\"")
            .Replace("@p", "x => Note.Of(\"p\", x)" + (number ? " % 2 == 1" : ".Length == 2"))
            .Replace("@f", "(sum, x) => sum + Note.Of(\"f\", x)")
            .Replace("@g", "(sum, x) => sum + Note.Of(\"g\", x)" + (number ? string.Empty : ".Length"));
    }

    private static bool IsNumber(string chain, int at)
    {
        var last = chain[..at].LastIndexOfAny(['v', 's', 'Y']);
        return last < 0 || chain[last] != 's';
    }
}
