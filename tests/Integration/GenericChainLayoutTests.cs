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

    private static string Held(int selects) => $$"""
        using System;
        using System.Linq;

        Console.WriteLine(G.Run(new[] { 3, 4 }, x => x + 1, x => x > 3)
            + " " + G.Run(new[] { "a" }, x => x + "b", x => true));
        Console.WriteLine(G.Run(new int[0], x => x + 1, x => true)
            + " " + G.Run(new string[0], x => x + "b", x => true));

        static class G
        {
            public static T Run<T>(T[] a, Func<T, T> f, Func<T, bool> p) => a{{Links(selects)}}.ElementAtOrDefault(0)!;
        }
        """;

    private static string Links(int selects) => string.Concat(Enumerable.Repeat(".Select(f).Where(p)", selects));

    private static string Text(int selects) => Generated(Program(selects));

    private static string Generated(string program)
    {
        var generated = Harness.Run(program);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        Assert.Equal(Harness.Classic(program).Output, generated.Output);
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
        Assert.Equal(0, Count(text, @"ThreadStatic"));
        Assert.Equal(1, Count(text, @"static Carrier<[^;]*>\? s_free;"));
        Assert.Equal(0, Count(text, @"\._select\d+ = (?!null;|selector;)"));
        Assert.Equal(0, Count(text, @"\._source = (?!null;|items;|\(.*\)source;)"));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(16)]
    public void EveryWhereAfterASelectIsALevelOfItsOwnAndTheRootHoldsNoWhere(int selects)
    {
        var text = Generated(Held(selects));

        Assert.Equal(selects, Count(text, @"sealed file class Carrier"));
        Assert.Equal(selects, Count(text, @"sealed file class Held\d+"));
        Assert.Equal(selects, Count(text, @"Func<[^;]*>\? _select\d+;"));
        Assert.Equal(selects, Count(text, @"Func<[^;]*>\? _where\d+;"));
        Assert.Equal(2 * selects - 1, Count(text, @"(Carrier|Held\d+)<[^;]*>\? _prev;"));
        Assert.Equal(0, Count(text, @"ThreadStatic"));
        Assert.Equal(1, Count(text, @"static Carrier<[^;]*>\? s_free;"));
        Assert.Equal(0, Count(text, @"\._(select|where)\d+ = (?!null;|selector;|predicate;)"));
        Assert.Equal(1, Count(text, @"virtual IEnumerable<T> Where\("));
        Assert.Equal(0, Count(text, @"Where\d+\("));
    }

    [Fact]
    public void ALevelThatReusesATypeParameterHandsItsReferencesOnWithoutACheckedCast()
    {
        var text = Text(80);

        Assert.Equal(0, Count(text, @"\(object\)(selector|chain)\b"));
        Assert.NotEqual(0, Count(text, @"Unsafe\.As<IEnumerable<TNext>>\(chain\)"));
    }

    [Fact]
    public void PastTheShortChainTheTextOfAGenericChainGrowsWithItsLength()
    {
        var shorter = Text(128);
        var longer = Text(256);

        Assert.InRange(longer.Length / (double)shorter.Length, 1.6, 2.4);
        Assert.Equal(1, Count(longer, @"sealed file class Carrier<T0, T1>"));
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
