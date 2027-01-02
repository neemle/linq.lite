using System.Text;

namespace LinqLite.Integration.Tests;

// One program of Append, Prepend and Concat sites. Each row runs a chain in the fluent form, which is intercepted, and
// a reference: the same chain in the static form, which stays System.Linq's, or, for a row that names the exact size of
// a result, the list that result has to be.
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
        "FirstOrDefault()", "Last()", "ElementAtOrDefault(3)", "Min()", "All(static x => x > 0)",
        "First(static x => x > 2)",
    ];

    // The units that add one item, so that a Single over a root that does not hold it finds exactly one element.
    private static readonly string[] OneItem =
    [
        "Append", "Prepend", "Where+Append", "Select+Prepend", "Select+Where+Append",
    ];

    // Sites counts the calls of the fluent chains, each of which is one intercepted call site.
    public static (int Rows, int Sites, string Source) Source()
    {
        var calls = new StringBuilder();
        var sites = new StringBuilder();
        var index = 0;
        var intercepted = 0;
        foreach (var (name, root, item, terminal, expected) in Rows())
        {
            var unit = name.Split(' ')[1];
            calls.Append("S" + index + ".Run(\"" + name + "\");\n");
            sites.Append(Site(index++, unit, root, item, terminal, expected));
            intercepted += unit.Split('+').Length + 1;
        }

        return (index, intercepted, Program.Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@SITES@", sites.ToString(), StringComparison.Ordinal));
    }

    // The name ends in what the row asserts beyond "no more than the reference": "answers" allocates nothing when it
    // answers, "exact" allocates what the reference does.
    private static IEnumerable<(string Name, string Root, string Item, string Terminal, string? Expected)> Rows() =>
        Units.SelectMany(unit => Rooted(unit, "Array").Concat(Rooted(unit, "List")).Concat(Subclassed(unit)))
            .Concat(Singles("Array", "Empty"))
            .Concat(Singles("List", "EmptyList"))
            .Concat(Raising("Array", "Missing"))
            .Concat(Raising("List", "MissingList"));

    private static IEnumerable<(string Name, string Root, string Item, string Terminal, string? Expected)> Rooted(
        string unit,
        string root)
    {
        var (empty, words, large, missing) = root == "Array"
            ? ("Empty", "Words", "Large", "Missing")
            : ("EmptyList", "WordList", "LargeList", "MissingList");
        var leaves = Leaves(unit, root);
        foreach (var row in Collected(unit, root, " answers")
            .Concat(Collected(unit, empty, leaves ? string.Empty : " answers")))
        {
            yield return row;
        }

        foreach (var terminal in Ends)
        {
            var label = terminal.Replace(" ", string.Empty, StringComparison.Ordinal);
            yield return (root + " " + unit + " " + label + " answers", root, "7", terminal, null);
        }

        yield return (words + " " + unit + " Count answers", words, "\"z\"", "Count", null);
        yield return (words + " " + unit + " ToList collects", words, "\"z\"", "ToList", null);
        foreach (var row in Exact(unit, root, words))
        {
            yield return row;
        }

        if (!leaves && !Grows(unit))
        {
            yield return (empty + " " + unit + " ToList exact", empty, "7", "ToList", List("int", Added(unit, 8)));
        }

        yield return (large + " " + unit + " Sum throws", large, "1", "Sum", null);
        yield return (missing + " " + unit + " Count throws", missing, "7", "Count", null);
        yield return (missing + " " + unit + " ToList throws", missing, "7", "ToList", null);
    }

    private static IEnumerable<(string Name, string Root, string Item, string Terminal, string? Expected)> Singles(
        string root,
        string empty)
    {
        foreach (var unit in OneItem)
        {
            yield return (root + " " + unit + " Single(staticx=>x>90) answers", root, "100",
                "Single(static x => x > 90)", null);
        }

        yield return (empty + " Concat Single(staticx=>x==9) answers", empty, "7", "Single(static x => x == 9)",
            null);
        yield return (empty + " Append Single() answers", empty, "7", "Single()", null);
        yield return (empty + " Prepend Single() answers", empty, "7", "Single()", null);
    }

    private static IEnumerable<(string Name, string Root, string Item, string Terminal, string? Expected)> Collected(
        string unit,
        string source,
        string claim)
    {
        yield return (source + " " + unit + " Count" + claim, source, "7", "Count", null);
        yield return (source + " " + unit + " Sum" + claim, source, "7", "Sum", null);
        yield return (source + " " + unit + " ToList collects", source, "7", "ToList", null);
        yield return (source + " " + unit + " ToArray collects", source, "7", "ToArray", null);
    }

    private static IEnumerable<(string Name, string Root, string Item, string Terminal, string? Expected)> Exact(
        string unit,
        string root,
        string words)
    {
        var whole = 8 + Added(unit, 8);
        var text = List("string", 2 + Added(unit, 2));
        yield return (root + " " + unit + " ToArray exact", root, "7", "ToArray", "new int[" + whole + "]");
        if (!Grows(unit))
        {
            yield return (root + " " + unit + " ToList exact", root, "7", "ToList", List("int", whole));
            yield return (words + " " + unit + " ToList exact", words, "\"z\"", "ToList", text);
        }
    }

    private static IEnumerable<(string Name, string Root, string Item, string Terminal, string? Expected)> Subclassed(
        string unit)
    {
        // One link over the subclass is walked by its calls: it may take less than the reference, never more.
        var claim = Carried(unit) || unit is "Append" or "Prepend" or "Concat" ? string.Empty : " exact";
        yield return ("Subclass " + unit + " Count", "Subclass", "7", "Count", null);
        yield return ("Subclass " + unit + " Sum" + claim, "Subclass", "7", "Sum", null);
        yield return ("Subclass " + unit + " ToList" + claim, "Subclass", "7", "ToList", null);
    }

    // One emitter writes every link's null checks, so the other links raise here too, at the same shallow catch.
    private static IEnumerable<(string Name, string Root, string Item, string Terminal, string? Expected)> Raising(
        string root,
        string missing)
    {
        yield return (missing + " Where Count throws", missing, "x => x > 0", "Count", null);
        yield return (missing + " Select ToList throws", missing, "x => x + 1", "ToList", null);
        yield return (missing + " Skip Count throws", missing, "1", "Count", null);
        yield return (root + " Where Count throws", root, "default(Func<int, bool>)!", "Count", null);
        yield return (root + " Select ToList throws", root, "default(Func<int, int>)!", "ToList", null);
    }

    private static bool Carried(string unit) => unit.Split('+')[0] is "Where" or "Select";

    // Over an empty array Concat hands on its operand and a lambda link the array: what follows leaves.
    private static bool Leaves(string unit, string root)
    {
        var links = unit.Split('+');
        return root == "Array" && links.Length > 1 && (Carried(unit) || links[0] == "Concat");
    }

    // A wrapper behind a Where has no cheap count: its list grows as System.Linq grows it, to more than it holds.
    private static bool Grows(string unit) => unit.Split('+')
        .SkipWhile(link => link != "Where")
        .Any(link => link is "Append" or "Prepend" or "Concat");

    // What the links of a unit add to a source: one element per item, the length of the operand per Concat.
    private static int Added(string unit, int operand) => unit.Split('+').Sum(link => link switch
    {
        "Concat" => operand,
        "Append" or "Prepend" => 1,
        _ => 0,
    });

    private static string List(string element, int capacity) => "new List<" + element + ">(" + capacity + ")";

    private static string Passed(string link, string item) => (link, item[0]) switch
    {
        ("Where" or "Select", 'x' or 'd') => item,
        ("Concat", '"') => "Data.Words",
        ("Concat", _) => "Data.Array",
        ("Where", '"') => "Data.KeepWord",
        ("Where", _) => "Data.Keep",
        ("Select", '"') => "Data.SameWord",
        ("Select", _) => "Data.Same",
        _ => item,
    };

    private static string Site(int index, string unit, string root, string item, string terminal, string? expected)
    {
        var sink = terminal switch
        {
            "ToList" or "ToArray" => "Sink.Value = ",
            "Any()" or "Contains(6)" or "Any(static x => x > 90)" or "All(static x => x > 0)" => "Sink.Flag = ",
            _ => "Sink.Number = ",
        };
        var links = unit.Split('+');
        string Argument(string link) => "(" + Passed(link, item) + ")";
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
