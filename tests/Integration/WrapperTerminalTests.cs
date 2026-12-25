using LinqLite.Oracle;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class WrapperTerminalTests
{
    [Fact]
    public void EveryTerminalBehindAnAddedItemOrOperandIsInterceptedAndAnswersAsSystemLinq()
    {
        var source = WrapperTerminalPrograms.Source();

        var result = Parity.AssertIntercepted(
            Harness.Classic(source), Harness.Run(source, OptimizationLevel.Release));

        Assert.Null(result.Failure);
        var chains = ReportReader.Chains(Harness.Report(source).Report).ToList();
        Assert.Equal(WrapperTerminalPrograms.Sites, chains.Count);
        Assert.All(chains, chain => Assert.Equal(string.Empty, chain.Reason));
    }

    // A reference element, a nullable one and one the generated file cannot name, built optimised as a release is.
    private const string Elements = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var words = new List<string> { "b", null!, "a" };
        Console.WriteLine(string.Join(",", G.Appended(words.ToArray(), "z", x => x != "a")));
        Console.WriteLine(string.Join(",", G.Prepended(words, "z", x => x + "!")));
        Console.WriteLine(G.First(words, "z"));
        Console.WriteLine(G.Set(words.ToArray(), words).Count);
        Console.WriteLine(G.At(words, "z", (x, i) => i > 0));
        Console.WriteLine(string.Join(",", G.Appended(new int?[] { 1, null }, 3, x => x != 1)));
        Console.WriteLine(string.Join(",", G.Joined(new[] { 1, 2 }, new List<int> { 3 })));

        var made = new[] { 1, 2, 3 }.Select(x => new { x }).ToList();
        Console.WriteLine(string.Join(",", made.Select(x => x).Append(new { x = 9 }).ToArray().Select(x => x.x)));
        Console.WriteLine(made.Where(x => x.x > 1).Prepend(new { x = 0 }).First().x);
        Console.WriteLine(made.Where(x => x.x > 5).Append(new { x = 7 }).Single().x);
        Console.WriteLine(made.Select((x, i) => x).Skip(1).Select((x, i) => x).Append(new { x = 8 }).ToArray().Length);

        static class G
        {
            public static T[] Appended<T>(T[] a, T v, Func<T, bool> w) => a.Where(w).Append(v).ToArray();

            public static T[] Prepended<T>(List<T> a, T v, Func<T, T> s) => a.Select(s).Prepend(v).ToArray();

            public static T? First<T>(List<T> a, T v) => a.Append(v).FirstOrDefault();

            public static HashSet<T> Set<T>(T[] a, List<T> b) => a.Concat(b).ToHashSet();

            public static T? At<T>(List<T> a, T v, Func<T, int, bool> x) => a.Where(x).Append(v).ElementAtOrDefault(1);

            public static T[] Joined<T>(T[] a, List<T> b) => a.Concat(b).ToArray();
        }
        """;

    [Fact]
    public void AReferenceANullableAndAnUnwritableElementAreInterceptedInAReleaseBuild()
    {
        Parity.AssertIntercepted(Harness.Classic(Elements), Harness.Run(Elements, OptimizationLevel.Release));

        // A Select handed to string.Join has no terminal to take.
        Assert.All(
            ReportReader.Chains(Harness.Report(Elements).Report).Where(chain => chain.Chain != "Select"),
            chain => Assert.Equal(string.Empty, chain.Reason));
    }

    // System.Linq answers these from the added value or from a count, without the walk the generated code would do.
    [Theory]
    [InlineData("a.Skip(1).Where((x, i) => i > 0).Append(1).Last()", "LinkOutsideUnitTable")]
    [InlineData("a.Skip(1).Where((x, i) => i > 0).Append(1).Contains(1)", "LinkOutsideUnitTable")]
    public void AnAnswerThatDoesNotWalkThePartsLeavesTheChain(string chain, string reason)
    {
        var source = ChainPrograms.Wrap(ChainPrograms.Array(3), "Console.WriteLine(" + chain + ");");

        var refused = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(reason, refused.Reason);
        Parity.Untouched(source);
    }
}
