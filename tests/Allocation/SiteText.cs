using System.Text;

namespace LinqLite.Integration.Tests;

// The text of a consumer program with one static class per chain shape. A shape is a string of S (a Select of the
// element to itself), W (a Where), K (a Skip of 1) and T (a Take of 5) ending in a Count with a predicate, written
// once as the fluent call that the generator intercepts and once as the nested static calls of System.Linq that it
// does not.
internal static class SiteText
{
    public static IEnumerable<string> Shapes(int longest)
    {
        foreach (var length in Enumerable.Range(1, longest))
        {
            yield return new string('W', length);
            yield return Repeat("SW", length);
            yield return Repeat("WS", length);
            yield return Repeat("SSW", length);
        }
    }

    public static string Program(
        IReadOnlyList<string> shapes,
        bool generic,
        string support,
        Func<int, bool, string> argument,
        Func<string, string, string, string, string> run,
        Func<int, string, string>? count = null)
    {
        var calls = new StringBuilder();
        var sites = new StringBuilder();
        for (var index = 0; index < shapes.Count; index++)
        {
            calls.Append("S" + index + ".Run();\n");
            sites.Append(Site(index, shapes[index], generic, argument, run, count ?? ((_, literal) => literal)));
        }

        const string usings =
            "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing System.Reflection;\n";
        return usings + "\n" + calls + "\n" + support + "\n" + sites;
    }

    private static string Repeat(string unit, int length) => string.Concat(Enumerable.Repeat(unit, length))[..length];

    private static string Site(
        int index,
        string ops,
        bool generic,
        Func<int, bool, string> argument,
        Func<string, string, string, string, string> run,
        Func<int, string, string> count)
    {
        var type = generic ? "T" : "int";
        var open = generic ? "<T>" : string.Empty;
        var closed = generic ? "<int>" : string.Empty;
        var parameters = "(" + type + "[] a, Func<" + type + ", " + type + "> f, Func<" + type + ", bool> p)";
        var label = (generic ? "generic " : "closed ") + ops;
        return "static class S" + index + "\n{\n"
            + "    static int Fused" + open + parameters + " =>\n        " + Fluent(ops, argument, count) + ";\n\n"
            + "    static int Linq" + open + parameters + " =>\n        " + Nested(ops, argument, count) + ";\n\n"
            + "    public static void Run()\n    {\n"
            + run(label, ops, "Fused" + closed + "(x, f, p)", "Linq" + closed + "(x, f, p)") + "    }\n}\n";
    }

    private static string Fluent(string ops, Func<int, bool, string> argument, Func<int, string, string> count)
    {
        var text = "a";
        for (var link = 0; link < ops.Length; link++)
        {
            text += "." + Method(ops[link]) + "(" + Argument(ops[link], link, argument, count) + ")";
        }

        return text + ".Count(" + argument(ops.Length, false) + ")";
    }

    private static string Nested(string ops, Func<int, bool, string> argument, Func<int, string, string> count)
    {
        var text = "a";
        for (var link = 0; link < ops.Length; link++)
        {
            text = "Enumerable." + Method(ops[link]) + "(" + text + ", "
                + Argument(ops[link], link, argument, count) + ")";
        }

        return "Enumerable.Count(" + text + ", " + argument(ops.Length, false) + ")";
    }

    private static string Method(char op) => op switch { 'S' => "Select", 'W' => "Where", 'K' => "Skip", _ => "Take" };

    private static string Argument(
        char op,
        int link,
        Func<int, bool, string> argument,
        Func<int, string, string> count) =>
        op switch
        {
            'K' => count(link, "1"),
            'T' => count(link, "5"),
            _ => argument(link, op == 'S'),
        };
}
