using System.Text;
using Microsoft.CodeAnalysis.CSharp;

namespace LinqLite.Integration.Tests;

// The consumer of the compile matrix: a broad set of chains, written in the syntax of C# 7.3 except the part that is
// added from C# 8 on, cut into programs of a bounded size so that one compilation at a time is held.
internal static class CompileMatrixCorpus
{
    private static readonly string[] Roots =
    [
        "Item[]", "List<Item>", "IReadOnlyList<Item>", "IList<Item>", "ICollection<Item>", "IReadOnlyCollection<Item>",
        "IEnumerable<Item>", "HashSet<Item>",
    ];

    // Every link takes and gives an Item, so any two follow each other and any terminal follows them.
    private static readonly string[] Links =
    [
        "Select(x => x)", "Where(x => x.Id > 0)", "Where((x, i) => i > 0)", "Select((x, i) => x)", "Skip(1)",
        "Take(2)", "SkipLast(1)", "TakeLast(2)", "SkipWhile(x => x.Id > 0)", "TakeWhile(x => x.Id > 0)",
        "Distinct()", "DistinctBy(x => x.Id)", "OrderBy(x => x.Id)",
        "OrderByDescending(x => x.Name).ThenBy(x => x.Stock)", "Select(x => x).Reverse()", "Append(a.First())",
        "Prepend(a.First())", "Concat(a)", "Concat(Array.Empty<Item>())", "Concat(new List<Item>())",
        "DefaultIfEmpty(new Item())", "Union(a)", "Intersect(a)", "Except(a)", "UnionBy(a, x => x.Id)",
        "ExceptBy(new[] { 1 }, x => x.Id)", "IntersectBy(new[] { 1 }, x => x.Id)", "Zip(a, (x, y) => x)",
        "Chunk(2).Select(c => c[0])", "SelectMany(x => x.Parts)", "SelectMany((x, i) => x.Parts)",
        "SelectMany(x => x.Parts, (x, y) => y)", "GroupBy(x => x.Id).Select(g => g.First())",
        "Join(a, x => x.Id, y => y.Id, (x, y) => x)", "GroupJoin(a, x => x.Id, y => y.Id, (x, ys) => x)",
        "LeftJoin(a, x => x.Id, y => y.Id, (x, y) => x)", "RightJoin(a, x => x.Id, y => y.Id, (x, y) => y)",
        "Cast<Item>()", "OfType<Item>()",
    ];

    private static readonly string[] Terminals =
    [
        "Count()", "Count(x => x.Id > 0)", "LongCount()", "Any()", "Any(x => x.Id > 0)", "All(x => x.Id > 0)",
        "First()", "First(x => x.Id > 0)", "FirstOrDefault()", "FirstOrDefault(x => x.Id > 0)", "Last()",
        "Last(x => x.Id > 0)", "LastOrDefault()", "Single()", "Single(x => x.Id > 0)", "SingleOrDefault()",
        "ElementAt(1)", "ElementAtOrDefault(1)", "Contains(new Item())", "Aggregate((l, r) => l)",
        "Aggregate(0, (t, x) => t + x.Id)", "Aggregate(0L, (t, x) => t + x.Big, t => t * 2)", "Sum(x => x.Id)",
        "Min(x => x.Stock)", "Max(x => x.Price)", "Average(x => x.Rate)", "Max()", "ToArray()", "ToList()",
        "ToHashSet()", "ToDictionary(x => x.Id)", "ToDictionary(x => x.Id, x => x.Name)",
        "SequenceEqual(a)", "MinBy(x => x.Stock)", "MaxBy(x => x.Price)",
    ];

    // The terminals crossed with every link over the two roots that keep their own storage.
    private static readonly string[] Core =
    [
        "Count()", "ToList()", "ToArray()", "First()", "Sum(x => x.Id)", "Any(x => x.Id > 0)", "ElementAt(1)",
        "Last()",
    ];

    // The links crossed with every root and every terminal.
    private static readonly string[] Few = ["", "Select(x => x)", "Where(x => x.Id > 0)", "Skip(1)"];

