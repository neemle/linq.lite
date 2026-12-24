using System.Text;

namespace LinqLite.Integration.Tests;

// Chains of counts that cut nothing off, ended by a call that takes as its argument a call of the very same site.
internal static class NestedCountProgram
{
    private static readonly int[] Depths = [1, 3];

    private static readonly (string Name, string Link, int Counts, string Terminal)[] Chains =
    [
        ("select 1", "Select:f", 1, "Contains"),
        ("select 2", "Select:f", 2, "Contains"),
        ("select 3", "Select:f", 3, "Contains"),
        ("select 8", "Select:f", 8, "Contains"),
        ("where 4", "Where:p", 4, "Count"),
        ("window 4", "Skip:1", 4, "Contains"),
    ];

    public static int Rows => Chains.Length * Depths.Length * 2;

    public static string Source(bool generic)
    {
        var calls = new StringBuilder();
        var sites = new StringBuilder();
        var index = 0;
        foreach (var list in new[] { false, true })
        {
            foreach (var chain in Chains)
            {
                var name = (generic ? "generic " : "closed ") + (list ? "list " : "array ") + chain.Name;
                foreach (var depth in Depths)
                {
                    calls.Append("N" + index + ".Run(\"" + name + " depth " + depth + "\", " + depth + ");\n");
                }

                sites.Append(Site(index++, list, (chain.Link, chain.Counts, chain.Terminal), generic));
            }
        }

        return "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n" + calls + "\n"
            + NestedCallProgram.Support + "\n" + sites;
    }

    private static string Site(int index, bool list, (string Link, int Counts, string Terminal) chain, bool generic)
    {
        var type = generic ? "T" : "int";
        var open = generic ? "<T>" : string.Empty;
        var closed = generic ? "<int>" : string.Empty;
        var root = list ? "List<" + type + ">" : type + "[]";
        var taken = chain.Terminal == "Count" ? "Func<" + type + ", bool>" : type;
        var given = chain.Terminal == "Count" ? "p" : "v";
        var parameters = "(" + root + " a, Func<" + type + ", " + type + "> f, Func<" + type + ", bool> p, " + type
            + " v, int depth)";
        return "static class N" + index + "\n{\n"
            + "    static object? Fused" + open + parameters + " =>\n        " + Fluent(chain) + ";\n\n"
            + "    static object? Linq" + open + parameters + " =>\n        " + Nested(chain) + ";\n\n"
            + Inner("Fused", taken, given, open + parameters) + Inner("Linq", taken, given, open + parameters)
            + "    public static void Run(string name, int depth)\n    {\n"
            + "        Func<int, int> f = x => x;\n        Func<int, bool> p = x => x % 2 == 0;\n"
            + "        var data = new " + (list ? "List<int>" : "[]") + " { 1, 2, 3, 4, 5, 6 };\n"
            + "        Cost.Row(name, () => Fused" + closed + "(data, f, p, 2, depth), () => Linq" + closed
            + "(data, f, p, 2, depth));\n    }\n}\n";
    }

    private static string Inner(string method, string taken, string given, string parameters) =>
        "    static " + taken + " Inner" + method + parameters + "\n"
        + "    {\n        if (depth > 0) " + method + "(a, f, p, v, depth - 1);\n        return " + given
        + ";\n    }\n\n";

    private static IEnumerable<string[]> Links((string Link, int Counts, string Terminal) chain) =>
        Enumerable.Repeat("Skip:0", chain.Counts).Prepend(chain.Link).Select(link => link.Split(':'));

    private static string Fluent((string Link, int Counts, string Terminal) chain) =>
        "(object?)a" + string.Concat(Links(chain).Select(link => "." + link[0] + "(" + link[1] + ")"))
        + "." + chain.Terminal + "(InnerFused(a, f, p, v, depth))";

    private static string Nested((string Link, int Counts, string Terminal) chain) =>
        "(object?)Enumerable." + chain.Terminal + "("
        + Links(chain).Aggregate("a", (source, link) => "Enumerable." + link[0] + "(" + source + ", " + link[1] + ")")
        + ", InnerLinq(a, f, p, v, depth))";
}
