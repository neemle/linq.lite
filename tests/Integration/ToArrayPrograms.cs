namespace LinqLite.Integration.Tests;

internal static class ToArrayPrograms
{
    public static readonly string[] Chains = ["W", "S", "WW", "WS", "SW", "SS", "WSW", "SWS", "WSS", "SSS"];

    public static readonly string[] Roots = ["array", "list"];

    public static readonly int[] Lengths = [0, 1, 2, 5, 40];

    public static readonly string[] Typed =
    [
        "a.Select(x => T.Text(x)).ToArray()",
        "a.Where(x => T.W(0, x)).Select(x => T.Text(x)).ToArray()",
        "a.Select(x => T.Box(x)).Where(b => b.Number % 2 == 0).ToArray()",
        "a.Select(x => T.Box(x)).Select(b => (int?)b.Number).ToArray()",
        "a.Where(x => T.W(0, x)).Select(x => new[] { x, x }).ToArray()",
        "a.Select(x => (x, T.Text(x))).Where(p => p.x % 2 == 1).ToArray()",
        "a.Select(x => (object)T.Text(x)).ToArray()",
    ];

    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    public static string Helpers => """
        sealed class Box
        {
            public Box(int number) => Number = number;

            public int Number { get; }

            public override string ToString() => "Box" + Number;
        }

        static class T
        {
            public static bool W(int stage, int x)
            {
                Console.WriteLine("w" + stage + ":" + x);
                return x % 3 != 0;
            }

            public static int S(int stage, int x)
            {
                Console.WriteLine("s" + stage + ":" + x);
                return x * 3 + stage;
            }

            public static string Text(int x)
            {
                Console.WriteLine("t:" + x);
                return "s" + x;
            }

            public static Box Box(int x)
            {
                Console.WriteLine("b:" + x);
                return new Box(x);
            }
        }
        """;

    public static string Source(string root, int length, IEnumerable<string> expressions) =>
        Header + Declaration(root, length)
        + string.Concat(expressions.Select((expression, index) => "{\n" + Site(expression, "a", index) + "}\n"))
        + "\n" + Helpers;

    public static string Expression(string chain, string root, string terminal = "ToArray()")
    {
        var expression = new System.Text.StringBuilder(root);
        for (var stage = 0; stage < chain.Length; stage++)
        {
            expression.Append(chain[stage] == 'W'
                ? ".Where(x => T.W(" + stage + ", x))"
                : ".Select(x => T.S(" + stage + ", x))");
        }

        return expression.Append('.').Append(terminal).ToString();
    }

    public static string Site(string expression, string root, int index) =>
        "Console.WriteLine(\"site " + index + "\");\n"
        + "var result = " + expression + ";\n"
        + "Console.WriteLine(result.GetType() + \" \" + result.Length + \" \" + string.Join(\",\", result));\n"
        + "var again = " + expression + ";\n"
        + "Console.WriteLine(\"independent \" + (result.Length == 0 || !ReferenceEquals(result, again)));\n"
        + "Console.WriteLine(\"alias \" + ReferenceEquals(result, " + root + "));\n"
        + "Console.WriteLine(\"source \" + string.Join(\",\", " + root + "));\n";

    public static string Declaration(string root, int length)
    {
        var items = string.Join(", ", Enumerable.Range(1, length));
        return root == "array"
            ? "int[] a = { " + items + " };\n"
            : "List<int> a = new() { " + items + " };\n";
    }
}
