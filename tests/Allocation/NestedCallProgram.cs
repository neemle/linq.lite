using System.Text;

namespace LinqLite.Integration.Tests;

// The consumer program of NestedCallBytesTests: a chain whose first Where takes, as its argument, a call of the very
// same site, so that the outer chain is half built while the inner one runs. The outer call is also made by the
// nested static calls of System.Linq, which the generator does not intercept.
internal static class NestedCallProgram
{
    public static readonly (string Name, string Fluent, string Nested)[] Terminals =
    [
        ("Count", ".Count()", "Enumerable.Count(@)"),
        ("CountPredicate", ".Count(p)", "Enumerable.Count(@, p)"),
        ("Any", ".Any()", "Enumerable.Any(@)"),
        ("AnyPredicate", ".Any(p)", "Enumerable.Any(@, p)"),
        ("AllPredicate", ".All(p)", "Enumerable.All(@, p)"),
        ("First", ".First()", "Enumerable.First(@)"),
        ("FirstPredicate", ".First(p)", "Enumerable.First(@, p)"),
        ("FirstOrDefault", ".FirstOrDefault()", "Enumerable.FirstOrDefault(@)"),
        ("Last", ".Last()", "Enumerable.Last(@)"),
        ("LastPredicate", ".Last(p)", "Enumerable.Last(@, p)"),
        ("LastOrDefault", ".LastOrDefault()", "Enumerable.LastOrDefault(@)"),
        ("Single", ".Single()", "Enumerable.Single(@)"),
        ("SingleOrDefault", ".SingleOrDefault()", "Enumerable.SingleOrDefault(@)"),
        ("SinglePredicate", ".Single(p)", "Enumerable.Single(@, p)"),
        ("ElementAt", ".ElementAt(1)", "Enumerable.ElementAt(@, 1)"),
        ("ElementAtOrDefault", ".ElementAtOrDefault(1)", "Enumerable.ElementAtOrDefault(@, 1)"),
        ("Contains", ".Contains(v)", "Enumerable.Contains(@, v)"),
        ("ToList", ".ToList()", "Enumerable.ToList(@)"),
        ("ToArray", ".ToArray()", "Enumerable.ToArray(@)"),
        ("AggregateSeed", ".Aggregate(v, (t, x) => x)", "Enumerable.Aggregate(@, v, (t, x) => x)"),
        ("AggregateSelector", ".Aggregate(v, (t, x) => x, t => t)", "Enumerable.Aggregate(@, v, (t, x) => x, t => t)"),
    ];

    public static readonly string[] Shapes = ["SWSW", "WWWWSW", "SSWW"];

    internal const string Support = """
        static class Cost
        {
            public static string Outcome(Func<object?> call)
            {
                try
                {
                    var value = call();
                    return value is System.Collections.IEnumerable list && value is not string
                        ? string.Join(",", list.Cast<object>())
                        : "" + value;
                }
                catch (Exception e) { return e.GetType().Name + "|" + (e as ArgumentException)?.ParamName; }
            }

            public static long Least(Func<object?> call)
            {
                var least = long.MaxValue;
                for (var round = 0; round < 30; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    try { call(); } catch (Exception) { }
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (round >= 15 && bytes < least) least = bytes;
                }

                return least;
            }

            public static void Row(string name, Func<object?> fused, Func<object?> linq)
            {
                var same = Outcome(fused) == Outcome(linq);
                Console.WriteLine(name + "|" + same + "|" + Least(fused) + "|" + Least(linq));
            }
        }
        """;

    public static string Source(bool generic)
    {
        var calls = new StringBuilder();
        var sites = new StringBuilder();
        var index = 0;
        foreach (var shape in Shapes)
        {
            foreach (var terminal in Terminals)
            {
                calls.Append("N" + index + ".Run(\"" + (generic ? "generic " : "closed ") + shape + " "
                    + terminal.Name + "\");\n");
                sites.Append(Site(index++, shape, terminal, generic));
            }
        }

        return "using System;\nusing System.Linq;\n\n" + calls + "\n" + Support + "\n" + sites;
    }

    private static string Site(
        int index,
        string shape,
        (string Name, string Fluent, string Nested) terminal,
        bool generic)
    {
        var type = generic ? "T" : "int";
        var open = generic ? "<T>" : string.Empty;
        var closed = generic ? "<int>" : string.Empty;
        var parameters = "(" + type + "[] a, Func<" + type + ", " + type + "> f, Func<" + type + ", bool> p, " + type
            + " v, int depth)";
        var passed = "(a, f, p, v, depth - 1)";
        return "static class N" + index + "\n{\n"
            + "    static object? Fused" + open + parameters + " =>\n        "
            + Chain(shape, terminal.Fluent, true) + ";\n\n"
            + "    static object? Linq" + open + parameters + " =>\n        "
            + Chain(shape, terminal.Nested, false) + ";\n\n"
            + "    static Func<" + type + ", bool> InnerF" + open + parameters + "\n"
            + "    {\n        if (depth > 0) Fused" + passed + ";\n        return p;\n    }\n\n"
            + "    static Func<" + type + ", bool> InnerL" + open + parameters + "\n"
            + "    {\n        if (depth > 0) Linq" + passed + ";\n        return p;\n    }\n\n"
            + "    public static void Run(string name)\n    {\n"
            + "        Func<int, int> f = x => x;\n        Func<int, bool> p = x => x % 2 == 0;\n"
            + "        var data = new[] { 1, 2, 3, 4, 5, 6 };\n"
            + "        Cost.Row(name, () => Fused" + closed + "(data, f, p, 2, 2), () => Linq" + closed
            + "(data, f, p, 2, 2));\n    }\n}\n";
    }

    private static string Chain(string shape, string terminal, bool fluent)
    {
        var text = "a";
        var inner = fluent ? "InnerF(a, f, p, v, depth)" : "InnerL(a, f, p, v, depth)";
        var first = true;
        foreach (var letter in shape)
        {
            var argument = letter == 'S' ? "f" : first && letter == 'W' ? inner : "p";
            first = first && letter != 'W';
            var name = letter == 'S' ? "Select" : "Where";
            text = fluent
                ? text + "." + name + "(" + argument + ")"
                : "Enumerable." + name + "(" + text + ", " + argument + ")";
        }

        return "(object?)" + (fluent ? text + terminal : terminal.Replace("@", text, StringComparison.Ordinal));
    }
}
