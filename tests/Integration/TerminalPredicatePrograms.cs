namespace LinqLite.Integration.Tests;

internal static class TerminalPredicatePrograms
{
    public const string Tracing = """
        static class T
        {
            public static bool P(int x) { Console.WriteLine("p" + x); return x % 2 == 1; }
            public static bool Q(int x) { Console.WriteLine("q" + x); return x > 1; }
            public static bool R(int x) { Console.WriteLine("r" + x); return x > 4; }
            public static int F(int x) { Console.WriteLine("f" + x); return x * 3; }
        }
        """;

    public static readonly (string Name, string Chain, int Links)[] Chains =
    [
        ("where", "a.Where(x => T.P(x)).TERMINAL(x => T.R(x))", 2),
        ("select", "a.Select(x => T.F(x)).TERMINAL(x => T.R(x))", 2),
        ("where-select", "a.Where(x => T.P(x)).Select(x => T.F(x)).TERMINAL(x => T.R(x))", 3),
        ("select-where", "a.Select(x => T.F(x)).Where(x => T.Q(x)).TERMINAL(x => T.R(x))", 3),
        ("where-where", "a.Where(x => T.P(x)).Where(x => T.Q(x)).TERMINAL(x => T.R(x))", 3),
        ("select-select", "a.Select(x => T.F(x)).Select(x => T.F(x)).TERMINAL(x => T.R(x))", 3),
        ("four", "a.Where(x => T.P(x)).Select(x => T.F(x)).Where(x => T.Q(x)).Select(x => T.F(x))"
            + ".TERMINAL(x => T.R(x))", 5),
        ("group", "a.Where(T.P).Select(T.F).TERMINAL(T.R)", 3),
        ("group-select-where", "a.Select(T.F).Where(T.Q).TERMINAL(T.R)", 3),
    ];

    public static string Source(string root, string value, string chain, string terminal, string statement = "")
    {
        var call = chain.Replace("TERMINAL", terminal, StringComparison.Ordinal);
        return "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + root + " a = " + value + ";\n" + statement
            + "Console.WriteLine(" + call + ");\n\n" + Tracing;
    }

    public static string Value(string root, int length)
    {
        var items = string.Join(", ", Enumerable.Range(1, length));
        return root == "int[]" ? "{ " + items + " }" : "new() { " + items + " }";
    }
}
