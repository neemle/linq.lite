using System.Text;

namespace LinqLite.Integration.Tests;

internal static class ChainPrograms
{
    public static readonly string[] Names =
    [
        "WhereSelectSum", "WhereCount", "SelectCount", "WhereWhereCount",
        "SelectWhereCount", "SelectWhereSum", "WhereSelectWhereCount", "SelectWhereSelectSum",
    ];

    public static readonly int[] Lengths = [0, 1, 5];

    public static string Source(string name, int length) => Wrap(Array(length), Statement(name));

    public static string Wrap(string arrayLiteral, string statement) =>
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\nint[] a = " + arrayLiteral + ";\n"
            + statement + "\n\n" + Tracing;

    public static string Array(int length) => "{ " + string.Join(", ", Enumerable.Range(1, length)) + " }";

    public static int Links(string name) => name switch
    {
        "WhereSelectSum" or "WhereWhereCount" or "SelectWhereCount" or "SelectWhereSum" => 3,
        "WhereSelectWhereCount" or "SelectWhereSelectSum" => 4,
        _ => 2,
    };

    private static string Statement(string name) => name switch
    {
        "WhereSelectSum" => "Console.WriteLine(a.Where(x => T.P(x)).Select(x => T.F(x)).Sum());",
        "WhereCount" => "Console.WriteLine(a.Where(x => T.P(x)).Count());",
        "SelectCount" => "Console.WriteLine(a.Select(x => T.F(x)).Count());",
        "WhereWhereCount" => "Console.WriteLine(a.Where(x => T.P(x)).Where(x => T.Q(x)).Count());",
        "SelectWhereCount" => "Console.WriteLine(a.Select(x => T.F(x)).Where(x => T.Q(x)).Count());",
        "SelectWhereSum" => "Console.WriteLine(a.Select(x => T.F(x)).Where(x => T.Q(x)).Sum());",
        "WhereSelectWhereCount" =>
            "Console.WriteLine(a.Where(x => T.P(x)).Select(x => T.F(x)).Where(x => T.Q(x)).Count());",
        "SelectWhereSelectSum" =>
            "Console.WriteLine(a.Select(x => T.F(x)).Where(x => T.Q(x)).Select(x => T.F(x)).Sum());",
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    public static string Tracing => new StringBuilder()
        .AppendLine("static class T")
        .AppendLine("{")
        .AppendLine("    public static bool P(int x) { Console.WriteLine(\"p\" + x); return x % 2 == 1; }")
        .AppendLine("    public static bool Q(int x) { Console.WriteLine(\"q\" + x); return x > 1; }")
        .AppendLine("    public static int F(int x) { Console.WriteLine(\"f\" + x); return x * 3; }")
        .AppendLine("}")
        .AppendLine("static class H")
        .AppendLine("{")
        .AppendLine("    public static IEnumerable<int> Keep(IEnumerable<int> source) => source;")
        .AppendLine("}")
        .ToString();
}
