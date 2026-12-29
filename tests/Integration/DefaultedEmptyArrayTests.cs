using Xunit;

namespace LinqLite.Integration.Tests;

// Last behind DefaultIfEmpty asks the chain without it, which must still find the empty array empty.
public sealed class DefaultedEmptyArrayTests
{
    [Theory]
    [InlineData("none.Select(f)")]
    [InlineData("fresh.Select(f)")]
    [InlineData("none.Select(f).Select(f)")]
    [InlineData("a.Select(f)")]
    [InlineData("ln.Select(f)")]
    [InlineData("none.Where(p).Select(f)")]
    [InlineData("none.Select(f).Where(p)")]
    public void LastBehindDefaultIfEmptyAnswersAsSystemLinqDoes(string source)
    {
        string[] links = [".DefaultIfEmpty()", ".DefaultIfEmpty(7)"];
        string[] terminals = [".Last()", ".LastOrDefault()", ".LastOrDefault(9)", ".First()", ".ElementAt(0)"];
        var chains = links.SelectMany(link => terminals.Select(terminal => source + link + terminal));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "DefaultIfEmpty");
    }
}
