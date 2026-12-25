using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace LinqLite.Integration.Tests;

// The generator's output compiles at the language versions of the older SDKs: chains over the roots a program
// writes, in the syntax of C# 7.3, compiled and not run (LINQ-650, LINQ-651). A chain the generator fails on
// counts as an error: it would stay on System.Linq and compile all the same (LINQ-654).
public sealed class LanguageVersionCompileTests
{
    private const string Head = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        internal sealed class Item
        {
            public int Id;
            public long Big;
            public int? Stock;
            public long? Huge;
            public float? Weight;
            public double? Score;
            public decimal? Price;
            public float Light;
            public double Rate;
            public decimal Cost;
            public string Name = "";
        }

        internal static class Program
        {
            private static void Main()
            {
            }

            private static void Keep<T>(T value)
            {
            }

        """;

    private static readonly string[] Roots =
    [
        "Item[]", "List<Item>", "IReadOnlyList<Item>", "IList<Item>", "ICollection<Item>", "IReadOnlyCollection<Item>",
        "IEnumerable<Item>", "HashSet<Item>",
    ];

    private static readonly string[] Links =
    [
        "", ".Select(x => x)", ".Where(x => x.Id > 0)", ".Where(x => x.Id > 0).Select(x => x)", ".Skip(1)",
    ];

    private static readonly string[] Members =
        ["Id", "Big", "Stock", "Huge", "Weight", "Score", "Price", "Light", "Rate", "Cost"];

    private static readonly string[] Terminals =
    [
        "Count()", "LongCount()", "Any()", "All(x => x.Id > 0)", "First()", "FirstOrDefault()", "Last()",
        "Single()", "ElementAt(1)", "ToList()", "ToArray()", "ToDictionary(x => x.Id)", "Contains(new Item())",
        "Aggregate(0, (t, x) => t + x.Id)", "Select(x => x.Id).ToList()", "Select(x => x.Id).ToArray()",
        "Select(x => x.Stock).ToList()", "Select(x => x.Name).ToArray()", "Select(x => x.Id).Contains(1)",
        "Select(x => new { x.Id }).ToList()", "Select(x => (x.Id, x.Name)).ToArray()",
    ];

    // Every number a reduction reads, crossed with the roots that keep their own storage and one interface.
    private static readonly string[] Reductions =
    [
        .. Members.SelectMany(member => new[]
        {
            "Min(x => x." + member + ")", "Max(x => x." + member + ")", "Sum(x => x." + member + ")",
            "Average(x => x." + member + ")", "Select(x => x." + member + ").Min()",
            "Select(x => x." + member + ").Max()",
        }),
    ];

    // The links and terminals that are not crossed with every root.
    private static readonly string[] Further =
    [
        "Append(a[0]).ToList()", "Prepend(a[0]).ToArray()", "Concat(a).ToList()", "Concat(a).Count()",
        "Take(2).ToList()", "Skip(1).Take(2).ToArray()", "Distinct().ToList()",
        "Select(x => x).Reverse().ToArray()", "OrderBy(x => x.Id).ToList()",
        "OrderByDescending(x => x.Name).ThenBy(x => x.Id).ToArray()", "OrderBy(x => x.Stock).First()",
        "SelectMany(x => x.Name).ToArray()", "GroupBy(x => x.Id).Count()", "Where((x, i) => i > 0).ToList()",
        "Select((x, i) => i).ToArray()", "ToHashSet()", "MinBy(x => x.Stock)", "MaxBy(x => x.Price)",
        "Select(x => x.Stock).Distinct().Max()", "Where(x => x.Id > 0).Min(x => x.Stock)",
        "Select(x => x.Id > 4 ? (int?)x.Id : null).Min()", "Select(x => x.Stock).Append(1).Max()",
        "Skip(1).Select(x => x.Price).Max()", "Select(x => x.Id).OrderBy(x => x).ToArray()",
        "Zip(a, (x, y) => x.Id + y.Id).ToList()", "Join(a, x => x.Id, x => x.Id, (x, y) => y.Stock).Max()",
    ];

    // Sources of other elements, and generic sites, each with the parameters of its method.
    private static readonly (string Parameters, string[] Chains)[] Others =
    [
        .. new[] { "int", "long", "float", "double", "decimal" }.SelectMany(number => new[]
        {
            number + "[]", "List<" + number + ">", "IReadOnlyList<" + number + ">", number + "?[]",
            "List<" + number + "?>", "IList<" + number + "?>",
        }).Select(source => (source + " a", new[]
        {
            "a.Min()", "a.Max()", "a.Sum()", "a.Average()", "a.ToList()", "a.ToArray()", "a.Select(x => x).Max()",
            "a.Select(x => x).ToList()", "a.Where(x => x > 0).Min()",
        })),
        ("string a", ["a.Where(x => x > 'a').ToArray()", "a.Select(x => (int?)x).Max()", "a.Contains('a')"]),
        ("int a", ["Enumerable.Range(0, a).Select(x => (int?)x).Max()", "Enumerable.Repeat(a, 2).ToList()"]),
        ("Dictionary<int, int?> a", ["a.Max(x => x.Value)", "a.Values.Min()", "a.Keys.ToList()"]),
        ("IReadOnlyList<object> a", ["a.Select(x => x).ToList()", "a.Select(x => x).ToArray()"]),
        .. new[] { "T[]", "List<T>", "IReadOnlyList<T>", "IList<T>", "IEnumerable<T>" }.Select(source => (
            source + " a, Func<T, T> f, Func<T, bool> p, Func<T, int?> n, Func<T, decimal?> d", new[]
            {
                "a.Select(f).ToList()", "a.Select(f).ToArray()", "a.Where(p).Select(f).ToList()", "a.Max(n)",
                "a.Min(d)", "a.Select(n).Max()", "a.Where(p).Min(n)", "a.Select(f).Max(d)",
            })),
    ];

    [Theory]
    [InlineData(LanguageVersion.CSharp7_3)]
    [InlineData(LanguageVersion.CSharp8)]
    [InlineData(LanguageVersion.CSharp9)]
    [InlineData(LanguageVersion.CSharp10)]
    [InlineData(LanguageVersion.CSharp11)]
    [InlineData(LanguageVersion.CSharp12)]
    [InlineData(LanguageVersion.CSharp13)]
    public void EveryGeneratedChainCompiles(LanguageVersion version)
    {
        var (errors, generated) = Harness.AtVersion(Program(), version);

        Assert.NotEmpty(generated);
        Assert.True(errors.Length == 0, errors.Length + " errors:" + Environment.NewLine + Described(errors));
    }

    private static string Described(IEnumerable<Diagnostic> errors) => string.Join(
        Environment.NewLine,
        errors.GroupBy(error => error.Id + " " + error.GetMessage(CultureInfo.InvariantCulture))
            .Take(20)
            .Select(group => group.Count() + " x " + group.Key + " | " + Line(group.First())));

    private static string Line(Diagnostic error)
    {
        var span = error.Location.GetLineSpan();
        return span.Path + ": " + error.Location.SourceTree?.GetText().Lines[span.StartLinePosition.Line].ToString();
    }

    private static string Program()
    {
        var text = new StringBuilder(Head);
        var chains = (from root in Roots
                      from link in Links
                      from terminal in Terminals
                      select (Parameters: root + " a", Chain: "a" + link + "." + terminal))
            .Concat(
                from root in Roots.Take(3)
                from link in Links
                from terminal in Reductions
                select (Parameters: root + " a", Chain: "a" + link + "." + terminal))
            .Concat(
                from root in Roots.Take(3)
                from terminal in Further
                select (Parameters: root + " a", Chain: "a." + terminal))
            .Concat(
                from other in Others
                from chain in other.Chains
                select (other.Parameters, Chain: chain))
            .ToList();
        for (var index = 0; index < chains.Count; index++)
        {
            var open = chains[index].Parameters.Contains("Func<T,", StringComparison.Ordinal) ? "<T>" : string.Empty;
            text.Append("    private static void C" + index + open + "(" + chains[index].Parameters
                + ")\n    {\n        Keep(" + chains[index].Chain + ");\n    }\n\n");
        }

        return text.Append("}\n").ToString();
    }
}
