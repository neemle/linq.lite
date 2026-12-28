using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ElementShapeTests
{
    public static TheoryData<string, string, string> TuplesAndRanks => new()
    {
        { "(int, string)", "(1, \"a\")", "(2, \"b\")" },
        { "(int Id, string? Name)", "(1, null)", "(2, \"b\")" },
        { "(int, int)?", "(1, 2)", "null" },
        { "(int, int, int, int, int, int, int, int, string)", "(1, 2, 3, 4, 5, 6, 7, 8, \"i\")",
            "(8, 7, 6, 5, 4, 3, 2, 1, \"j\")" },
        { "(int, (string, int[,]) Other)", "(1, (\"a\", new int[1, 1]))", "(2, (\"b\", new int[0, 2]))" },
        { "(int, int)[]", "new[] { (1, 2) }", "Array.Empty<(int, int)>()" },
        { "(int a, int b)[,]", "new (int a, int b)[1, 1]", "new (int a, int b)[0, 1]" },
        { "int[,]", "new int[1, 2]", "new int[0, 3]" },
        { "int[][,]", "new int[2][,]", "new[] { new int[1, 1] }" },
        { "int[,][]", "new int[1, 1][]", "new int[0, 2][]" },
        { "string?[]?[,]", "new string?[1, 1][]", "new string?[0, 1][]" },
        { "List<(int, int[,])>", "new() { (1, new int[1, 1]) }", "new()" },
    };

    [Theory]
    [MemberData(nameof(TuplesAndRanks))]
    public void ATupleOrARankInTheElementTypeOfTheRootIsCarriedByEveryTerminal(
        string element,
        string first,
        string second) =>
        ContinuedTerminalRun.Intercepted(
            ElementShapePrograms.Source(element, first, second), ElementShapePrograms.Chains);

    [Theory]
    [InlineData("int[,]", "int[][,]")]
    [InlineData("int[][,]", "int[][][,]")]
    [InlineData("int[,][]", "int[][,][]")]
    [InlineData("int[]?[,]", "int[]?[][,]")]
    [InlineData("int[,]?", "int[,]?[]")]
    [InlineData("(int a, int b)", "(int a, int b)[]")]
    public void TheRankOfTheRootArrayStandsBeforeTheRanksOfItsElement(string element, string array)
    {
        var plan = EmitterPlans.Build("W", TerminalKind.Count, element);

        Assert.True(Emitter.Check(plan).Accepted);
        Assert.Contains("internal " + array + "? _source;", Emitter.Emit(plan).Render(), StringComparison.Ordinal);
    }

    [Fact]
    public void AGenericSiteBoundToATupleOrAMatrixIsIntercepted()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            Run.Chains(new[] { (1, "a"), (2, "b") });
            Run.Chains(new[] { new int[1, 2], new int[3, 4] });

            static class Run
            {
                public static void Chains<T>(T[] a)
                {
                    Console.WriteLine(a.Where(x => x is not null).ToArray().GetType());
                    Console.WriteLine(a.Select(x => (x, 1)).ToList().Count);
                    Console.WriteLine(new List<(T, int)> { (a[0], 1) }.Where(x => x.Item2 > 0).First().Item2);
                }
            }
            """;

        ContinuedTerminalRun.Intercepted(source, "Where.ToArray", "Select.ToList", "Where.First");
    }
}
