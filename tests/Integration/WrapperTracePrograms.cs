using System.Text;

namespace LinqLite.Integration.Tests;

// Chains with a lambda and a wrapper, written from letters: W and S lambdas, K, T and Z counts, A and P items, C and
// L operands, E an empty array operand. Every run prints its lambda calls, so number and order are compared.
internal static class WrapperTracePrograms
{
    private const string Support = """

        static class T
        {
            private static readonly StringBuilder Trace = new();
            private static int _calls;
            private static int _fails;

            public static bool P(int link, int x) => Called("p", link, x) % 2 != 0;

            public static int F(int link, int x) => Called("f", link, x) + 1;

            private static int Called(string name, int link, int x)
            {
                Trace.Append(name).Append(link).Append(':').Append(x).Append(' ');
                return ++_calls == _fails ? throw new InvalidOperationException("armed") : x;
            }

            // A run that fails is followed by one that does not: the site has to answer as on its first call.
            public static void Run(string name, Func<object> go)
            {
                foreach (var fails in new[] { 0, 1, 0, 2, 5, 0 })
                {
                    Trace.Clear();
                    _calls = 0;
                    _fails = fails;
                    string outcome;
                    try { outcome = Show(go()); }
                    catch (Exception e) { outcome = e.GetType().Name + " " + (e as ArgumentException)?.ParamName; }
                    Console.WriteLine(name + " " + fails + " " + outcome + " | " + Trace);
                }
            }

            private static string Show(object value) =>
                value is IEnumerable<int> values ? "[" + string.Join(",", values) + "]" : value.ToString()!;
        }
        """;

    public static readonly string[] Collected = ["Count()", "Sum()", "ToList()"];

    // The roots are the variables a chain starts from: a and list are declared here, any other by the caller.
    public static string Source(
        IEnumerable<string> chains,
        IReadOnlyList<string> terminals,
        IReadOnlyList<string>? roots = null,
        string declared = "",
        string types = "")
    {
        var text = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n");
        text.Append("using System.Text;\n\n");
        text.Append("int[] b = { 21, 22 };\nvar l = new List<int> { 31, 32, 33 };\nint[] e = { };\n");
        text.Append("foreach (var a in new[] { new int[] { }, new[] { 3 }, new[] { 3, 4, 5, 6, 7 } })\n{\n");
        text.Append("    var list = new List<int>(a);\n").Append(declared);
        foreach (var chain in chains)
        {
            foreach (var root in roots ?? ["a", "list"])
            {
                foreach (var terminal in terminals)
                {
                    var call = root + string.Concat(chain.Select(Link)) + "." + terminal;
                    text.Append("    T.Run(\"" + root + " " + chain + " " + terminal + "\", () => " + call + ");\n");
                }
            }
        }

        return text.Append("}\n").Append(Support).Append(types).ToString();
    }

    private static readonly Dictionary<char, string> Fixed = new()
    {
        { 'K', ".Skip(1)" },
        { 'T', ".Take(2)" },
        { 'Z', ".Take(0)" },
        { 'C', ".Concat(b)" },
        { 'L', ".Concat(l)" },
        { 'E', ".Concat(e)" },
    };

    private static string Link(char letter, int link) => letter switch
    {
        'W' => ".Where(x => T.P(" + link + ", x))",
        'S' => ".Select(x => T.F(" + link + ", x))",
        'A' => ".Append(" + (100 + link) + ")",
        'P' => ".Prepend(" + (200 + link) + ")",
        _ => Fixed[letter],
    };
}
