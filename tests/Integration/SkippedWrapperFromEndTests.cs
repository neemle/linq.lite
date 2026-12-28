using Xunit;

namespace LinqLite.Integration.Tests;

// ElementAt from the end of a Skip and a Take over an Append walks the parts and answers as System.Linq does.
public sealed class SkippedWrapperFromEndTests
{
    private const string Program = """
        using System;
        using System.Linq;

        foreach (var array in new[] { new int[0], new[] { 1 }, new[] { 1, 2, 3, 4 } })
        {
            Console.WriteLine(array.Append(9).Skip(1).Take(3).ElementAtOrDefault(^1));
            Console.WriteLine(array.Append(9).Skip(1).Take(3).ElementAtOrDefault(^3));
        }
        """;

    [Fact]
    public void AnElementFromTheEndOfASkipTakenWrapperIsAnsweredAsSystemLinqAnswersIt() =>
        ContinuedTerminalRun.Intercepted(
            Program, "Append.Skip.Take.ElementAtOrDefault", "Append.Skip.Take.ElementAtOrDefault");
}
