namespace LinqLite.Integration.Tests;

// Generic methods whose Selects change between two open types, called with each kind of type argument in each place.
internal static class SizeOptOpenPrograms
{
    // o is a Select to the other open type, W a Where, K a Skip, T a Take.
    public static readonly string[] Chains = ["o", "oo", "ooo", "oooo", "Wo", "Woo", "oW", "oWo", "oWoo", "WW"];

    public static readonly string[] Counted =
        ["Ko", "Koo", "oK", "oKo", "ooK", "oT", "oTo", "KoT", "oToK", "WoKo", "WToK", "KoW", "oTWo"];

    private static readonly string[] Ends =
    [
        "Count()", "Any()", "First()", "Last()", "LastOrDefault()", "ElementAt(n)", "ElementAtOrDefault(n)", "ToList()",
    ];

    private const string Support = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        Console.WriteLine("size-optimised " + (AppContext.TryGetSwitch(
            "System.Linq.Enumerable.IsSizeOptimized", out var on) && on));
        foreach (var raise in new[] { 0, 2, 5 })
            foreach (var change in new[] { 0, 1, 3 })
                foreach (var (n, k, t) in new[] { (0, 1, 3), (1, 0, 9), (2, -1, 2), (0, 9, 1), (4, 2, int.MaxValue) })
                {
                    Note.At = (raise, change, n, k, t);
                    @RUNS@
                }

        Console.WriteLine("runs " + (Note.Runs > 0) + ", differences " + Note.Differences);

        delegate object? Chain<S>(S source, int n, int k, int t);

        static class Note
        {
            private static readonly List<string> Trace = [];
            private static int calls;
            private static Action? changing;

            public static (int Raise, int Change, int N, int K, int T) At;
            public static int Runs;
            public static int Differences;

            public static T Of<T>(string name, T value)
            {
                Trace.Add(name + "(" + value + ")");
                calls++;
                if (calls == At.Raise) throw new FormatException();
                if (calls == At.Change) changing?.Invoke();
                return value;
            }

            public static void Compare<S>(string id, Func<S> source, Action<S>? change,
                Chain<S> fluent, Chain<S> written)
            {
                var (one, other) = (Once(source(), change, fluent), Once(source(), change, written));
                Runs++;
                if (one == other) return;
                if (++Differences <= 40)
                {
                    Console.WriteLine(id + " " + At + "\n  generated " + one + "\n  library   " + other);
                }
            }

            private static string Once<S>(S source, Action<S>? change, Chain<S> chain)
            {
                calls = 0;
                changing = change is null ? null : () => change(source);
                Trace.Clear();
                string result;
                try
                {
                    result = chain(source, At.N, At.K, At.T) switch
                    {
                        string text => text,
                        IEnumerable items => string.Join(",", items.Cast<object?>()),
                        var value => value?.ToString() ?? "null",
                    };
                }
                catch (Exception raised)
                {
                    result = raised.GetType().Name + " " + (raised as ArgumentException)?.ParamName;
                }

                return result + " after " + string.Join(" ", Trace);
            }
        }
        """;

    private const string Runs = """
        Chains<int, string>.Run([1, 2, 3, 4, 5], x => x + "-", x => x.Length);
                    Chains<string, int>.Run(["a", "bb", "ccc", "dd", "e"], x => x.Length, x => x + "-");
                    Chains<int, long>.Run([1, 2, 3, 4, 5], x => x + 1L, x => (int)x);
                    Chains<string, object>.Run(["a", "bb", "ccc", "dd", "e"], x => x + "+", x => x + "-");
        """;

    private const string GeneratedRuns = """
        Chains<int, string>.Run([1, 2, 3, 4, 5], x => x + "-", x => x.Length);
                    Chains<string, int>.Run(["a", "bb", "ccc", "dd", "e"], x => x.Length, x => x + "-");
                    Ranged<string>.Run([1, 2, 3, 4, 5], x => x + "-", x => x.Length);
                    Ranged<long>.Run([1, 2, 3, 4, 5], x => x + 1L, x => (int)x);
        """;

    // The same open chains over Repeat and Range, which the generic method closes as its type arguments say.
    public static string Generated(IReadOnlyList<string> chains) =>
        Support.Replace("@RUNS@", GeneratedRuns)
        + Written("Chains<T, U>", "T", "Enumerable.Repeat(source[0], source.Length)", chains)
        + Written("Ranged<U>", "int", "Enumerable.Range(3, source.Length)", chains);

    public static string Source(IReadOnlyList<string> chains)
    {
        var calls = new List<string>();
        var methods = new List<string>();
        foreach (var (root, change) in new[] { ("T[]", "null"), ("List<T>", "list => list.Add(list[0])") })
        {
            foreach (var (chain, end) in chains.SelectMany(chain => Ends.Select(end => (chain, end))))
            {
                Add(calls, methods, "T", root, change, "source", chain, end);
            }
        }

        return Support.Replace("@RUNS@", Runs) + Class("Chains<T, U>", "T", calls, methods);
    }

    private static string Written(string name, string element, string from, IReadOnlyList<string> chains)
    {
        var calls = new List<string>();
        var methods = new List<string>();
        foreach (var (chain, end) in chains.SelectMany(chain => Ends.Select(end => (chain, end))))
        {
            Add(calls, methods, element, element + "[]", "null", from, chain, end);
        }

        return Class(name, element, calls, methods);
    }

    private static string Class(string name, string element, List<string> calls, List<string> methods) =>
        "\n\nstatic class " + name + "\n{\n"
        + "    public static void Run(" + element + "[] items, Func<" + element + ", U> to, Func<U, " + element
        + "> back)\n    {\n"
        + string.Join("\n", calls) + "\n    }\n\n" + string.Join("\n\n", methods) + "\n}\n";

    private static void Add(List<string> calls, List<string> methods, string element, string root, string change,
        string from, string chain, string end)
    {
        var name = "C" + calls.Count;
        var parameters = "(" + root + " source, int n, int k, int t, Func<" + element + ", U> to, Func<U, "
            + element + "> back) => ";
        calls.Add("        Note.Compare<" + root + ">(typeof(U).Name + \" " + element + " " + root + " " + chain + "."
            + end + "\", () => [.. items], " + change + ", " + Passed(name + "_fluent") + ", "
            + Passed(name + "_static") + ");");
        methods.Add("    private static object? " + name + "_fluent" + parameters + Fluent(from, chain, end) + ";");
        methods.Add("    private static object? " + name + "_static" + parameters + Static(from, chain, end) + ";");
    }

    private static string Passed(string method) => "(source, n, k, t) => " + method + "(source, n, k, t, to, back)";

    private static string Fluent(string from, string chain, string end) =>
        from + string.Concat(chain.Select((letter, at) => "." + Link(letter, chain, at))) + "." + end;

    private static string Static(string from, string chain, string end)
    {
        var made = from;
        for (var at = 0; at < chain.Length; at++)
        {
            made = SizeOptPrograms.Called(made, Link(chain[at], chain, at));
        }

        return SizeOptPrograms.Called(made, end);
    }

    private static string Link(char letter, string chain, int at)
    {
        var seen = "Note.Of(\"" + letter + at + "\", x)";
        var function = chain[..at].Count(before => before == 'o') % 2 == 0 ? "to" : "back";
        return letter switch
        {
            'W' => "Where(x => " + seen + "!.ToString()!.Length != 3)",
            'o' => "Select(x => " + function + "(" + seen + "))",
            'K' => "Skip(k)",
            'T' => "Take(t)",
            _ => throw new ArgumentOutOfRangeException(nameof(letter)),
        };
    }
}
