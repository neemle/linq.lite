// Consumer programs with chains around the product's limit: one chain per method, on the line marked with its index.
using System.Globalization;
using System.Text;
using LinqLite.Generator;

namespace LinqLite.Integration.Tests;

internal static class ChainLimitPrograms
{
    public const int Limit = ChainLimit.CallsBeforeTheLast;

    private const int Far = 8 * Limit;

    public const string Within = "/*within*/";

    public const string Query = "/*query*/";

    public const string Unlisted = "/*unlisted*/";

    public const string Foreign = "/*foreign*/";

    public const string ForeignRoot = "/*foreign root*/";

    private const string Marker = "/*chain ";

    private const string Support = """
        static class T
        {
            public static int Calls;

            public static long Trace;

            public static bool Keep<TItem>(int link, TItem item)
            {
                Note(link, item);
                return (link + item!.GetHashCode()) % 251 != 0;
            }

            public static TItem Map<TItem>(int link, TItem item)
            {
                Note(link, item);
                return item;
            }

            public static void Run(string name, Func<object> chain)
            {
                Calls = 0;
                Trace = 0;
                try
                {
                    var result = chain();
                    Console.WriteLine(name + " " + result + " " + Calls + " " + Trace);
                }
                catch (Exception e)
                {
                    var parameter = (e as ArgumentException)?.ParamName;
                    Console.WriteLine(name + " " + e.GetType().Name + " " + parameter + " " + Calls + " " + Trace);
                }
            }

            private static void Note<TItem>(int link, TItem item)
            {
                Calls++;
                Trace = unchecked((Trace * 31) + (link * 1009L) + item!.GetHashCode());
            }
        }

        readonly struct Own
        {
            public Own Where(Func<int, bool> predicate) => this;

            public int Count() => 7;
        }

        static class OwnLinks
        {
            public static int[] Where(this int[] items, int least) => items;
        }

        sealed class Grown : List<int>
        {
            public Grown Where(int least) => this;
        }
        """;

    private static readonly ChainLimitShape[] Shapes =
    [
        new("W", false, false, ChainLimitEnd.Terminal),
        new("S", true, false, ChainLimitEnd.Terminal),
        new("WS", false, true, ChainLimitEnd.Terminal),
        new("W", true, true, ChainLimitEnd.NoTerminal),
        new("S", false, false, ChainLimitEnd.NoTerminal),
        new("WS", true, false, ChainLimitEnd.NoTerminal),
        new("W", false, true, ChainLimitEnd.OutsideTable),
        new("S", true, true, ChainLimitEnd.OutsideTable),
        new("WS", false, false, ChainLimitEnd.OutsideTable),
    ];

    public static IReadOnlyList<ChainLimitSite> Sites { get; } =
    [
        .. Shapes.SelectMany(shape => new[] { Limit + 1, Far }.Select(calls => new ChainLimitSite(shape, calls))),
        .. Shapes.Take(6).SelectMany(shape => new[] { Limit - 1, Limit }
            .Select(calls => new ChainLimitSite(shape, calls))),
        new(new("KT", false, false, ChainLimitEnd.Terminal), Limit + 1),
        new(new("KT", true, false, ChainLimitEnd.Terminal), Far),
        new(new("N", false, true, ChainLimitEnd.Terminal), Limit + 1),
        new(new("N", true, true, ChainLimitEnd.Terminal), Limit + 1),
        new(new("N", true, true, ChainLimitEnd.Terminal), Limit),
    ];

    public static string Matrix()
    {
        var run = new StringBuilder();
        var methods = new StringBuilder();
        for (var index = 0; index < Sites.Count; index++)
        {
            var name = "C" + index.ToString(CultureInfo.InvariantCulture);
            run.Append("Chains.").Append(name).Append("();\n");
            methods.Append(Method(name, index, Sites[index]));
        }

        return run + Others() + "static class Chains\n{\n" + methods + "}\n\n" + Support + Named();
    }

    public static string Single(string before, string link = "N") =>
        "Body(new[] { 1, 2, 3 });\n" + before + "\nstatic void Body<TItem>(TItem[] data) => Console.WriteLine(data"
            + Links(link, Limit + 1) + ".Count());\n\n" + Support + Named();

