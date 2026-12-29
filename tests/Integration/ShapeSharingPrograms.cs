namespace LinqLite.Integration.Tests;

internal static class ShapeSharingPrograms
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Data = """
        int[] a = { 1, 2, 3, 4, 5 };
        var list = new List<int> { 1, 2, 3, 4, 5 };
        var texts = new[] { "a", "bb", "ccc" };
        var limit = int.Parse("2");
        Func<int, bool> kept = x => x > 3;

        """;

    private const string Predicates = """

        static class T
        {
            public static bool Odd(int x) => x % 2 == 1;
        }

        """;

    private static readonly string[] GenericMethods = ["Big", "Other"];

    public static readonly (string Name, int Sites, string Statements)[] Shared =
    [
        ("two sites in one file", 2,
            "Console.WriteLine(a.Where(x => x > 1).Select(x => x * 2).First());\n"
            + "Console.WriteLine(a.Where(x => x > 2).Select(x => x * 3).First());\n"),
        ("lambda, method group, delegate variable and capturing lambda", 4,
            "Console.WriteLine(a.Where(x => x > 1).Count());\n"
            + "Console.WriteLine(a.Where(T.Odd).Count());\n"
            + "Console.WriteLine(a.Where(kept).Count());\n"
            + "Console.WriteLine(a.Where(x => x > limit).Count());\n"),
        ("generic methods with differently named type parameters", 2,
            "Console.WriteLine(G.Big(a, x => x > 1));\n"
            + "Console.WriteLine(G.Other(texts, x => x.Length > 1));\n"),
    ];

    public static readonly (string Name, string Statements)[] Apart =
    [
        ("array and list root",
            "Console.WriteLine(a.Where(x => x > 1).Count());\n"
            + "Console.WriteLine(list.Where(x => x > 2).Count());\n"),
        ("element type",
            "Console.WriteLine(a.Where(x => x > 1).Count());\n"
            + "Console.WriteLine(texts.Where(x => x.Length > 1).Count());\n"),
        ("operator order",
            "Console.WriteLine(a.Where(x => x > 1).Select(x => x * 2).Sum());\n"
            + "Console.WriteLine(a.Select(x => x * 2).Where(x => x > 1).Sum());\n"),
        ("terminal",
            "Console.WriteLine(a.Where(x => x > 1).Count());\n"
            + "Console.WriteLine(a.Where(x => x > 1).Sum());\n"),
        ("closed and generic site",
            "Console.WriteLine(a.Where(x => x > 1).Count());\n"
            + "Console.WriteLine(G.Big(a, x => x > 2));\n"),
    ];

    public static string Source(string statements) =>
        Header + Data + statements + Predicates + "static class G\n{\n" + string.Concat(GenericMethods
            .Where(name => statements.Contains("G." + name, StringComparison.Ordinal))
            .Select(name => "    public static int " + name
                + "<TItem" + name + ">(TItem" + name + "[] a, Func<TItem" + name
                + ", bool> p) => a.Where(p).Count();\n")) + "}\n";

    public static string Entry(params string[] classes) =>
        "using System;\n\n" + string.Concat(classes.Select(name =>
            "Console.WriteLine(" + name + ".Run(new[] { 1, 2, 3 }));\n"));

    public static string Chain(string name) =>
        "using System;\nusing System.Linq;\n\nclass " + name
        + "\n{\n    public static int Run(int[] a) => a.Where(x => x > 1).Count();\n}\n";
}
