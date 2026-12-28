using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChunkOperatorTests
{
    private const string Locals = """
        List<int> many = new() { 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23 };
        int[] written = { 1, 2, 3, 4, 5 };
        List<int> grown = new() { 1, 2, 3, 4, 5 };

        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".Single()", ".ElementAt(1)",
        ".ElementAtOrDefault(9)", ".ElementAt(-1)", ".ToList()", ".ToArray()",
        ".Count(c => c.Length > 1)", ".Select(c => { Console.Write(\"s\" + c.Length); return c.Sum(); }).Sum()",
        ".SelectMany(c => c).Sum()", ".Chunk(2).ToList()", ".TakeWhile(c => c.Length > 1).Count()",
    ];

    [Theory]
    [InlineData("a", "1")]
    [InlineData("a", "3")]
    [InlineData("a", "7")]
    [InlineData("a", "int.MaxValue")]
    [InlineData("many", "5")]
    [InlineData("many", "17")]
    [InlineData("none", "2")]
    [InlineData("ln", "2")]
    [InlineData("a.Where(p)", "3")]
    [InlineData("l.Select(f)", "5")]
    [InlineData("many.Where(q).Select(f)", "2")]
    public void EveryTerminalOverTheLinkAnswersAsSystemLinqDoes(string source, string size)
    {
        var chains = Terminals.Select(terminal => source + ".Chunk(" + size + ")" + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "Chunk");
    }

    [Theory]
    [InlineData("a.Zip(a).Chunk(2).Count()")]
    [InlineData("a.Zip(a, (x, y) => x).Chunk(2).Count()")]
    [InlineData("a.Zip(a, a).Chunk(2).Count()")]
    [InlineData("a.Chunk(2).Skip(1).Count()")]
    [InlineData("a.Chunk(2).Append(a).Count()")]
    public void AShapeTheWalkCannotKeepStaysSystemLinqs(string chain)
    {
        var source = $$"""
            using System;
            using System.Linq;

            int[] a = { 1, 2, 3 };
            Console.WriteLine({{chain}});
            """;

        Parity.Untouched(source);
    }

    [Fact]
    public void TheChunksFlattenedIntoAnArrayAnswerAsSystemLinqDoes()
    {
        string[] chains =
        [
            "a.Chunk(2).SelectMany(c => c).ToArray()",
            "many.Chunk(5).SelectMany(c => c).ToArray()",
            "none.Chunk(2).SelectMany(c => c).ToArray()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "Chunk");
    }

    [Fact]
    public void TheLinkBesideASecondSequenceAnswersAsSystemLinqDoes()
    {
        string[] chains =
        [
            "a.Chunk(2).Union(new[] { b }).Count()",
            "a.Where(p).Chunk(2).Union(new[] { b }).ToList()",
            "a.Chunk(2).Except(new[] { b }).Count()",
            "a.Chunk(2).DistinctBy(x => x.Length).Count()",
            "a.Where(p).Chunk(2).Zip(b).ToList()",
            "a.Chunk(2).Zip(b, (x, y) => x[0] + y).Sum()",
            "a.Chunk(2).Join(b, x => x.Length, y => y, (x, y) => x[0] * 10 + y).ToList()",
            "a.Chunk(2).GroupJoin(b, x => x.Length, y => y, (x, ys) => x[0]).Sum()",
            "a.Chunk(2).SelectMany(x => x, (x, y) => y).Sum()",
            "a.Join(b, f, f, (x, y) => x).Chunk(2).Count()",
            "a.LeftJoin(b, f, f, (x, y) => x).Chunk(2).ToList()",
            "a.SelectMany(x => b, (x, y) => y).Chunk(3).ToList()",
            "a.Except(b).Chunk(2).ToArray()",
            "a.DistinctBy(f).Chunk(2).ToList()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals + "int[] b = { 2, 3 };\n"), "Chunk");
    }

    [Fact]
    public void AWalkLeftEarlyBeforeTheChunksLeavesTheLastOneWhole()
    {
        const string Doubled = "a.SelectMany(x => new[] { 2 * x, 2 * x + 1 }).TakeWhile(x => x < 8).Chunk(4)";
        string[] chains =
        [
            Doubled + ".SelectMany(c => c).Sum()",
            Doubled + ".SelectMany(c => c).TakeWhile(x => x < 7).Sum()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "Chunk");
    }

    [Fact]
    public void TheLinkFailsAndSeesWritesWhereSystemLinqDoes()
    {
        string[] chains =
        [
            "a.Chunk(0).Count()",
            "none.Chunk(-1).Count()",
            "((int[])null!).Chunk(0).Count()",
            "((List<int>)null!).Chunk(2).Count()",
            "a.Where(p).Chunk(0).ToList()",
            "none.Where(p).Chunk(0).ToList()",
            "written.Chunk(2).Select(c => { written[c[0] % 5] = 9; return c[0] * 10 + c[c.Length - 1]; }).ToList()",
            "grown.Chunk(2).Select(c => { grown.Add(1); return c.Length; }).Sum()",
            "grown.Chunk(9).Select(c => { grown.Add(1); return c.Length; }).Sum()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "Chunk");
    }
}