    private static readonly string[] Members =
        ["Id", "Big", "Stock", "Huge", "Weight", "Score", "Price", "Light", "Rate", "Cost"];

    // Chains that change the element, and the operators that stand apart, over the first three roots.
    private static readonly string[] Further =
    [
        "Select(x => x.Name).ToArray()", "Select(x => x.Stock).ToList()", "Select(x => x.Id).Contains(1)",
        "Select(x => new { x.Id }).ToList()", "Select(x => new { x.Id, x.Name }).Where(y => y.Id > 0).ToArray()",
        "Select(x => (x.Id, x.Name)).ToArray()", "Select(x => (First: x.Id, Last: x.Name)).First()",
        "Select(x => x.Parts).ToList()", "Select(x => x.Parts).SelectMany(p => p).Count()",
        "SelectMany(x => x.Name).ToArray()", "GroupBy(x => x.Id).Count()", "GroupBy(x => x.Name).ToList()",
        "GroupBy(x => x.Id, x => x.Name).First()", "GroupBy(x => x.Id, (k, g) => k + g.Count()).ToArray()",
        "GroupBy(x => x.Id, x => x.Name, (k, g) => g.Count()).Sum(x => x)", "Chunk(3).ToList()",
        "Index().ToList()", "CountBy(x => x.Id).ToArray()", "AggregateBy(x => x.Id, 0, (t, x) => t + 1).Count()",
        "Zip(a).Count()", "Order().ToList()", "OrderDescending().First()", "Shuffle().Count()",
        "Select(x => x.Id).OrderBy(x => x).ToArray()", "Select(x => x.Stock).Distinct().Max()",
        "Select(x => x.Stock).Append(1).Max()", "Skip(1).Select(x => x.Price).Max()",
        "Where(x => x.Id > 0).Min(x => x.Stock)", "Select(x => x.Id > 4 ? (int?)x.Id : null).Min()",
        "Join(a, x => x.Id, x => x.Id, (x, y) => y.Stock).Max()", "Cast<object>().ToList()",
        "OfType<object>().ToArray()", "Cast<IComparable>().Count()", "Where(x => a.Any(y => y.Id == x.Id)).Count()",
        "Select(x => x.Parts.Select(y => y.Id).Sum()).ToArray()", "Count() + a.Where(x => x.Id > 1).Count()",
        "Take(2).Where(x => x.Id > 0).Skip(1).Select(x => x.Id).Sum()",
        "Where(x => x.Id > 0).Skip(1).Append(a.First()).Skip(1).First()",
        "Distinct().Skip(1).ElementAt(1)", "Take(0).Concat(a).Where(x => x.Id > 0).ToArray()",
    ];

    // Links and terminals over int, for the generated roots and the arrays and lists of numbers.
    private static readonly string[] IntLinks =
    [
        "", ".Select(x => x + 1)", ".Where(x => x > 0)", ".Skip(1).Take(2)", ".Select(x => x * 2).Where(x => x > 0)",
        ".Distinct()", ".Select(x => x).Reverse()", ".OrderBy(x => x)", ".Append(1)", ".Concat(new[] { 1 })",
    ];

    private static readonly string[] NumberTerminals =
    [
        "Count()", "Sum()", "Min()", "Max()", "Average()", "ToArray()", "ToList()", "First()", "LastOrDefault()",
        "ElementAt(1)", "Contains(1)", "Any(x => x > 0)", "Aggregate((l, r) => l + r)",
    ];

