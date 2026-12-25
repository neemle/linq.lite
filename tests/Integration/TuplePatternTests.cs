using Xunit;

namespace LinqLite.Integration.Tests;

// A tuple element is named as ValueTuple in an is pattern, where its tuple form would read as a positional one.
public sealed class TuplePatternTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        (int A, int B)[] array = [(1, 2), (3, 4)];
        var list = new List<(int A, int B)>(array);
        IEnumerable<(int A, int B)> sequence = new Queue<(int A, int B)>(array);
        Console.WriteLine(array.Concat(sequence).Count());
        Console.WriteLine(string.Join(";", list.Concat(sequence).ToList()));
        """;

    [Fact]
    public void AConcatOfAnyOperandOfTuplesAnswersAsSystemLinq() =>
        ContinuedTerminalRun.Intercepted(Program, ["Concat.Count", "Concat.ToList"]);
}
