// Fresh-process rows of single chains, each written fluent and as static System.Linq calls on element types of its own.
using System.Globalization;

namespace LinqLite.Integration.Tests;

internal sealed record ChainRow(
    string Name,
    string Element,
    string Root,
    int Length,
    int More,
    params string[] Links)
{
    public bool Generic => Root is "range" or "repeat";
}

internal static class ChainFirstCallPrograms
{
    public const string GeneratedFirst = "|generated-first";

    public const string LinqFirst = "|linq-first";

    private const string Shared = """
        static class Sink
        {
            public static object? Value { get; set; }
            public static long Number { get; set; }
        }

        sealed class Own<T> : List<T>
        {
            public Own(IEnumerable<T> items) : base(items) { }
        }

        sealed class Watched<T> : IList<T>
        {
            private readonly T[] _items;

            public Watched(T[] items) => _items = items;

            public T this[int index] { get => _items[index]; set => _items[index] = value; }

            public int Count => _items.Length;

            public bool IsReadOnly => true;

            public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)_items).GetEnumerator();

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

            public bool Contains(T item) => Array.IndexOf(_items, item) >= 0;

            public int IndexOf(T item) => Array.IndexOf(_items, item);

            public void CopyTo(T[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

            public void Add(T item) => throw new NotSupportedException();

            public void Clear() => throw new NotSupportedException();

            public void Insert(int index, T item) => throw new NotSupportedException();

            public bool Remove(T item) => throw new NotSupportedException();

            public void RemoveAt(int index) => throw new NotSupportedException();
        }


        """;

    public static (List<string> Names, int Sites, string Source) Source(IReadOnlyList<ChainRow> chains)
    {
        var names = new List<string>();
        var rows = new List<string> { Shared };
        var sites = 0;
        foreach (var order in new[] { GeneratedFirst, LinqFirst })
        {
            foreach (var chain in chains)
            {
                rows.Add(Row(names.Count, chain, order == GeneratedFirst));
                names.Add(chain.Name + order);
                sites += chain.Links.Length + (chain.Generic ? 1 : 0);
            }
        }

        return (names, sites, SegmentedRowProcesses.Program(names, rows, pooled: true, block: chains.Count));
    }

    private static string Row(int index, ChainRow chain, bool generatedFirst)
    {
        var (g, l, declared) = chain.Element switch
        {
            "int" => ("int", "int", string.Empty),
            "string" => ("string", "string", string.Empty),
            "struct" => ("G" + index, "L" + index, "readonly record struct G" + index + "(int Id);\n"
                + "readonly record struct L" + index + "(int Id);\n"),
            _ => ("G" + index, "L" + index, "sealed record G" + index + "(int Id);\n"
                + "sealed record L" + index + "(int Id);\n"),
        };
        var generated = "        var first = Cost.Of(() => " + Call(chain, "Fused", g, "g") + ");\n";
        var linq = "        var firstLinq = Cost.Of(() => " + Call(chain, "Linq", l, "l") + ");\n";
        return declared + "\nstatic class Row" + index + "\n{\n"
            + Method(chain, "Fused", g, "items" + Fluent(chain))
            + Method(chain, "Linq", l, Nested(chain))
            + "    public static void Run(string name, bool print)\n    {\n"
            + Data(chain, g, "g") + Data(chain, l, "l")
            + (generatedFirst ? generated + linq : linq + generated)
            + "        var again = Cost.Of(() => " + Call(chain, "Fused", g, "g") + ");\n"
            + "        var againLinq = Cost.Of(() => " + Call(chain, "Linq", l, "l") + ");\n"
            + "        if (print) Console.WriteLine(string.Join('|', name, first, firstLinq, again, againLinq));\n"
            + "    }\n}\n\n";
    }

    private static string Fluent(ChainRow chain) => string.Concat(chain.Links.Select(link => "." + link));

    private static string Source(ChainRow chain) => chain.Root switch
    {
        "range" => "Enumerable.Range(0, " + Text(chain.Length) + ")",
        "repeat" => "Enumerable.Repeat(0, " + Text(chain.Length) + ")",
        _ => "items",
    };

    private static string Nested(ChainRow chain) => chain.Links.Aggregate(
        Source(chain),
        (source, link) =>
        {
            var open = link.IndexOf('(', StringComparison.Ordinal);
            var arguments = link[(open + 1)..^1];
            return "Enumerable." + link[..open] + "(" + source + (arguments.Length == 0 ? string.Empty : ", ")
                + arguments + ")";
        });

    private static string Method(ChainRow chain, string name, string element, string body)
    {
        var type = chain.Generic ? "T" : element;
        var result = chain.Links[^1] switch
        {
            "ToList()" => "List<" + type + ">",
            "ToArray()" => type + "[]",
            var last when last.StartsWith("ToDictionary", StringComparison.Ordinal) =>
                "Dictionary<" + type + ", " + type + ">",
            _ => "int",
        };
        var root = chain.Generic ? string.Empty : RootType(chain.Root, type) + " items, ";
        var fluent = name == "Fused" && chain.Generic ? Source(chain) + Fluent(chain) : body;
        return "    static " + result + " " + name + (chain.Generic ? "<T>(" : "(") + root + type + " item, " + type
            + "[] more, " + type + "[] empty, List<" + type + "> own, Func<int, " + type + "> convert) =>\n        "
            + fluent + ";\n\n";
    }

    private static string RootType(string root, string element) => root switch
    {
        "array" => element + "[]",
        "list" => "List<" + element + ">",
        "ilist" => "IList<" + element + ">",
        "icollection" => "ICollection<" + element + ">",
        _ => "Watched<" + element + ">",
    };

    private static string Data(ChainRow chain, string element, string side)
    {
        var make = chain.Element switch
        {
            "int" => "k",
            "string" => "k.ToString()",
            _ => "new " + element + "(k)",
        };
        var items = chain.Root switch
        {
            "list" => "new List<" + element + ">(" + side + "Array)",
            "ilist" or "icollection" or "watched" => "new Watched<" + element + ">(" + side + "Array)",
            _ => side + "Array",
        };
        var held = chain.Generic ? string.Empty
            : "        " + RootType(chain.Root, element) + " " + side + "Items = " + items + ";\n";
        return "        Func<int, " + element + "> " + side + "Make = static k => " + make + ";\n"
            + Filled(element, side, "Array", 0, chain.Length)
            + Filled(element, side, "More", 2000, chain.More)
            + "        var " + side + "Empty = new " + element + "[0];\n"
            + "        List<" + element + "> " + side + "Own = new Own<" + element + ">(" + side + "More);\n"
            + "        var " + side + "Item = " + side + "Make(1000);\n" + held;
    }

    private static string Filled(string element, string side, string name, int from, int length) =>
        "        var " + side + name + " = new " + element + "[" + Text(length) + "];\n"
        + "        for (var i = 0; i < " + Text(length) + "; i++) " + side + name + "[i] = " + side + "Make("
        + Text(from) + " + i);\n";

    private static string Call(ChainRow chain, string method, string element, string side)
    {
        var sink = chain.Links[^1] is "Count()" or "Sum()" ? "Sink.Number = " : "Sink.Value = ";
        var root = chain.Generic ? string.Empty : side + "Items, ";
        var generic = chain.Generic ? "<" + element + ">" : string.Empty;
        return sink + method + generic + "(" + root + side + "Item, " + side + "More, " + side + "Empty, " + side
            + "Own, " + side + "Make)";
    }

    private static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);
}
