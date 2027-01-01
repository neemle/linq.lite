using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class IndexOperatorTests
{
    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".LastOrDefault()", ".Single()",
        ".ElementAt(2)", ".ElementAtOrDefault(9)", ".ElementAt(-1)", ".ToList()", ".ToArray()",
        ".Where(t => { Console.Write(\"w\" + t.Index + t.Item); return t.Index % 2 == 0; }).Count()",
        ".Select(t => t.Index * 100 + t.Item).ToList()",
        ".Contains((1, 2))",
    ];

    [Theory]
    [InlineData("a")]
    [InlineData("l")]
    [InlineData("none")]
    [InlineData("ln")]
    [InlineData("a.Where(p)")]
    [InlineData("l.Select(f)")]
    [InlineData("a.Skip(1).Take(3)")]
    public void EveryTerminalOverTheLinkAnswersAsSystemLinqDoes(string source)
    {
        var chains = Terminals.Select(terminal => source + ".Index()" + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "Index");
    }

    [Fact]
    public void TheLinkCountsAcrossThePartsOfAWrappedSource()
    {
        string[] sources =
            ["a.Append(9)", "l.Prepend(9)", "l.Concat(a)", "none.Append(1)", "a.Where(p).Append(9).Prepend(8)"];
        var chains = sources.SelectMany(source => Terminals.Select(terminal => source + ".Index()" + terminal))
            .Append("l.Concat(a).Index().Select(t => { if (t.Index == 1) { l.Add(9); } return t.Item; }).Sum()");

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "Index");
    }

    [Fact]
    public void TheAnswersReadFromACountedSourceAreSystemLinqs()
    {
        const string locals = """
            int[] one = { 3 };
            List<int> lone = new() { 3 };
            List<int> nine = new() { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            int[] five = { 5, 4, 3, 2, 1 };
            List<int> listed = new() { 5, 4, 3, 2, 1 };

            """;
        string[] sources =
        [
            "one", "lone", "nine", "five", "listed", "fresh", "ln", "a.Skip(1)", "l.Skip(2).Take(3)", "l.Skip(9)", "a.Take(0)",
            "lone.Take(1)", "a.Skip(2).Take(3).Skip(1)",
        ];
        string[] terminals =
        [
            ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".LastOrDefault()", ".Single()",
            ".SingleOrDefault()", ".ElementAt(0)", ".ElementAtOrDefault(9)", ".ElementAt(-1)", ".ToList()",
            ".ToArray()",
        ];
        var chains = sources.SelectMany(source => terminals.Select(terminal => source + ".Index()" + terminal));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, locals), "Index");
    }

    // The walk counts each element into its position, checked; an answer read from a counted source counts none.
    [Fact]
    public void TheAnswersOverACountedSourceWalkNoElement()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            int[] a = { 1, 2, 3 };
            List<int> l = new() { 1, 2, 3 };
            Console.WriteLine(a.Index().Count());
            Console.WriteLine(l.Index().Any());
            Console.WriteLine(a.Index().First());
            Console.WriteLine(l.Index().Last());
            Console.WriteLine(a.Index().ElementAt(1));
            Console.WriteLine(l.Skip(2).Index().Single());
            Console.WriteLine(a.Index().ToArray()[2]);
            Console.WriteLine(l.Skip(1).Index().ToList()[0]);
            """;

        var result = Parity.Intercepted(source);

        Assert.All(result.GeneratedSources, text => Assert.DoesNotContain("checked(position", text));
    }

    [Fact]
    public void TheLinkFailsWhereSystemLinqFails()
    {
        string[] chains =
        [
            "((int[])null!).Index().Count()",
            "((List<int>)null!).Index().ToList()",
            "a.Where(boom).Index().Count()",
            "a.Index().Concat(new (int, int)[0]).ToList()",
            "new[] { 7 }.Index().ToList()",
            "new[] { 7 }.Index().ToArray()",
            "new[] { 7 }.Index().Count()",
            "new[] { 7 }.Index().First()",
            "new[] { 7 }.Index().Last()",
            "new[] { 7 }.Index().Single()",
            "new List<int> { 7 }.Index().ElementAt(0)",
            "l.Index().Select(t => { if (t.Index == 1) { l.Add(9); } return t.Item; }).Sum()",
            "a.Index().Where(t => { Console.Write(\"w\" + t.Index); return t.Index == 2 ? boom(3) : true; }).Count()",
            "l.Index().Select(t => { Console.Write(\"s\" + t.Index); return boom(t.Item); }).ToList()",
            "a.Where(p).Index().Select(t => boom(t.Item) ? t.Index : 0).Sum()",
            "a.Select(f).Index().First(t => boom(t.Index))",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "Index");
    }
}
