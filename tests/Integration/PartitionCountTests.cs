using Xunit;

namespace LinqLite.Integration.Tests;

// A link behind a Take that drops or adds elements: the Take's counter is not what reaches Count or Last.
public sealed class PartitionCountTests
{
    private const string Locals = """
        int[] twice = { 7, 7, 1, 7 };
        List<int> twiceListed = new() { 7, 7, 1, 7 };

        """;

    private static readonly string[] Last = [".Last()", ".LastOrDefault()"];

    private static readonly string[] Counted = [".Count()", ".Last()", ".LastOrDefault()"];

    [Theory]
    [InlineData("a.Where(p).Take(4)")]
    [InlineData("l.Where(p).Take(4)")]
    [InlineData("a.Where(p).Skip(1).Take(3)")]
    [InlineData("a.Select(f).Where(p).Take(4)")]
    [InlineData("twice.Where(p).Take(2)")]
    [InlineData("twiceListed.Where(p).Take(2)")]
    [InlineData("a.Where(p).Take(2).Where(q).Take(3)")]
    [InlineData("a.TakeWhile(q).Take(3)")]
    [InlineData("none.Where(p).Take(2)")]
    public void CountAndLastBehindTheLaterLinkAnswerAsSystemLinqDoes(string source)
    {
        string[] links =
        [
            ".TakeWhile(q)", ".TakeWhile(x => false)", ".TakeWhile((x, i) => i < 1)", ".SkipWhile(q)",
            ".SkipWhile(x => true)", ".SkipWhile((x, i) => i < 1)", ".Distinct()",
            ".Distinct((IEqualityComparer<int>?)null)", ".DistinctBy(x => x % 3)", ".Index()", ".Select(f).Distinct()",
            ".Chunk(3).SelectMany(c => c, (c, x) => x)", ".SelectMany(x => new[] { x, x }, (x, y) => y)",
            ".Join(twice, x => x, y => y, (x, y) => x)",
        ];
        var chains = links.SelectMany(link => Counted.Select(terminal => source + link + terminal));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "Take");
    }

    [Theory]
    [InlineData("a.Where(p).Take(4)")]
    [InlineData("twice.Where(p).Take(2)")]
    [InlineData("twiceListed.Where(p).Take(2)")]
    public void CountAndLastBehindAGroupingJoinAnswerAsSystemLinqDoes(string source)
    {
        string[] links =
        [
            ".GroupJoin(twice, x => x, y => y, (x, ys) => x + ys.Count())",
            ".LeftJoin(twice, x => x, y => y, (x, y) => x + y)",
        ];
        var chains = links.SelectMany(link => Counted.Select(terminal => source + link + terminal));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "Take");
    }

    // A set operator or Zip behind a Take is left to System.Linq today; the answers hold whichever side runs it.
    [Theory]
    [InlineData("a.Where(p).Take(4)")]
    [InlineData("twice.Where(p).Take(2)")]
    [InlineData("twiceListed.Where(p).Take(2)")]
    public void CountAndLastBehindASetOperatorOrZipAnswerAsSystemLinqDoes(string source)
    {
        string[] links =
        [
            ".Except(twice)", ".ExceptBy(twice, x => x)", ".Intersect(twice)", ".IntersectBy(twice, x => x)",
            ".Union(twice)", ".UnionBy(twice, x => x % 3)", ".Zip(twice, (x, y) => x + y)",
        ];
        var chains = links.SelectMany(link => Counted.Select(terminal => source + link + terminal));
        var program = LaterOperatorPrograms.Wrap(chains, Locals);

        Parity.AssertSame(Harness.Classic(program), Harness.Run(program));
    }

    // Count behind SelectMany with one selector stays System.Linq's, so it has no row here.
    [Theory]
    [InlineData("a.Where(p).Take(2)")]
    [InlineData("l.Where(p).Take(2)")]
    public void LastBehindTheInnerSequencesAnswersAsSystemLinqDoes(string source)
    {
        string[] links = [".SelectMany(x => new int[0])", ".SelectMany(x => new[] { x, x + 1 })"];
        var chains = links.SelectMany(link => Last.Select(terminal => source + link + terminal));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "Take");
    }
}