    // Sources of other elements, each with the parameters of its method.
    private static readonly (string Parameters, string[] Chains)[] Others =
    [
        .. new[] { "long", "float", "double", "decimal" }.SelectMany(number => new[]
        {
            number + "[]", "List<" + number + ">", "IReadOnlyList<" + number + ">", number + "?[]",
            "List<" + number + "?>", "IList<" + number + "?>",
        }).Select(source => (source + " a", new[]
        {
            "a.Min()", "a.Max()", "a.Sum()", "a.Average()", "a.ToList()", "a.ToArray()", "a.Select(x => x).Max()",
            "a.Select(x => x).ToList()", "a.Where(x => x > 0).Min()", "a.Where(x => x > 0).Sum()",
            "a.Select(x => x + 1).Sum()", "a.Order().ToArray()", "a.Skip(1).Average()",
        })),
        ("string a", ["a.Where(x => x > 'a').ToArray()", "a.Select(x => (int?)x).Max()", "a.Contains('a')",
            "a.Select(x => x).ToList()", "a.Count(char.IsDigit)", "a.OrderBy(x => x).First()",
            "a.Reverse().ToArray()", "a.GroupBy(x => x).Count()"]),
        ("string[] a", ["a.Where(x => x.Length > 0).ToList()", "a.Select(x => x.Length).Sum()", "a.Max()",
            "a.Select(string.IsNullOrEmpty).ToArray()", "a.OrderBy(x => x, StringComparer.Ordinal).ToArray()",
            "a.ToDictionary(x => x, StringComparer.Ordinal)", "a.Distinct(StringComparer.Ordinal).Count()",
            "a.ToHashSet(StringComparer.Ordinal)", "a.SelectMany(x => x).Count()"]),
        ("Dictionary<int, int?> a", ["a.Max(x => x.Value)", "a.Values.Min()", "a.Keys.ToList()",
            "a.Where(x => x.Key > 0).ToDictionary(x => x.Key, x => x.Value)", "a.Select(x => x.Value).ToArray()"]),
        ("IReadOnlyList<object> a", ["a.Select(x => x).ToList()", "a.Select(x => x).ToArray()",
            "a.OfType<string>().Count()", "a.Cast<string>().First()"]),
        ("int[][] a, int[,] b", ["a.Select(x => x).ToArray()", "a.Where(x => x.Length > 0).ToList()",
            "a.SelectMany(x => x).Sum()", "b.Cast<int>().Max()", "new[] { b }.Select(x => x).ToList()"]),
        ("Outer<int>.Inner[] a", ["a.Where(x => x != null).ToList()", "a.Select(x => x).ToArray()",
            "a.GroupBy(x => x).Count()", "a.OrderBy(x => x.Value).First()"]),
        ("Kind[] a", ["a.Where(x => x == Kind.One).ToList()", "a.Max()", "a.Select(x => (int)x).Sum()",
            "a.Distinct().ToArray()", "a.Contains(Kind.One)"]),
        ("Item[] items, List<Item> source, int count, int index", ["items.Where(x => x.Id > count).Count()",
            "source.Select(x => x.Id + index + count).ToArray()", "items.Skip(count).Take(index).ToList()",
            "items.Where(Positive).Select(Same).ToList()", "source.Where(Positive).Count()",
            "items.Reverse().ToArray()", "items.Reverse().Where(x => x.Id > 0).First()",
            "items?.Where(x => x.Id > 0).Count()", "source?.Select(x => x.Id).ToList()",
            "new Func<int>(() => items.Count(x => x.Id > count))()",
            "items.Select(x => source.Where(y => y.Id == x.Id).Select(y => y.Id).FirstOrDefault()).ToArray()"]),
    ];

    private static readonly string[] Structs =
    [
        "a.Where(x => x.Id > 0).ToArray()", "a.Select(x => x).ToList()", "a.FirstOrDefault()",
        "a.Where(x => x.Id > 0).Select(x => x.Stock).Max()", "a.OrderBy(x => x.Id).ToList()", "a.Max(x => x.Stock)",
        "a.Distinct().Count()", "a.Skip(1).ToArray()", "a.Concat(a).Contains(new Point())",
        "a.GroupBy(x => x.Id).Select(g => g.First()).ToArray()", "a.ToDictionary(x => x.Id)", "a.ToHashSet()",
        "a.Where(x => x.Id > 0).Last()", "a.Select((x, i) => x.Id + i).Sum()", "a.Select(x => x).Reverse().First()",
        "a.DefaultIfEmpty().Single()", "a.Append(new Point()).ElementAt(1)",
    ];

    private static readonly string[] Constraints =
    [
        "", " where T : class", " where T : struct", " where T : unmanaged", " where T : IComparable<T>",
        " where T : class, new()", " where T : Item",
    ];

