namespace LinqLite.Integration.Tests;

internal static class ListChainPrograms
{
    public static readonly string[] Names =
    [
        "WhereCount", "SelectCount", "WhereSelectSum", "WhereWhereCount", "WhereToList", "SelectToList",
        "WhereSelectToList", "SelectWhereCount", "SelectWhereSum", "SelectWhereToList", "WhereSelectWhereCount",
        "SelectWhereSelectToList", "WhereSelectWhereSelectSum",
    ];

    public static readonly int[] Lengths = [0, 1, 5];

    private static readonly Dictionary<string, string> Chains = new()
    {
        ["WhereCount"] = "Where.Count",
        ["SelectCount"] = "Select.Count",
        ["WhereSelectSum"] = "Where.Select.Sum",
        ["WhereWhereCount"] = "Where.Where.Count",
        ["WhereToList"] = "Where.ToList",
        ["SelectToList"] = "Select.ToList",
        ["WhereSelectToList"] = "Where.Select.ToList",
        ["SelectWhereCount"] = "Select.Where.Count",
        ["SelectWhereSum"] = "Select.Where.Sum",
        ["SelectWhereToList"] = "Select.Where.ToList",
        ["WhereSelectWhereCount"] = "Where.Select.Where.Count",
        ["SelectWhereSelectToList"] = "Select.Where.Select.ToList",
        ["WhereSelectWhereSelectSum"] = "Where.Select.Where.Select.Sum",
    };

    private static readonly Dictionary<string, string> Statements = new()
    {
        ["WhereCount"] = "Console.WriteLine(a.Where(x => T.P(x)).Count());",
        ["SelectCount"] = "Console.WriteLine(a.Select(x => T.F(x)).Count());",
        ["WhereSelectSum"] = "Console.WriteLine(a.Where(x => T.P(x)).Select(x => T.F(x)).Sum());",
        ["WhereWhereCount"] = "Console.WriteLine(a.Where(x => T.P(x)).Where(x => T.Q(x)).Count());",
        ["WhereToList"] = "Console.WriteLine(string.Join(\",\", a.Where(x => T.P(x)).ToList()));",
        ["SelectToList"] = "Console.WriteLine(string.Join(\",\", a.Select(x => T.F(x)).ToList()));",
        ["WhereSelectToList"] =
            "Console.WriteLine(string.Join(\",\", a.Where(x => T.P(x)).Select(x => T.F(x)).ToList()));",
        ["SelectWhereCount"] = "Console.WriteLine(a.Select(x => T.F(x)).Where(x => T.Q(x)).Count());",
        ["SelectWhereSum"] = "Console.WriteLine(a.Select(x => T.F(x)).Where(x => T.Q(x)).Sum());",
        ["SelectWhereToList"] =
            "Console.WriteLine(string.Join(\",\", a.Select(x => T.F(x)).Where(x => T.Q(x)).ToList()));",
        ["WhereSelectWhereCount"] =
            "Console.WriteLine(a.Where(x => T.P(x)).Select(x => T.F(x)).Where(x => T.Q(x)).Count());",
        ["SelectWhereSelectToList"] =
            "Console.WriteLine(string.Join(\",\", "
            + "a.Select(x => T.F(x)).Where(x => T.Q(x)).Select(x => T.F(x)).ToList()));",
        ["WhereSelectWhereSelectSum"] =
            "Console.WriteLine("
            + "a.Where(x => T.P(x)).Select(x => T.F(x)).Where(x => T.Q(x)).Select(x => T.F(x)).Sum());",
    };

    public static string Source(string name, int length) =>
        Wrap("List<int> a = new() { " + Items(length) + " };", Statement(name));

    // Every chain over a list and then over an array, as one program.
    public static string Every(int length) =>
        Wrap(
            EveryOver("List<int> a = new() { " + Items(length) + " };"),
            EveryOver("int[] a = { " + Items(length) + " };"));

    // Every chain over a list, in a public method of a class library.
    public static string Library(int length) =>
        Wrap(string.Empty, "public static class Shared\n{\npublic static void Run()\n"
            + EveryOver("List<int> a = new() { " + Items(length) + " };") + "\n}");

    // The application over that library: it calls it and then runs one chain of its own.
    public static string Caller(string name, int length) =>
        Wrap("Shared.Run();\nList<int> a = new() { " + Items(length) + " };", Statement(name));

    public static string Wrap(string declaration, string statement) =>
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n" + declaration + "\n" + statement
        + "\n\n" + Tracing;

    public static string Chain(string name) => Text(Chains, name);

    public static int Links(string name) => Chain(name).Split('.').Length;

    public static bool IsToList(string name) => name.EndsWith("ToList", StringComparison.Ordinal);

    private static string Items(int length) => string.Join(", ", Enumerable.Range(1, length));

    private static string EveryOver(string declaration) =>
        "{\n" + declaration + "\n" + string.Join("\n", Names.Select(Statement)) + "\n}";

    private static string Statement(string name) => Text(Statements, name);

    private static string Text(Dictionary<string, string> table, string name) =>
        table.TryGetValue(name, out var text) ? text : throw new ArgumentOutOfRangeException(nameof(name));

    private const string Tracing = """
        static class T
        {
            public static bool P(int x) { Console.WriteLine("p" + x); return x % 2 == 1; }
            public static bool Q(int x) { Console.WriteLine("q" + x); return x > 1; }
            public static int F(int x) { Console.WriteLine("f" + x); return x * 3; }
        }
        """;
}
