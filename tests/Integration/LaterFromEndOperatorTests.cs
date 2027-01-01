using Xunit;

namespace LinqLite.Integration.Tests;

// ElementAt counted from the end over the Index, Chunk and DefaultIfEmpty links.
public sealed class LaterFromEndOperatorTests
{
    private const string Locals = """
        int[] one = { 3 };
        List<int> evens = new() { 2, 4 };
        Index back = ^2;
        Index ahead = 1;

        """;

    private static readonly string[] Terminals =
    [
        ".ElementAt(^1)", ".ElementAt(^2)", ".ElementAt(^0)", ".ElementAt(^9)", ".ElementAtOrDefault(^1)",
        ".ElementAtOrDefault(^0)", ".ElementAtOrDefault(^9)", ".ElementAt(back)", ".ElementAtOrDefault(ahead)",
    ];

    private static readonly string[] Sources =
    [
        "a", "l", "one", "none", "ln", "a.Where(p)", "l.Select(f)", "evens.Where(p)", "a.Skip(1).Take(3)",
        "l.Skip(9)",
    ];

    [Theory]
    [InlineData("Index()", "Index")]
    [InlineData("Chunk(1)", "Chunk")]
    [InlineData("Chunk(2)", "Chunk")]
    [InlineData("DefaultIfEmpty()", "DefaultIfEmpty")]
    [InlineData("DefaultIfEmpty(7)", "DefaultIfEmpty")]
    public void CountedFromTheEndTheLinkAnswersAsSystemLinqDoes(string link, string name)
    {
        // Alone over a bare array DefaultIfEmpty hands the array on, and the chain stays System.Linq's.
        var sources = name == "DefaultIfEmpty" ? Sources.Except(["a", "one", "none"]) : Sources;
        var chains = sources.SelectMany(source => Terminals.Select(terminal => source + "." + link + terminal));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), name);
    }

    [Theory]
    [InlineData("Index", "l.Index().Select(t => { Console.Write(\"s\" + t.Index); return t.Item; }).ElementAt(^2)")]
    [InlineData("Index", "a.Index().Where(t => { Console.Write(\"w\" + t.Index); return t.Item > 1; }).ElementAt(^1)")]
    [InlineData("Index", "l.Where(x => { if (x == 2) l.Add(9); return true; }).Index().ElementAt(^1)")]
    [InlineData("Index", "a.Where(boom).Index().ElementAt(^1)")]
    [InlineData("Index", "((int[])null!).Index().ElementAt(^1)")]
    [InlineData("Chunk", "a.Where(p).Chunk(2).Select(c => c.Sum()).ElementAt(^2)")]
    [InlineData("Chunk", "l.Chunk(3).Where(c => { Console.Write(\"w\" + c[0]); return c.Length > 1; }).ElementAt(^1)")]
    [InlineData("Chunk", "a.Chunk(0).ElementAt(^1)")]
    [InlineData("DefaultIfEmpty", "a.DefaultIfEmpty().Select(f).ElementAtOrDefault(^2)")]
    [InlineData("DefaultIfEmpty", "l.Where(p).DefaultIfEmpty().Where(q).ElementAtOrDefault(^1)")]
    [InlineData("DefaultIfEmpty", "none.Where(p).DefaultIfEmpty(5).Select(f).ElementAt(^1)")]
    [InlineData("DefaultIfEmpty", "l.Select(f).DefaultIfEmpty().ElementAt(^1)")]
    [InlineData("DefaultIfEmpty", "a.Where(boom).DefaultIfEmpty().ElementAt(^1)")]
    [InlineData("DefaultIfEmpty", "l.DefaultIfEmpty().Select(f).ElementAt(^2)")]
    [InlineData("DefaultIfEmpty", "a.Where(p).DefaultIfEmpty().Select(f).ElementAt(^2)")]
    [InlineData("DefaultIfEmpty", "l.Skip(1).DefaultIfEmpty().Select(f).Select(f).ElementAtOrDefault(^1)")]
    [InlineData("DefaultIfEmpty", "l.Select(f).Skip(9).DefaultIfEmpty(5).ElementAt(^1)")]
    [InlineData("DefaultIfEmpty", "l.Select(f).DefaultIfEmpty().Where(q).ElementAt(^1)")]
    [InlineData("DefaultIfEmpty", "none.Where(p).DefaultIfEmpty().ElementAt(^1)")]
    [InlineData("DefaultIfEmpty", "none.Where(p).Select(f).DefaultIfEmpty(4).Select(f).ElementAt(^1)")]
    [InlineData("DefaultIfEmpty", "none.Select(f).DefaultIfEmpty().ElementAtOrDefault(^2)")]
    [InlineData("DefaultIfEmpty", "a.Where(x => x > 99).DefaultIfEmpty(4).ElementAt(^1)")]
    public void LambdasRunAsSystemLinqRunsThem(string name, string chain)
    {
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap([chain], Locals), name);
    }

    [Fact]
    public void UnderTheSizeOptimisedSystemLinqTheAnswersAndTheLambdasAreItsOwn()
    {
        const string Switch = """
            Console.WriteLine(AppContext.TryGetSwitch("System.Linq.Enumerable.IsSizeOptimized", out var on) && on);

            """;
        string[] links = ["Index()", "Chunk(2)", "DefaultIfEmpty()", "DefaultIfEmpty(7).Select(f)"];
        string[] sources = ["l", "ln", "a.Where(p)", "l.Select(f)", "l.Skip(1).Take(3)"];
        var chains = links.SelectMany(link => sources.SelectMany(source =>
            Terminals.Select(terminal => source + "." + link + terminal)));
        var source = LaterOperatorPrograms.Wrap(chains, Locals)
            .Replace("int[] a = ", Switch + "int[] a = ", StringComparison.Ordinal);

        SizeOptHost.AssertSame(source);
    }

    [Theory]
    [InlineData("a.Distinct().ElementAt(^1)")]
    [InlineData("a.TakeWhile(x => x > 0).ElementAt(^1)")]
    [InlineData("a.Index().TakeWhile(x => x.Item > 0).ElementAt(^1)")]
    public void BehindAnotherLaterLinkItIsSystemLinqs(string chain)
    {
        Parity.Untouched(LaterOperatorPrograms.Wrap([chain], Locals));
    }
}
