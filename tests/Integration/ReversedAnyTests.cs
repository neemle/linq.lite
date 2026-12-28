using Xunit;

namespace LinqLite.Integration.Tests;

// Any behind Reverse is the source's own answer where it has a cheap count, and its last element where not.
public sealed class ReversedAnyTests
{
    [Theory]
    [InlineData("ln.Select(f)")]
    [InlineData("new List<int>().Select(f).Select(f)")]
    [InlineData("l.Select(f)")]
    [InlineData("none.Select(f)")]
    [InlineData("a.Select(f)")]
    [InlineData("ln.Where(p)")]
    [InlineData("l.Where(p).Select(f)")]
    [InlineData("ln.Select(f).Where(p)")]
    [InlineData("a.Where(x => false)")]
    public void AnyBehindReverseAnswersAsSystemLinqDoes(string source)
    {
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap([source + ".Reverse().Any()"]), "Reverse");
    }
}
