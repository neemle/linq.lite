using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ArrayRankSpellingTests
{
    private static readonly string[] Ranks = ["[]", "[,]"];

    private const string Program = """
        using System;
        using System.Linq;

        string[] source = { "x" };

        """;

    public static TheoryData<string, int, string, bool> Placements => new()
    {
        { "string", 2, "({0})null!", false },
        { "string", 2, "({0})null!", true },
        { "string", 3, "({0})null!", false },
        { "string", 3, "({0})null!", true },
        { "int", 2, "({0})null!", false },
        { "string", 2, "(System.Collections.Generic.List<{0}>)null!", false },
        { "string", 2, "default(({0} {1}, int n))", false },
    };

    [Theory]
    [MemberData(nameof(Placements))]
    public void AnnotationsAtEveryPositionOfARankMixNeitherSplitNorMergeElementTypes(
        string element,
        int depth,
        string value,
        bool annotatedSecond)
    {
        var source = new StringBuilder(Program);
        var chains = new List<string>();
        foreach (var (annotated, plain) in Pairs(element, depth))
        {
            var first = Select(value, annotated, "a");
            var second = Select(value, plain, "c");
            var chain = "source" + (annotatedSecond ? second + first : first + second);
            source.Append("Console.WriteLine(" + chain + ".First());\n");
            source.Append("Console.WriteLine(" + chain + ".ToList().Count);\n");
            chains.AddRange(["Select.Select.First", "Select.Select.ToList"]);
        }

        ContinuedTerminalRun.Intercepted(source.ToString(), [.. chains]);
    }

    [Theory]
    [InlineData("source.Select(s => (string[]?[,])new string[1, 1][]).Select(m => new string[1][,])")]
    [InlineData("source.Select(s => new string[1, 1][]).Select(m => (string[]?[,])m)")]
    public void ArrayElementsKeepTheirRunTimeTypeWhereAnnotationsSplitTheRanks(string chain)
    {
        var source = Program
            + "var first = " + chain + ".First();\n"
            + "Console.WriteLine(first.Rank + \" \" + first.GetType());\n"
            + "Console.WriteLine(" + chain + ".First().Rank);\n";

        ContinuedTerminalRun.Intercepted(source, "Select.Select.First", "Select.Select.First");
    }

    private static string Select(string value, string type, string name) =>
        ".Select(x => " + value.Replace("{0}", type, StringComparison.Ordinal)
            .Replace("{1}", name, StringComparison.Ordinal) + ")";

    private static IEnumerable<(string Annotated, string Plain)> Pairs(string element, int depth)
    {
        IEnumerable<string[]> orders = [[]];
        for (var level = 0; level < depth; level++)
        {
            orders = [.. orders.SelectMany(order => Ranks.Select<string, string[]>(rank => [.. order, rank]))];
        }

        return orders.SelectMany(order => Annotated(element, order).SelectMany(annotated => orders
            .Where(other => other.Order(StringComparer.Ordinal).SequenceEqual(order.Order(StringComparer.Ordinal)))
            .Select(other => (annotated, element + string.Concat(other)))));
    }

    private static IEnumerable<string> Annotated(string element, string[] order)
    {
        IEnumerable<string> spellings = [element, element + "?"];
        foreach (var rank in order)
        {
            spellings = [.. spellings.SelectMany(inner => new[] { inner + rank, inner + rank + "?" })];
        }

        return spellings;
    }
}