    // Chains of a generic method over T: the source, a predicate, a selector to T and a number of T.
    private static readonly string[] Generic =
    [
        "a.Where(p).Count()", "a.Select(f).ToList()", "a.Select(f).ToArray()", "a.Where(p).Select(f).ToList()",
        "a.Where(p).Select(f).FirstOrDefault()", "a.Max(n)", "a.Where(p).Min(n)", "a.Select(n).Max()",
        "a.Where(p).ToArray()", "a.FirstOrDefault(p)", "a.LastOrDefault()", "a.Skip(1).Take(2).ToList()",
        "a.Distinct().ToArray()", "a.Select(f).Reverse().ToList()", "a.OrderBy(n).ToArray()", "a.ToHashSet()",
        "a.Contains(a.First())", "a.GroupBy(n).Count()", "a.Concat(a).Where(p).ToArray()",
        "a.Append(a.First()).ToList()", "a.Select(f).Where(p).Any()", "a.ElementAtOrDefault(1)",
        "a.Aggregate((l, r) => l)", "a.SequenceEqual(a)", "a.Zip(a, (x, y) => x).ToList()",
        "a.Join(a, n, n, (x, y) => x).Count()", "a.SelectMany(x => new[] { x }).ToArray()",
    ];

    // From C# 8 on: nullable annotations, ranges and the syntax they come with.
    private static readonly (string Parameters, string[] Chains)[] Later =
    [
        ("Item?[] a", ["a.Where(x => x != null).Select(x => x!.Id).ToList()", "a.FirstOrDefault()",
            "a.Select(x => x?.Name).ToArray()", "a.OfType<Item>().ToArray()", "a.Distinct().Count()",
            "a.ToList()", "a.Max(x => x?.Stock)", "a.GroupBy(x => x?.Name).Count()"]),
        ("List<string?> a", ["a.Where(x => x is object).ToList()", "a.Select(x => x?.Length).Max()",
            "a.FirstOrDefault()", "a.ToArray()", "a.Concat(new[] { \"a\" }).Count()", "a.Order().Last()",
            "a.Skip(1).Append(null).ToArray()", "a.DefaultIfEmpty(null).First()", "a.Contains(null)"]),
        ("string[] a, string?[] b", ["a.Concat(b).ToList()", "b.Concat(a).ToArray()", "a.Union(b).Count()",
            "a.Zip(b, (x, y) => y).ToList()", "a.Select(x => (string?)x).ToArray()"]),
        ("Item[] a, int? n", ["a.Take(1..3).ToList()", "a.Take(^2..).ToArray()", "a.ElementAt(^1)",
            "a.Select(x => x.Id).Take(..^1).Sum()", "a.ElementAtOrDefault(^1)", "a.Where(x => x.Id == n).Count()",
            "a.Select(x => n).Max()"]),
        ("List<(int Id, string? Name)> a", ["a.Where(x => x.Id > 0).ToList()", "a.Select(x => x.Name).ToArray()",
            "a.ToDictionary(x => x.Id, x => x.Name)", "a.OrderBy(x => x.Name).First()"]),
    ];

    private const string Head = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        internal class Item
        {
            public int Id = 1;
            public long Big = 2;
            public int? Stock = 3;
            public long? Huge = 4;
            public float? Weight = 5;
            public double? Score = 6;
            public decimal? Price = 7;
            public float Light = 8;
            public double Rate = 9;
            public decimal Cost = 10;
            public string Name = "";
            public Item[] Parts = new Item[0];
        }

        internal struct Point
        {
            public int Id;
            public int? Stock;

            public Point(int id)
            {
                Id = id;
                Stock = id;
            }
        }

        internal enum Kind
        {
            None,
            One,
        }

        internal sealed class Outer<T>
        {
            internal sealed class Inner
            {
                public readonly T Value;

                public Inner(T value)
                {
                    Value = value;
                }
            }
        }

        internal static class Program
        {
            private static void Main()
            {
            }

            private static void Keep<TValue>(TValue value)
            {
            }

