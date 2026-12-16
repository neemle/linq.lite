using System.Text.RegularExpressions;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericChainLayoutTests
{
    private static string Program(int selects) => $$"""
        using System;
        using System.Linq;

        Console.WriteLine(G.Run(new[] { 3, 4 }, x => x + 1) + " " + G.Run(new[] { "a" }, x => x + "b"));
        Console.WriteLine(G.Run(new int[0], x => x + 1) + " " + G.Run(new string[0], x => x + "b"));

        static class G
        {
            public static T Run<T>(T[] a, Func<T, T> f) => a{{string.Concat(Enumerable.Repeat(".Select(f)", selects))}}
                .ElementAtOrDefault(0)!;
        }
        """;

    private static string Text(int selects)
    {
        var generated = Harness.Run(Program(selects));
        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        Assert.Equal(Harness.Classic(Program(selects)).Output, generated.Output);
        return string.Concat(generated.GeneratedSources);
    }

    private static int Statements(string text) => text.Count(character => character == ';');

    private static int Count(string text, string pattern) => Regex.Matches(text, pattern).Count;

    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    public void EveryLevelOfAGenericChainHoldsOnlyItsOwnStageAndNothingIsCopiedBetweenLevels(int selects)
    {
        var text = Text(selects);

        Assert.Equal(selects, Count(text, @"sealed file class Carrier"));
        Assert.Equal(selects, Count(text, @"Func<[^;]*>\? _select\d+;"));
        Assert.Equal(selects - 1, Count(text, @"Carrier<[^;]*>\? _prev;"));
        Assert.Equal(selects - 1, Count(text, @"StepLink\? _spare;"));
        Assert.Equal(1, Count(text, @"\[ThreadStatic\]"));
        Assert.Equal(0, Count(text, @"\._select\d+ = (?!null;|selector;)"));
        Assert.Equal(0, Count(text, @"\._source = (?!null;|items;|\(.*\)source;)"));
    }

    [Fact]
    public void TheStatementsOfAGenericChainGrowInProportionToItsSelects()
    {
        var eight = Statements(Text(8));
        var sixteen = Statements(Text(16));
        var thirtyTwo = Statements(Text(32));

        var first = (sixteen - eight) / 8.0;
        var second = (thirtyTwo - sixteen) / 16.0;
        Assert.InRange(second / first, 0.8, 1.3);
    }
}
