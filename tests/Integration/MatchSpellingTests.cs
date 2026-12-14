using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MatchSpellingTests
{
    private const string Annotations = """
        using System;
        using System.Linq;

        var words = new[] { "a", "bb" };
        Console.WriteLine(words.Select(string? (x) => x).Where(x => x is not null).First(x => x!.Length > 1));
        """;

    private const string TupleNames = """
        using System;
        using System.Linq;

        var numbers = new[] { 1, 2 };
        var found = numbers.Select(x => (Left: x, Right: x + 1))
            .Select(p => (Low: p.Left, High: p.Right))
            .Single(p => p.Low > 1);
        Console.WriteLine(found);
        """;

    [Theory]
    [InlineData(Annotations)]
    [InlineData(TupleNames)]
    public void AChainWhoseElementsDifferOnlyInSpellingIsInterceptedAndAnswersAsSystemLinq(string source)
    {
        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
        Assert.Equal(3, Parity.InterceptorCount(result));
    }
}