    public static IReadOnlyList<int> LinesMarked(string program, string marker) =>
    [
        .. program.Split('\n').Select((text, line) => (Text: text, Line: line + 1))
            .Where(row => row.Text.Contains(marker, StringComparison.Ordinal))
            .Select(row => row.Line),
    ];

    public static int LineOf(string program, int site) => LinesMarked(program, Marker + site + "*/").Single();

    public static string Links(string pattern, int count) => string.Concat(
        Enumerable.Range(0, count).Select(link => Link(pattern[link % pattern.Length], link)));

    private static string Link(char kind, int link) => kind switch
    {
        'W' => ".Where(x => T.Keep(" + link + ", x))",
        'S' => ".Select(x => T.Map(" + link + ", x))",
        'K' => ".Skip(0)",
        'D' => ".Select(x => new[] { x })",
        'N' => ".Select(x => new N" + link + "())",
        _ => ".Take(100)",
    };

    private static string Named() => "\n" + string.Concat(Enumerable.Range(0, Limit + 1)
        .Select(link => "sealed class N" + link.ToString(CultureInfo.InvariantCulture) + ";\n"));

    private static string Method(string name, int index, ChainLimitSite site)
    {
        var shape = site.Shape;
        var chain = "source" + Links(shape.Links, site.Calls) + shape.End switch
        {
            ChainLimitEnd.Terminal => ".Count()",
            ChainLimitEnd.OutsideTable => ".CountBy(x => 0)",
            _ => Links(shape.Links, 1),
        };
        var value = shape.End == ChainLimitEnd.Terminal ? "chain" : "string.Join(\",\", chain)";
        var element = shape.Generic ? "TItem" : "int";
        var type = shape.List ? "List<" + element + ">" : element + "[]";
        var argument = shape.List ? "new List<int> { 1, 2, 3 }" : "new int[] { 1, 2, 3 }";
        var generic = shape.Generic ? "<TItem>" : string.Empty;
        return "    public static void " + name + "() => T.Run(\"" + name + "\", () => Body" + name + "(" + argument
            + "));\n\n    private static object Body" + name + generic + "(" + type + " source)\n    {\n"
            + "        var chain = " + chain + "; " + Marker + index + "*/\n        return " + value + ";\n    }\n\n";
    }

    private static string Others()
    {
        var wheres = Links("W", Limit + 1);
        var plain = string.Concat(Enumerable.Repeat(".Where(x => x > 0)", Limit + 1));
        var own = string.Concat(Enumerable.Repeat(".Where(1)", Limit + 1));
        return "int[] data = [1, 2, 3];\nint[]? none = null;\n"
            + "T.Run(\"null source\", () => none!" + wheres + ".Count()); " + Within + "\n"
            + "T.Run(\"null source within\", () => none!" + Links("W", Limit) + ".Count()); " + Within + "\n"
            + "T.Run(\"null lambda\", () => data" + wheres + ".Where((Func<int, bool>)null!).Count()); " + Within + "\n"
            + "T.Run(\"throwing lambda\", () => data" + wheres + ".Select(x => x / (x - 2)).Count()); " + Within + "\n"
            + "T.Run(\"query root\", () => (from x in data select x)" + wheres + ".Count()); " + Query + "\n"
            + "T.Run(\"own fluent\", () => new Own()" + plain + ".Count()); " + Unlisted + "\n"
            + "T.Run(\"queryable\", () => data.AsQueryable()" + plain + ".Count()); " + Unlisted + "\n"
            + "T.Run(\"queryable list\", () => data.AsQueryable()" + plain + ".ToList().Count); " + ForeignRoot + "\n"
            + "T.Run(\"own list\", () => new Grown { 1 }" + own + ".ToList().Count); " + Foreign + "\n"
            + "T.Run(\"own first\", () => new Grown { 1 }.Where(1)" + plain + ".Count()); " + Foreign + "\n"
            + "T.Run(\"own links\", () => data" + own + ".ToList().Count); " + Foreign + "\n\n";
    }
}
