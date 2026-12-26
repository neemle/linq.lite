using Xunit;

namespace LinqLite.Integration.Tests;

// ToArray of two or more items behind a source without a count: the appended ones are written behind the buffered
// part, as AppendPrependN writes them, and do not go through the builder.
public sealed class WrapperBuiltTailTests
{
    private const StringComparison Ordinal = StringComparison.Ordinal;

    private const string Behaviour = """
        using System;
        using System.Linq;

        foreach (var kept in new[] { 0, 1, 4, 7, 8, 9, 23, 24, 100 })
        {
            var source = Enumerable.Range(0, kept).ToArray();
            Row(source.Where(x => Seen(x) >= 0).Append(-1).Append(-2).ToArray());
            Row(source.Where(x => x >= 0).Prepend(-1).Append(-2).ToArray());
            Row(source.Where(x => x >= 0).Prepend(-1).Prepend(-2).ToArray());
            Row(source.Where(x => x >= 0).Append(-1).Prepend(-2).Append(-3).ToArray());
            Row(source.Select(x => Seen(x)).Where(x => x > 2).Append(-1).Append(-2).ToArray());
            Row(source.Where(x => x >= 0).Concat(source).Append(-1).Append(-2).ToArray());
            Row(source.Where(x => x >= 0).Append(-1).ToArray());
        }

        static int Seen(int x)
        {
            Console.Write(x + ";");
            return x;
        }

        static void Row(int[] made) => Console.WriteLine(made.Length + " " + string.Join(",", made));
        """;

    [Fact]
    public void TheElementsAndTheCallsAreThoseOfSystemLinq() => Parity.Intercepted(Behaviour);

    [Theory]
    [InlineData("array.Where(x => x > 0).Append(7).Append(8).ToArray()")]
    [InlineData("array.Where(x => x > 0).Prepend(6).Append(7).ToArray()")]
    public void TheAppendedItemsAreWrittenBehindTheBuffer(string chain)
    {
        var program = "using System.Linq; int[] array = { 1, 2 }; var made = " + chain + ";";

        var text = string.Concat(Harness.Run(program).GeneratedSources);

        Assert.Contains("builder.ToArray(rest)", text, Ordinal);
    }
}
