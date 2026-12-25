using System.Text;

namespace LinqLite.Integration.Tests;

// One program of window sites. Each row calls a chain in the fluent form, which is intercepted, and the same chain in
// the static form, which stays System.Linq's, and prints the bytes and the outcome of both.
internal static class WindowAllocationPrograms
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        @CALLS@

        static class Cost
        {
            public static void Row(string name, Func<object?> fused, Func<object?> linq)
            {
                var (bytes, outcome) = Of(fused);
                var (expected, reference) = Of(linq);
                Console.WriteLine(name + "|" + bytes + "|" + expected + "|" + outcome + "|" + reference);
            }

            // The measured delegates return a cached null, so only the call under them can allocate.
            private static (long Bytes, string Outcome) Of(Func<object?> go)
            {
                var outcome = "answered";
                for (var warm = 0; warm < 100; warm++) Run(go, ref outcome);
                var least = long.MaxValue;
                for (var round = 0; round < 40; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Run(go, ref outcome);
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (bytes < least) least = bytes;
                }

                return (least, outcome);
            }

            private static void Run(Func<object?> go, ref string outcome)
            {
                try { go(); }
                catch (Exception raised) { outcome = raised.GetType().Name; }
            }
        }

        static class Data
        {
            public static readonly int[] Array = { 3, 1, 4, 1, 5, 9, 2, 6 };
            public static readonly List<int> List = new(Array);

            public static bool Passes(int x) => x < 9 ? x > 2 : throw new InvalidCastException();
        }

        @SITES@
        """;

    public static readonly (string Name, string[] Links)[] Chains =
    [
        ("indexed-where", ["Where:(x, i) => x > i"]),
        ("indexed-select", ["Select:(x, i) => x + i"]),
        ("indexed-select-where", ["Select:(x, i) => x + i", "Where:x => x > 2"]),
        ("where-indexed-select", ["Where:x => x > 2", "Select:(x, i) => x + i"]),
        ("indexed-twice", ["Where:(x, i) => x > i", "Select:(x, i) => x + i"]),
        ("indexed-select-select", ["Select:(x, i) => x + i", "Select:x => x + 1"]),
        ("indexed-select-select-where", ["Select:(x, i) => x + i", "Select:x => x + 1", "Where:x => x > 2"]),
        ("indexed-select-select-raising",
            ["Select:(x, i) => x + i", "Select:x => System.Convert.ToInt32(Data.Passes(x))"]),
        ("indexed-raising", ["Where:(x, i) => Data.Passes(x + i)"]),
        ("page-indexed-select", ["Skip:2", "Take:5", "Select:(x, i) => x + i"]),
        ("where-skip-indexed-where", ["Where:x => x > 2", "Skip:1", "Where:(x, i) => x > i"]),
        ("append-indexed-select", ["Append:7", "Select:(x, i) => x + i"]),
        ("indexed-prepend-indexed", ["Where:(x, i) => x > i", "Prepend:7", "Select:(x, i) => x + i"]),
        ("indexed-concat-indexed", ["Where:(x, i) => x > i", "Concat:Data.Array", "Select:(x, i) => x + i"]),
        ("indexed-where-page", ["Where:(x, i) => x > i", "Skip:1", "Take:2"]),
        ("indexed-select-skip", ["Select:(x, i) => x + i", "Skip:2"]),
        ("indexed-select-dead-skip-select", ["Select:(x, i) => x + i", "Skip:0", "Select:x => x + 1", "Skip:1"]),
        ("indexed-select-select-page", ["Select:(x, i) => x + i", "Select:x => x + 1", "Skip:1", "Take:3"]),
        ("indexed-select-select-dead-skip", ["Select:(x, i) => x + i", "Select:x => x + 1", "Skip:0"]),
        ("indexed-where-collapsed", ["Where:(x, i) => x > i", "Take:0"]),
        ("indexed-where-skip-where", ["Where:(x, i) => x > i", "Skip:1", "Where:x => x > 4"]),
        ("indexed-raising-page", ["Where:(x, i) => Data.Passes(x + i)", "Skip:1", "Take:3"]),
        ("skip", ["Skip:2"]),
        ("take", ["Take:5"]),
        ("page", ["Skip:2", "Take:5"]),
        ("four", ["Skip:1", "Skip:1", "Take:6", "Take:5"]),
        ("past-end", ["Skip:50"]),
        ("first-collapse", ["Take:0"]),
        ("later-collapse", ["Take:2", "Skip:5"]),
        ("select-page", ["Select:x => x + 1", "Skip:2", "Take:5"]),
        ("page-select", ["Skip:2", "Take:5", "Select:x => x + 1"]),
        ("select-past-length", ["Select:x => x + 1", "Skip:50"]),
        ("select-dead-skip", ["Select:x => x + 1", "Skip:0"]),
        ("page-where", ["Skip:2", "Take:5", "Where:x => x > 2"]),
        ("where-nested", ["Skip:1", "Where:x => x > 1", "Select:x => x + 1", "Where:x => x > 2"]),
        ("select-page-where", ["Select:x => x + 1", "Skip:2", "Take:5", "Where:x => x > 2"]),
        ("select-dead-skip-where", ["Select:x => x + 1", "Skip:0", "Where:x => x > 2"]),
        ("collapsed-where", ["Take:0", "Where:x => x > 2"]),
        ("where-skip", ["Where:x => x > 2", "Skip:1"]),
        ("where-take", ["Where:x => x > 2", "Take:3"]),
        ("where-page", ["Where:x => x > 2", "Skip:1", "Take:3"]),
        ("where-select-page", ["Where:x => x > 2", "Select:x => x + 1", "Skip:1", "Take:3"]),
        ("select-where-page", ["Select:x => x + 1", "Where:x => x > 2", "Skip:1", "Take:3"]),
        ("page-where-skip", ["Skip:1", "Take:6", "Where:x => x > 2", "Skip:1"]),
        ("where-page-where", ["Where:x => x > 2", "Skip:1", "Take:3", "Where:x => x > 3"]),
        ("where-dead-skip", ["Where:x => x > 2", "Skip:0"]),
        ("where-collapsed", ["Where:x => x > 2", "Take:0"]),
        ("where-past-end", ["Where:x => x > 2", "Skip:50"]),
        ("where-raising-page", ["Where:x => Data.Passes(x)", "Skip:1", "Take:3"]),
        ("two-page", ["Where:x => x > 1", "Skip:1", "Where:x => x > 2", "Take:3"]),
        ("two-dead-skip", ["Where:x => x > 1", "Skip:0", "Where:x => x > 2", "Skip:1"]),
        ("select-dead-skip-page", ["Select:x => x + 1", "Skip:0", "Where:x => x > 2", "Take:3"]),
        ("two-raising-page", ["Where:x => Data.Passes(x)", "Skip:1", "Where:x => x > 2", "Take:3"]),
        ("where-page-select", ["Where:x => x > 2", "Skip:1", "Select:x => x + 1", "Take:3"]),
        ("where-dead-skip-select", ["Where:x => x > 2", "Skip:0", "Select:x => x + 1", "Skip:1"]),
        ("range", ["Take:1..5"]),
        ("range-past-end", ["Take:50..60"]),
        ("range-empty", ["Take:3..2"]),
        ("range-to-end", ["Take:2.."]),
        ("range-last", ["Take:^3.."]),
        ("range-but-last", ["Take:..^2"]),
        ("range-from-end-empty", ["Take:^0.."]),
        ("range-from-end-past-end", ["Take:50..^0"]),
        ("select-range", ["Select:x => x + 1", "Take:1..5"]),
        ("select-range-last", ["Select:x => x + 1", "Take:^3..^1"]),
        ("page-range-last", ["Skip:1", "Take:5", "Take:^3.."]),
        ("range-where", ["Take:1..^1", "Where:x => x > 2"]),
        ("range-select", ["Take:..^1", "Select:x => x + 1"]),
        ("range-where-skip", ["Take:1..^1", "Where:x => x > 1", "Skip:1"]),
        ("range-raising", ["Take:..^1", "Where:x => Data.Passes(x)"]),
        ("range-range", ["Take:1..^1", "Take:^3.."]),
        ("range-skip", ["Take:1..^1", "Skip:1"]),
        ("where-range", ["Where:x => x > 1", "Take:1..4"]),
        ("where-range-last", ["Where:x => x > 1", "Take:^3.."]),
        ("where-range-but-last", ["Where:x => x > 1", "Take:..^2"]),
        ("where-range-middle", ["Where:x => x > 1", "Take:1..^1"]),
        ("where-range-to-end", ["Where:x => x > 1", "Take:1..^0"]),
        ("where-range-twice", ["Where:x => x > 1", "Take:..^1", "Take:^3.."]),
        ("where-range-skip", ["Where:x => x > 1", "Take:^4..", "Skip:1"]),
        ("where-range-raising", ["Where:x => Data.Passes(x)", "Take:^3.."]),
        ("where-range-held-raising", ["Where:x => Data.Passes(x)", "Take:..^2"]),
        ("where-raising-select", ["Where:x => x > 2", "Skip:1", "Select:x => Data.Passes(x).GetHashCode()"]),
    ];

    // The terminal, its arguments and whether it returns a new collection.
    public static readonly (string Method, string Arguments, bool Collects)[] Terminals =
    [
        ("Count", "", false), ("Any", "", false), ("First", "", false), ("FirstOrDefault", "", false),
        ("Last", "", false), ("LastOrDefault", "", false), ("ElementAt", "1", false),
        ("ElementAtOrDefault", "90", false), ("Single", "", false), ("Contains", "4", false),
        ("Sum", "", false), ("Min", "", false), ("Max", "", false),
        ("Count", "x => x > 2", false), ("Any", "x => x > 2", false), ("All", "x => x > 0", false),
        ("First", "x => x > 2", false), ("Last", "x => x > 2", false), ("Single", "x => x == 4", false),
        ("Aggregate", "(t, x) => t + x", false), ("ToList", "", true), ("ToArray", "", true),
    ];

    public static (string Name, string Source) Source()
    {
        var calls = new StringBuilder();
        var sites = new StringBuilder();
        var index = 0;
        foreach (var root in new[] { "Array", "List" })
        {
            foreach (var (name, links) in Chains)
            {
                foreach (var (method, arguments, collects) in Terminals)
                {
                    var row = root + " " + name + " " + method + (arguments.Contains("=>") ? "-lambda" : "")
                        + (collects ? " collects" : " answers");
                    calls.Append("S" + index + ".Run(\"" + row + "\");\n");
                    sites.Append(Site(index++, "Data." + root, links, method, arguments));
                }
            }
        }

        calls.Append("G.Run();\n");
        return ("window", Fill(calls.ToString(), sites + Generic));
    }

    public static string Fill(string calls, string sites) => Program
        .Replace("@CALLS@", calls, StringComparison.Ordinal)
        .Replace("@SITES@", sites, StringComparison.Ordinal);

    private const string Generic = """
        static class G
        {
            public static void Run()
            {
                Cost.Row("generic page count answers", () => { Count(Data.Array); return null; },
                    () => { Enumerable.Count(Enumerable.Take(Enumerable.Skip(Data.Array, 2), 5)); return null; });
                Cost.Row("generic page first answers", () => { First(Data.List); return null; },
                    () => { Enumerable.First(Enumerable.Take(Enumerable.Skip(Data.List, 2), 5)); return null; });
                Cost.Row("generic later-collapse count answers", () => { Collapsed(Data.Array); return null; },
                    () => { Enumerable.Count(Enumerable.Skip(Enumerable.Take(Data.Array, 2), 5)); return null; });
                Cost.Row("generic select page count answers", () => { Selected(Data.Array); return null; },
                    () => { Enumerable.Count(Enumerable.Take(Enumerable.Skip(
                        Enumerable.Select(Data.Array, x => x), 2), 5)); return null; });
                Cost.Row("generic page select first answers", () => { Mapped(Data.List); return null; },
                    () => { Enumerable.First(Enumerable.Select(Enumerable.Take(
                        Enumerable.Skip(Data.List, 2), 5), x => x)); return null; });
                Cost.Row("generic where page count answers", () => { Filtered(Data.Array); return null; },
                    () => { Enumerable.Count(Enumerable.Take(Enumerable.Skip(
                        Enumerable.Where(Data.Array, x => x > 2), 1), 3)); return null; });
                Cost.Row("generic where page first answers", () => { Passed(Data.List); return null; },
                    () => { Enumerable.First(Enumerable.Skip(
                        Enumerable.Where(Data.List, x => x > 2), 1)); return null; });
            }

            private static int Count<T>(T[] a) => a.Skip(2).Take(5).Count();

            private static T First<T>(List<T> a) => a.Skip(2).Take(5).First();

            private static int Collapsed<T>(T[] a) => a.Take(2).Skip(5).Count();

            private static int Selected<T>(T[] a) => a.Select(x => x).Skip(2).Take(5).Count();

            private static T Mapped<T>(List<T> a) => a.Skip(2).Take(5).Select(x => x).First();

            private static int Filtered<T>(T[] a) where T : IComparable<int> =>
                a.Where(x => x.CompareTo(2) > 0).Skip(1).Take(3).Count();

            private static T Passed<T>(List<T> a) where T : IComparable<int> =>
                a.Where(x => x.CompareTo(2) > 0).Skip(1).First();
        }
        """;

    public static string Site(int index, string root, string[] links, string method, string arguments)
    {
        var calls = links.Select(link => link.Split(':')).ToList();
        var fluent = root + string.Concat(calls.Select(call => "." + call[0] + "(" + call[1] + ")"));
        var linq = calls.Aggregate(
            root,
            (source, call) => "Enumerable." + call[0] + "(" + source + ", " + call[1] + ")");

        fluent += "." + method + "(" + arguments + ")";
        linq = "Enumerable." + method + "(" + linq + (arguments.Length == 0 ? "" : ", " + arguments) + ")";
        return "static class S" + index + "\n{\n    public static void Run(string name) => Cost.Row(name,\n"
            + "        static () => { _ = " + fluent + "; return null; },\n"
            + "        static () => { _ = " + linq + "; return null; });\n}\n";
    }
}
