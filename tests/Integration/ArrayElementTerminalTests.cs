using Xunit;

namespace LinqLite.Integration.Tests;

// Element types that are arrays or tuples: an array of them is declared and created under other spellings.
public sealed class ArrayElementTerminalTests
{
    private const string Usings = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Show = """


        static class Show
        {
            public static void Line<T>(T[] items) => Console.WriteLine(typeof(T[]) + " " + items.GetType()
                + " " + items.Length);

            public static void Line<T>(List<T> items) => Console.WriteLine(typeof(T) + " " + items.Count);

            public static void Value(object? item) => Console.WriteLine(item?.ToString() ?? "null");
        }
        """;

    private static readonly string[] Selected =
    [
        "a.Take(1).Select(x => V)",
        "a.Skip(1).Take(1).Select(x => V)",
        "b.Take(1).Select(x => V)",
        "a.Select(x => V)",
        "b.Select(x => V)",
        "a.Where(x => x > 0).Select(x => V)",
    ];

    private static readonly string[] Rooted =
    [
        "a.Take(1)",
        "a.Skip(1)",
        "b.Take(1)",
        "a.Take(1).Select(x => x)",
        "a.Take(1).Select(x => (x, x))",
        "b.Skip(1).Select(x => (x, x))",
        "a.Select(x => x)",
        "a.Where(x => x == null)",
    ];

    [Theory]
    [InlineData("new int[x, 1]")]
    [InlineData("new int[x, 1][]")]
    [InlineData("new int[x][,]")]
    [InlineData("new int[x][,,][]")]
    [InlineData("new int[x]")]
    [InlineData("new int[x][]")]
    [InlineData("(int[,]?)null")]
    [InlineData("(string?[,]?[])new string?[x][,]")]
    [InlineData("(string[]?[,]?)null")]
    [InlineData("(string[]?)null")]
    [InlineData("(x, new int[x, 1])")]
    [InlineData("new (int[,] Cells, string[]?[] Names)[x]")]
    [InlineData("new List<int[,]>(x)")]
    [InlineData("(int[][,]?[,,]?)null")]
    [InlineData("(x, x)")]
    [InlineData("(First: x, Second: (string?)null)")]
    [InlineData("((int, int)?)(x, x)")]
    [InlineData("new (int, int)[x]")]
    [InlineData("new (int, int)?[x][]")]
    [InlineData("(x, x, x, x, x, x, x)")]
    [InlineData("(x, x, x, x, x, x, x, x)")]
    [InlineData("(x, x, x, x, x, x, x, x, x, x, x, x, x, x, x)")]
    public void ResultsOfASelectorAreCollectedAsSystemLinqCollectsThem(string value)
    {
        var source = Usings
            + "int[] a = { 1, 2 };\nList<int> b = new() { 1, 2 };\n"
            + Collected(Selected.Select(chain => chain.Replace("V", value, StringComparison.Ordinal)))
            + Show;

        AssertIntercepted(source);
    }

    [Theory]
    [InlineData("string[]?", "null, new[] { \"x\" }")]
    [InlineData("string?[]", "new string?[] { null }, new string?[] { \"x\" }")]
    [InlineData("string[]", "new[] { \"x\" }, new[] { \"y\" }")]
    [InlineData("int[]?[]", "new int[]?[] { null }, new int[]?[] { new[] { 1 } }")]
    [InlineData("int[][]?", "null, new[] { new[] { 1 } }")]
    public void ArrayElementsOfTheSourceAreCollectedAsSystemLinqCollectsThem(string element, string values)
    {
        var source = Usings
            + element + "[] a = { " + values + " };\nList<" + element + "> b = new(a);\n"
            + Collected(Rooted)
            + "Show.Value(a.Take(1).First());\nShow.Value(a.Take(1).LastOrDefault());\n"
            + "Show.Value(a.Skip(1).Contains(null));\nShow.Value(b.Take(1).Contains(null));\n"
            + Show;

        AssertIntercepted(source);
    }

    private static string Collected(IEnumerable<string> chains) => string.Concat(chains.SelectMany(chain =>
        new[] { "Show.Line(" + chain + ".ToArray());\n", "Show.Line(" + chain + ".ToList());\n" }));

    private static void AssertIntercepted(string source)
    {
        Parity.Intercepted(source);

        Assert.All(
            ReportReader.Chains(Harness.Report(source).Report),
            entry => Assert.Equal("Intercepted", entry.Outcome));
    }
}
