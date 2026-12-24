using System.Text;

namespace LinqLite.Integration.Tests;

internal static class EarlyExitPrograms
{
    public static readonly string[] Terminals = ["Any", "First", "FirstOrDefault"];

    public static readonly string[] Flavours = ["P", "Q", "N", "B"];

    // One chain per partition state: K is a Skip, T a Take.
    private static readonly string[] Partitioned =
        ["KT", "SK", "KTW", "SKWS", "WK", "WST", "SWK", "KWKT", "WKW", "WKS", "WTSK"];

    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    public static IEnumerable<string> Chains(int longest)
    {
        IEnumerable<string> level = [string.Empty];
        for (var length = 1; length <= longest; length++)
        {
            level = [.. level.SelectMany(chain => new[] { chain + "W", chain + "S" })];
            foreach (var chain in level)
            {
                yield return chain;
            }
        }
    }

    public static string Closed(string root, int length, string terminal, bool nullable) =>
        Header + "#nullable " + (nullable ? "enable" : "disable") + "\n" + Declaration(root, length)
        + Statements(Chains(3), terminal, "a") + "#nullable enable\n\n" + Helpers;

    public static string Typed(string domain, string root, int length, bool nullable, string[]? terminals = null)
    {
        var items = string.Join(", ", Enumerable.Range(1, length).Select(number => Make(domain, number)));
        var declaration = root == "array"
            ? domain + "[] a = { " + items + " };\n"
            : "List<" + domain + "> a = new() { " + items + " };\n";
        var chains = Chains(2).Append("SWS").Concat(Partitioned);
        var statements = (terminals ?? Terminals).Select(terminal => Statements(chains, terminal, "a"));
        return Header + "#nullable " + (nullable ? "enable" : "disable") + "\n" + declaration
            + string.Concat(statements) + "#nullable enable\n\n" + Helpers;
    }

    public static string Generic(string terminal, bool nullable)
    {
        var domains = new (string Name, string Items)[]
        {
            ("int", "1, 2, 3"), ("string", "\"s1\", \"s2\", \"s3\""), ("Box", "new Box(1), new Box(2), new Box(3)"),
            ("int?", "1, 2, 3"), ("Tracked", "new Tracked(1), new Tracked(2), new Tracked(3)"),
        };
        var body = new StringBuilder();
        body.Append(Header).Append("#nullable ").Append(nullable ? "enable" : "disable").Append('\n');
        foreach (var (name, items) in domains)
        {
            body.Append("G.Run<").Append(name).Append(">(\"").Append(name).Append("\", new ").Append(name)
                .Append("[] { ").Append(items).Append(" });\n");
            body.Append("G.Run<").Append(name).Append(">(\"").Append(name).Append("0\", new ").Append(name)
                .Append("[] { });\n");
        }

        body.Append("\nstatic class G\n{\n    public static void Run<V>(string name, V[] a)\n    {\n");
        body.Append("        var l = new List<V>(a);\n");
        body.Append(Statements(Chains(3), terminal, "a").Replace("\n", "\n        "));
        body.Append("\n").Append(Statements(Chains(3), terminal, "l").Replace("\n", "\n        "));
        body.Append("\n    }\n}\n\n");
        return body.Append("#nullable enable\n\n").Append(Helpers).ToString();
    }

    private static string Declaration(string root, int length)
    {
        var items = string.Join(", ", Enumerable.Range(1, length));
        return root == "array" ? "int[] a = { " + items + " };\n" : "List<int> a = new() { " + items + " };\n";
    }

    private static string Make(string domain, int number) => domain switch
    {
        "string" => "\"s" + number + "\"",
        "Box" => "new Box(" + number + ")",
        "Tracked" => "new Tracked(" + number + ")",
        _ => number.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };

    private static string Statements(IEnumerable<string> chains, string terminal, string root)
    {
        var text = new StringBuilder();
        foreach (var chain in chains)
        {
            foreach (var flavour in Flavours)
            {
                var label = root + "." + chain + flavour + "." + terminal;
                var expression = root + string.Concat(chain.Select(letter => Link(letter, flavour))) + "."
                    + terminal + "()";
                text.Append("T.Reset();\ntry { Console.WriteLine(\"").Append(label).Append(" = \" + T.Show(")
                    .Append(expression).Append(")); }\ncatch (Exception e) { Console.WriteLine(\"").Append(label)
                    .Append(" ! \" + e.GetType().FullName + \": \" + e.Message); }\n");
            }
        }

        return text.ToString();
    }

    private static string Link(char letter, string flavour) => letter switch
    {
        'W' => ".Where(x => T.W" + flavour + "(x))",
        'K' => ".Skip(1)",
        'T' => ".Take(2)",
        _ => ".Select(x => T.F(x))",
    };

    private const string Helpers = """
        sealed class Box
        {
            public Box(int number) { Number = number; }
            public int Number { get; }
            public override string ToString() => "Box" + Number;
        }

        readonly struct Tracked
        {
            public Tracked(int number) { Number = number; }
            public int Number { get; }
            public override string ToString() => "Tracked" + Number;
        }

        static class T
        {
            private static int calls;
            public static void Reset() { calls = 0; }
            public static string Show(object? value) => value is null ? "null" : value.ToString()!;
            public static bool WP<V>(V x) { Console.WriteLine("p" + Show(x)); return true; }
            public static bool WQ<V>(V x) { Console.WriteLine("q" + Show(x)); return ++calls >= 2; }
            public static bool WN<V>(V x) { Console.WriteLine("n" + Show(x)); return false; }
            public static bool WB<V>(V x)
            {
                Console.WriteLine("b" + Show(x));
                if (++calls == 2) { throw new InvalidOperationException("boom"); }
                return false;
            }

            public static V F<V>(V x) { Console.WriteLine("f" + Show(x)); return x; }
        }
        """;
}
