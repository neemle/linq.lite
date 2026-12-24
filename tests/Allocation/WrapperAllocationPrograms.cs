using System.Text;

namespace LinqLite.Integration.Tests;

// One program of Append, Prepend and Concat sites. Each row runs a chain in the fluent form, which is intercepted, and a
// reference: the same chain in the static form, which stays System.Linq's, or, for a row that names the exact size of a
// result, the list that result has to be.
internal static class WrapperAllocationPrograms
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        @CALLS@

        static class Cost
        {
            public static void Row(string name, Action fused, Action reference)
            {
                var (bytes, outcome) = Of(fused);
                var (expected, expectedOutcome) = Of(reference);
                Console.WriteLine(name + "|" + bytes + "|" + expected + "|" + outcome + "|" + expectedOutcome);
            }

            private static (long Bytes, string Outcome) Of(Action go)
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

            private static void Run(Action go, ref string outcome)
            {
                try { go(); }
                catch (Exception raised) { outcome = raised.GetType().Name; }
            }
        }

        // A result is stored, so that neither side's collection can be left out of the measurement.
        static class Sink
        {
            public static object? Value;
            public static long Number;
            public static bool Flag;
        }

        sealed class Own : List<int>
        {
            public Own(IEnumerable<int> items) : base(items) { }
        }

        static class Data
        {
            public static readonly int[] Array = { 3, 1, 4, 1, 5, 9, 2, 6 };
            public static readonly List<int> List = new(Array);
            public static readonly int[] Empty = { };
            public static readonly List<int> EmptyList = new();
            public static readonly List<int> Subclass = new Own(Array);
            public static readonly int[] Large = { int.MaxValue };
            public static readonly List<int> LargeList = new(Large);
            public static readonly int[] Missing = null!;
            public static readonly List<int> MissingList = null!;
            public static readonly string[] Words = { "a", "b" };
            public static readonly List<string> WordList = new(Words);
            public static readonly Func<int, bool> Keep = static x => x != 0;
            public static readonly Func<int, int> Same = static x => x;
            public static readonly Func<string, bool> KeepWord = static x => x.Length > 0;
            public static readonly Func<string, string> SameWord = static x => x;
        }

        @SITES@
        """;

    // A unit is one link or, joined by a plus, several in their order.
    private static readonly string[] Units =
    [
        "Append", "Prepend", "Append+Prepend", "Prepend+Append+Append", "Append+Prepend+Append+Prepend+Prepend",
        "Concat", "Concat+Concat+Concat", "Append+Concat+Prepend", "Concat+Append+Concat+Prepend",
        "Where+Append", "Select+Prepend", "Where+Select+Append+Prepend", "Select+Where+Append",
        "Where+Concat", "Select+Concat", "Where+Concat+Concat", "Select+Append+Concat+Prepend",
        "Append+Where", "Append+Select", "Prepend+Append+Where", "Concat+Where", "Concat+Select",
        "Concat+Concat+Select", "Append+Concat+Where+Select",
    ];

    private static readonly string[] Ends =
    [
        "Any()", "First()", "LastOrDefault()", "ElementAt(3)", "Contains(6)", "Max()",
        "Count(static x => x > 2)", "Any(static x => x > 90)", "Last(static x => x > 2)",
        "Aggregate(static (t, x) => t + x)", "Aggregate(1, static (t, x) => t + x)",
    ];

    public static (int Rows, string Source) Source()
    {
        var calls = new StringBuilder();
        var sites = new StringBuilder();
        var index = 0;
        foreach (var (name, root, item, terminal, expected) in Rows())
        {
            calls.Append("S" + index + ".Run(\"" + name + "\");\n");
            sites.Append(Site(index++, name.Split(' ')[1], root, item, terminal, expected));
        }

        return (index, Program.Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@SITES@", sites.ToString(), StringComparison.Ordinal));
    }

    // The name ends in what the row asserts beyond "no more than the reference": "answers" allocates nothing when it
    // answers, "exact" allocates what the reference does.
    private static IEnumerable<(string Name, string Root, string Item, string Terminal, string? Expected)> Rows()
    {
        foreach (var unit in Units)
        {
            var links = unit.Split('+');
            var operands = links.Count(link => link == "Concat");
            var single = links.Count(link => link is "Append" or "Prepend");
            var items = single + (8 * operands);
            var texts = single + (2 * operands);
            var carried = links[0] is "Where" or "Select";
            foreach (var root in new[] { "Array", "List" })
            {
                var empty = root == "Array" ? "Empty" : "EmptyList";
                var words = root == "Array" ? "Words" : "WordList";
                var large = root == "Array" ? "Large" : "LargeList";
                var missing = root == "Array" ? "Missing" : "MissingList";
                // Over an empty array Concat hands on its operand and a lambda link the array: what follows leaves.
                var leaves = root == "Array" && links.Length > 1 && (carried || links[0] == "Concat");
                foreach (var source in new[] { root, empty })
                {
                    var claim = leaves && source == empty ? string.Empty : " answers";
                    yield return (source + " " + unit + " Count" + claim, source, "7", "Count", null);
                    yield return (source + " " + unit + " Sum" + claim, source, "7", "Sum", null);
                    yield return (source + " " + unit + " ToList collects", source, "7", "ToList", null);
                    yield return (source + " " + unit + " ToArray collects", source, "7", "ToArray", null);
                }

                foreach (var terminal in Ends)
                {
                    var label = terminal.Replace(" ", string.Empty, StringComparison.Ordinal);
                    yield return (root + " " + unit + " " + label + " answers", root, "7", terminal, null);
                }

                yield return (words + " " + unit + " Count answers", words, "\"z\"", "Count", null);
                yield return (words + " " + unit + " ToList collects", words, "\"z\"", "ToList", null);
                yield return (root + " " + unit + " ToList exact", root, "7", "ToList", "new List<int>(" + (8 + items) + ")");
                if (!leaves)
                {
                    yield return (empty + " " + unit + " ToList exact", empty, "7", "ToList", "new List<int>(" + items + ")");
                }

                yield return (root + " " + unit + " ToArray exact", root, "7", "ToArray", "new int[" + (8 + items) + "]");
                yield return (words + " " + unit + " ToList exact", words, "\"z\"", "ToList", "new List<string>(" + (2 + texts) + ")");
                yield return (large + " " + unit + " Sum throws", large, "1", "Sum", null);
                yield return (missing + " " + unit + " Count throws", missing, "7", "Count", null);
                yield return (missing + " " + unit + " ToList throws", missing, "7", "ToList", null);
            }

            yield return ("Subclass " + unit + " Count", "Subclass", "7", "Count", null);
            foreach (var terminal in new[] { "Sum", "ToList" })
            {
                var claim = carried ? string.Empty : " exact";
                yield return ("Subclass " + unit + " " + terminal + claim, "Subclass", "7", terminal, null);
            }
        }

        // One emitter writes every link's null checks, so the other links raise here too, at the same shallow catch.
        foreach (var (root, missing) in new[] { ("Array", "Missing"), ("List", "MissingList") })
        {
            yield return (missing + " Where Count throws", missing, "x => x > 0", "Count", null);
            yield return (missing + " Select ToList throws", missing, "x => x + 1", "ToList", null);
            yield return (missing + " Skip Count throws", missing, "1", "Count", null);
            yield return (root + " Where Count throws", root, "default(Func<int, bool>)!", "Count", null);
            yield return (root + " Select ToList throws", root, "default(Func<int, int>)!", "ToList", null);
        }
    }

    private static string Site(int index, string unit, string root, string item, string terminal, string? expected)
    {
        var sink = terminal switch
        {
            "ToList" or "ToArray" => "Sink.Value = ",
            "Any()" or "Contains(6)" or "Any(static x => x > 90)" => "Sink.Flag = ",
            _ => "Sink.Number = ",
        };
        var links = unit.Split('+');
        var words = item.StartsWith('"');
        string Argument(string link) => "(" + link switch
        {
            "Concat" => words ? "Data.Words" : "Data.Array",
            "Where" or "Select" when item.StartsWith('x') || item.StartsWith('d') => item,
            "Where" => words ? "Data.KeepWord" : "Data.Keep",
            "Select" => words ? "Data.SameWord" : "Data.Same",
            _ => item,
        } + ")";
        var called = string.Concat(links.Select(link => "." + link + Argument(link)));
        var open = terminal.IndexOf('(', StringComparison.Ordinal);
        var (method, passed) = open < 0 ? (terminal, string.Empty) : (terminal[..open], terminal[(open + 1)..^1]);
        var fluent = sink + "Data." + root + called + "." + method + "(" + passed + ")";
        var nested = links.Aggregate(
            "Data." + root,
            (source, link) => "Enumerable." + link + "(" + source + ", " + Argument(link)[1..]);
        var reference = expected is null
            ? sink + "Enumerable." + method + "(" + nested + (passed.Length == 0 ? string.Empty : ", " + passed) + ")"
            : "Sink.Value = " + expected;
        return "static class S" + index + "\n{\n    public static void Run(string name) => Cost.Row(name,\n"
            + "        static () => " + fluent + ",\n        static () => " + reference + ");\n}\n";
    }
}
