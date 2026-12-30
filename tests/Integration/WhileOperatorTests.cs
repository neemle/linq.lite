using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class WhileOperatorTests
{
    [Theory]
    [InlineData("a", "TakeWhile(q)")]
    [InlineData("l", "TakeWhile(q)")]
    [InlineData("a", "SkipWhile(q)")]
    [InlineData("l", "SkipWhile(q)")]
    [InlineData("a", "TakeWhile((x, i) => q(x + i))")]
    [InlineData("l", "SkipWhile((x, i) => q(x + i))")]
    public void EveryTerminalOverTheLinkAnswersAsSystemLinqDoes(string root, string link)
    {
        var chains = LaterOperatorPrograms.Terminals.Select(terminal => root + "." + link + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "While");
    }

    [Theory]
    [InlineData("TakeWhile")]
    [InlineData("SkipWhile")]
    public void TheLinkBesideOtherLinksAndItsFailuresAreSystemLinqs(string name)
    {
        string[] chains =
        [
            "a.Where(p)." + name + "(q).Select(f).ToList()",
            "l.Select(f)." + name + "(q).Where(p).ToList()",
            "a." + name + "(q).Where(p).Count()",
            "a." + name + "(q).Take(2).ToList()",
            "a." + name + "(q).Skip(1).Sum()",
            "a.Skip(1).Take(4)." + name + "(q).ToArray()",
            // Zeros all kept by one test and all skipped by the other: each link answers none, 1, 4, 5, 9 and 1000.
            .. new[] { 1, 4, 5, 9, 1000 }.SelectMany(length => new[] { "0", "1" }.Select(
                wanted => "new int[" + length + "]." + name + "(x => x == " + wanted + ").ToList()")),
            "l." + name + "(p)." + name + "(q).ToArray()",
            "none." + name + "(q).Count()",
            "fresh." + name + "(q).ToList()",
            "ln." + name + "(q).FirstOrDefault()",
            "a." + name + "(boom).Count()",
            "a." + name + "((Func<int, bool>)null!).Count()",
            "((int[])null!)." + name + "(q).Count()",
            "((List<int>)null!)." + name + "(q).Sum()",
            "none." + name + "((Func<int, bool>)null!).Count()",
            "l." + name + "(x => { if (x == 2 && l.Count < 9) { l.Add(9); } return x < 5; }).Sum()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), name);
    }
}