            private static bool Positive(Item item)
            {
                return item.Id > 0;
            }

            private static Item Same(Item item)
            {
                return item;
            }

        """;

    public static IEnumerable<string> Programs(LanguageVersion version, int size) =>
        Methods(version).Chunk(size).Select(Program);

    private static string Program(IEnumerable<(string Parameters, string Chain)> methods)
    {
        var text = new StringBuilder(Head);
        var index = 0;
        foreach (var (parameters, chain) in methods)
        {
            text.Append("    private static void C" + index++ + parameters + "\n    {\n        Keep(" + chain
                + ");\n    }\n\n");
        }

        return text.Append("}\n").ToString();
    }

    private static IEnumerable<(string Parameters, string Chain)> Methods(LanguageVersion version)
    {
        var chains = Crossed().Concat(Changed()).Concat(Opened());
        return version >= LanguageVersion.CSharp8
            ? chains.Concat(Later.SelectMany(Closed))
            : chains;
    }

    private static IEnumerable<(string, string)> Closed((string Parameters, string[] Chains) source) =>
        source.Chains.Select(chain => ("(" + source.Parameters + ")", chain));

    // Root, link and terminal: every pair of the three is met, and every link follows every link once.
    private static IEnumerable<(string, string)> Crossed()
    {
        var pairs = Links.SelectMany((first, i) => Links.Select((second, j) =>
            ("(Item[] a)", "a." + first + "." + second + "." + Terminals[(i + j) % Terminals.Length])));
        var every = Links.SelectMany(link => Terminals.Select(terminal => ("(Item[] a)", Chain(link, terminal))));
        var stored = Links.SelectMany(link => Core.Select(terminal => ("(List<Item> a)", Chain(link, terminal))));
        var rooted = Roots.SelectMany(root => Few.SelectMany(link => Terminals.Select(
            terminal => ("(" + root + " a)", Chain(link, terminal)))));
        return pairs.Concat(every).Concat(stored).Concat(rooted);
    }

    private static string Chain(string link, string terminal) =>
        "a." + (link.Length == 0 ? string.Empty : link + ".") + terminal;

    private static IEnumerable<(string, string)> Changed()
    {
        var reductions = Roots.Take(3).SelectMany(root => Members.SelectMany(member => new[]
        {
            "Min(x => x." + member + ")", "Max(x => x." + member + ")", "Sum(x => x." + member + ")",
            "Average(x => x." + member + ")", "Select(x => x." + member + ").Min()",
            "Select(x => x." + member + ").Max()", "Where(x => x.Id > 0).Select(x => x." + member + ").Sum()",
        }).Select(chain => ("(" + root + " a)", "a." + chain)));
        var further = Roots.Take(3).SelectMany(root => Further.Select(chain => ("(" + root + " a)", "a." + chain)));
        var numbers = new (string Parameters, string Source)[]
        {
            ("(int[] a)", "a"), ("(List<int> a)", "a"), ("(IList<int> a)", "a"),
            ("(int a)", "Enumerable.Range(0, a)"), ("(int a)", "Enumerable.Repeat(a, 3)"),
        }.SelectMany(root => IntLinks.SelectMany(link => NumberTerminals.Select(
            terminal => (root.Parameters, root.Source + link + "." + terminal))));
        var structs = new[] { "Point[]", "List<Point>", "IReadOnlyList<Point>" }.SelectMany(
            root => Structs.Select(chain => ("(" + root + " a)", chain)));
        return reductions.Concat(further).Concat(numbers).Concat(structs).Concat(Others.SelectMany(Closed));
    }

    private static IEnumerable<(string, string)> Opened() =>
        new[] { "T[]", "List<T>", "IReadOnlyList<T>", "IList<T>", "IEnumerable<T>" }.SelectMany(
            (source, i) => Constraints.SelectMany((constraint, j) => Generic
                .Where((_, k) => i < 2 || constraint.Length == 0 || (i + j + k) % 5 == 0)
                .Select(chain => ("<T>(" + source + " a, Func<T, T> f, Func<T, bool> p, Func<T, int> n)" + constraint,
                    chain))));
}
