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
        var chains = new[] { "-1", "0", "1", "2", "7", "8" }.SelectMany(count => LaterOperatorPrograms.Terminals
            .Select(terminal => source + "." + name + "(" + count + ")" + terminal));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), name);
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
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), name);
    }
}
