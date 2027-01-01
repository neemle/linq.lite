using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class FromEndOperatorTests
{
    [Theory]
    [InlineData("a", "TakeLast")]
    [InlineData("l", "TakeLast")]
    [InlineData("a.Where(p)", "TakeLast")]
    [InlineData("l.Select(f)", "TakeLast")]
    [InlineData("a", "SkipLast")]
    [InlineData("l", "SkipLast")]
    public void EveryCountAndTerminalAnswersAsSystemLinqDoes(string source, string name)
    {
        var chains = new[] { "-1", "0", "1", "2", "6", "7", "8" }.SelectMany(count => LaterOperatorPrograms.Terminals
            .Select(terminal => source + "." + name + "(" + count + ")" + terminal));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), name);
    }

    // Behind a link a count of none or less is the chain without the link: System.Linq's Skip(0) returns the source.
    [Fact]
    public void SkipLastBehindLinksAnswersAsSystemLinqDoes()
    {
        string[] sources = ["a.Where(p)", "l.Select(f)", "a.Skip(1).Take(5)", "l.Where(p).Select(f)"];
        var chains = sources.SelectMany(source => new[] { "0", "2" }.SelectMany(count => LaterOperatorPrograms.Terminals
            .Select(terminal => source + ".SkipLast(" + count + ")" + terminal)))
            .Concat(
            [
                "none.Where(p).SkipLast(1).Count()", "a.Take(0).SkipLast(0).Count()",
                "a.Where(p).SkipLast(-1).Select(f).Where(p).ToArray()", "a.Where(p).SkipLast(0).Take(2).Last()",
                "l.Select(f).SkipLast(2).Select(f).ToList()", "a.Where(boom).SkipLast(0).Count()",
                "a.Where(boom).SkipLast(1).ToList()", "((int[])null!).Where(p).SkipLast(0).Count()",
                "l.Where(x => { if (x == 2 && l.Count < 9) { l.Add(9); } return true; }).SkipLast(0).Sum()",
            ]);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "SkipLast");
    }

    // Five elements pass the links, so that one less, as many and one more are counted out.
    [Fact]
    public void TakeLastBehindSkipAndTakeAnswersAsSystemLinqDoes()
    {
        string[] sources = ["a.Skip(1).Take(5)", "l.Skip(1).Take(5)"];
        var chains = sources.SelectMany(source => new[] { "-1", "0", "1", "4", "5", "6" }.SelectMany(count =>
            LaterOperatorPrograms.Terminals.Select(terminal => source + ".TakeLast(" + count + ")" + terminal)));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "TakeLast");
    }

    [Theory]
    [InlineData("TakeLast")]
    [InlineData("SkipLast")]
    public void TheLinkBeforeOtherLinksAndItsFailuresAreSystemLinqs(string name)
    {
        string[] chains =
        [
            "a." + name + "(2).Where(p).Select(f).ToList()",
            "l." + name + "(0).Select(f).Last()",
            "l." + name + "(2).Select(f).ElementAt(1)",
            "a." + name + "(2).Take(2).ToArray()",
            "none." + name + "(1).Count()",
            "fresh." + name + "(1).ToList()",
            "ln." + name + "(1).FirstOrDefault()",
            "((int[])null!)." + name + "(1).Count()",
            "((List<int>)null!)." + name + "(0).Sum()",
            "a." + name + "(0).Take(2).Last()",
            "l." + name + "(0).Take(2).Last()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), name);
    }
}
