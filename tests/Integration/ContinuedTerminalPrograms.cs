// Programs that use the result of every terminal further, one statement for each form of continuation.
namespace LinqLite.Integration.Tests;

internal static class ContinuedTerminalPrograms
{
    private const string Where = "v.Where(x => Log.P(x))";

    private const string Usings =
        "#nullable disable\nusing System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Support = """
        class Box(int value)
        {
            public int Extra = value + 100;

            public int Value => value;

            public int Twice() => value * 2;

            public int Plus(int other) => value + other;

            public override string ToString() => "box" + value;
        }

        static class Log
        {
            public static bool P(Box x) { Console.WriteLine("p" + x.Value); return x.Value % 2 == 1; }

            public static bool Q(Box x) { Console.WriteLine("q" + x.Value); return x.Value > 1; }

            public static int Arg(int value) { Console.WriteLine("arg" + value); return value; }

            public static T Head<T>(IReadOnlyList<T> items)
            {
                Console.WriteLine("head");
                return items.Count > 0 ? items[0] : default;
            }

            public static bool Kept<T>(T x) { Console.WriteLine("k" + x); return x.ToString() != "1"; }

            public static void Text(Func<string> read) => Console.WriteLine(read());

            public static void Number(Func<int> read) => Console.WriteLine(read());

            public static void Array<T>(Func<T[]> read) => Console.WriteLine(string.Join(",", read()));

            public static void Fail(Exception e) => Console.WriteLine(e.GetType().FullName + ": " + e.Message);
        }

        static class Extensions
        {
            public static int Doubled(this int value) => value * 2;

            public static bool Flipped(this bool value) => !value;

            public static string Joined<T>(this List<T> items) => string.Join(",", items);

            public static int Tripled(this Box box) => box.Value * 3;

            public static int Total<T>(this T[] row) => row.Length * 10;
        }
        """;

    private static readonly string[] Numbers =
    [
        "Console.WriteLine({0}.ToString());",
        "Console.WriteLine({0}.CompareTo(Log.Arg(2)));",
        "Log.Text({0}.ToString);",
        "Console.WriteLine({0}.Doubled());",
    ];

    private static readonly string[] Flags =
    [
        "Console.WriteLine({0}.ToString());",
        "Console.WriteLine({0}.CompareTo(Log.Arg(1) > 0));",
        "Log.Text({0}.ToString);",
        "Console.WriteLine({0}.Flipped());",
    ];

    private static readonly string[] Lists =
    [
        "Console.WriteLine({0}.ToString());",
        "Console.WriteLine({0}.IndexOf(Log.Head(v)));",
        "{0}.ForEach(x => Console.WriteLine(\"each \" + x));",
        "Console.WriteLine({0}.Count);",
        "Console.WriteLine({0}.Capacity);",
        "Log.Array({0}.ToArray);",
        "Console.WriteLine({0}.Joined());",
    ];

    private static readonly string[] Boxes =
    [
        "Console.WriteLine({0}.ToString());",
        "Console.WriteLine({0}.Plus(Log.Arg(2)));",
        "Console.WriteLine({0}.Value);",
        "Console.WriteLine({0}.Extra);",
        "Log.Number({0}.Twice);",
        "Console.WriteLine({0}.Tripled());",
    ];

    private static readonly string[] Rows =
    [
        "Console.WriteLine({0}.Length);",
        "Console.WriteLine({0}.ToString());",
        "Console.WriteLine({0}.GetValue(Log.Arg(0)));",
        "Log.Text({0}.ToString);",
        "Console.WriteLine({0}.Total());",
    ];

    public static readonly string[] Terminals =
    [
        "Count()", "Sum()", "ToList()", "Count(x => Log.Q(x))", "Any(x => Log.Q(x))", "All(x => Log.Q(x))",
        "Any()", "First()", "FirstOrDefault()", "Last()", "LastOrDefault()",
    ];

    public static readonly string[] ElementTerminals = ["First()", "FirstOrDefault()", "Last()", "LastOrDefault()"];

    public static string Chain(string terminal)
    {
        var name = terminal[..terminal.IndexOf('(')];
        return name == "Sum" ? "Where.Select.Sum" : "Where." + name;
    }

    public static (string Source, string[] Chains) Over(string terminal, bool overList, bool generic)
    {
        var prefix = terminal == "Sum()" ? Where + ".Select(x => x.Value)" : Where;
        var chain = prefix + "." + terminal;
        var statements = Continuations(terminal).Select(form => Guarded(form, chain)).ToList();
        var chains = Enumerable.Repeat(Chain(terminal), statements.Count).ToList();
        if (terminal == "ToList()")
        {
            statements.Add(Guarded("Console.WriteLine({0}.Where(x => Log.Q(x)).Count());", chain));
            statements.Add(Guarded("Console.WriteLine({0}.Select(x => x.Value).ToList().Count);", chain));
            chains.AddRange(["Where.ToList", "Where.Count", "Where.ToList", "Select.ToList"]);
        }

        var type = generic ? "T" : "Box";
        var parameter = (overList ? "List<" + type + ">" : type + "[]") + " v";
        var method = generic ? "Run<T>(" + parameter + ") where T : Box" : "Run(" + parameter + ")";
        var runs = Runs(overList, "Box", ["new(1), new(2), new(3), new(4)", "", "new(2)", "new(3), new(5)"]);
        return (Program(runs, method, statements), [.. chains]);
    }

    public static (string Source, string[] Chains) OverRows(string terminal, bool overList, bool generic)
    {
        var chain = "v.Where(x => x.Total() > 10)." + terminal;
        var statements = Rows.Select(form => Guarded(form, chain)).ToList();
        statements.Add(Guarded("Console.WriteLine({0}.Where(x => Log.Kept(x)).Count());", chain));
        statements.Add(Guarded("Console.WriteLine({0}.Where(x => Log.Kept(x)).ToList().Count);", chain));
        var chains = Enumerable.Repeat(Chain(terminal), statements.Count).Concat(["Where.Count", "Where.ToList"]);
        var element = generic ? "T[]" : "int[]";
        var parameter = (overList ? "List<" + element + ">" : element + "[]") + " v";
        var method = generic ? "Run<T>(" + parameter + ")" : "Run(" + parameter + ")";
        var runs = Runs(overList, "int[]", ["new[] { 1 }, new[] { 2, 3 }, new[] { 4, 1, 6 }", "", "new[] { 1 }"]);
        return (Program(runs, method, statements), [.. chains]);
    }

    private static string[] Continuations(string terminal) => terminal[..terminal.IndexOf('(')] switch
    {
        "Sum" or "Count" => Numbers,
        "Any" or "All" => Flags,
        "ToList" => Lists,
        _ => Boxes,
    };

    private static string Guarded(string form, string chain) =>
        "try { " + form.Replace("{0}", chain) + " } catch (Exception e) { Log.Fail(e); }";

    private static string Runs(bool overList, string element, string[] contents) => string.Join(
        "\n",
        contents.Append(contents[0]).Select(items => overList
            ? "G.Run(new List<" + element + "> { " + items + " });"
            : "G.Run(new " + element + "[] { " + items + " });"));

    private static string Program(string runs, string method, IEnumerable<string> statements) =>
        Usings + runs + "\n\nstatic class G\n{\n    public static void " + method + "\n    {\n        "
        + string.Join("\n        ", statements) + "\n    }\n}\n\n" + Support + "\n";
}
