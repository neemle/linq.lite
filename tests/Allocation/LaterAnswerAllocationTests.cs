using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// What a later call allocates where Chunk, Distinct and Reverse answer without what System.Linq makes on the way.
public sealed class LaterAnswerAllocationTests
{
    private const long FirstCallAllowance = 48;

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] ints = new int[95];
        for (var i = 0; i < ints.Length; i++) ints[i] = i % 30;
        List<int> list = new(ints);
        byte[] bytes = { 3, 3, 1, 255, 1 };
        bool[] bools = { true, false, true };
        string[] words = { "a", "b", "a", "c" };

        var chunk = Bytes(() => new int[10]);
        var whole = Bytes(() => new int[10][]) + 9 * chunk + Bytes(() => new int[5]);

        Row("chunk-array-count", () => ints.Chunk(10).Count(), 0);
        Row("chunk-array-any", () => ints.Chunk(10).Any(), 0);
        Row("chunk-list-count", () => list.Chunk(10).Count(), 0);
        Row("chunk-list-any", () => list.Chunk(10).Any(), 0);
        Row("chunk-array-first", () => ints.Chunk(10).First(), chunk);
        Row("chunk-list-last", () => list.Chunk(5).Last(), Bytes(() => new int[5]));
        Row("chunk-array-at", () => ints.Chunk(10).ElementAt(3), chunk);
        Row("chunk-list-at", () => list.Chunk(10).ElementAtOrDefault(3), chunk);
        Row("chunk-list-array", () => list.Chunk(10).ToArray(), whole);
        Row("chunk-after-where", () => ints.Where(x => x >= 0).Chunk(10).Count(), -1);
        Row("distinct-bytes-count", () => bytes.Distinct().Count(), 0);
        Row("distinct-bools-count", () => bools.Distinct().Count(), 0);
        Row("distinct-bytes-array", () => bytes.Distinct().ToArray(), Bytes(() => new byte[3]));
        Row("distinct-bools-array", () => bools.Distinct().ToArray(), Bytes(() => new bool[2]));
        Row("distinct-int-count", () => ints.Distinct().Count(), 0);
        Row("distinct-string-count", () => words.Distinct().Count(), 0);
        Row("distinct-where-count", () => list.Where(x => x > 1).Distinct().Count(), 0);
        Row("reverse-array-sum", () => ints.Reverse().Sum(), 0);
        Row("reverse-list-sum", () => list.AsEnumerable().Reverse().Sum(), 0);
        Row("reverse-array-max", () => ints.Reverse().Max(), 0);
        Row("reverse-list-max", () => list.AsEnumerable().Reverse().Max(), 0);
        Row("reverse-array-first", () => ints.Reverse().First(), 0);
        Row("reverse-list-first", () => list.AsEnumerable().Reverse().First(), 0);
        Row("reverse-array-last", () => ints.Reverse().Last(), 0);
        Row("reverse-list-last", () => list.AsEnumerable().Reverse().Last(), 0);
        Row("reverse-array-count", () => ints.Reverse().Count(), 0);
        Row("reverse-list-count", () => list.AsEnumerable().Reverse().Count(), 0);
        Row("reverse-array-at", () => ints.Reverse().ElementAt(3), 0);
        Row("reverse-list-at", () => list.AsEnumerable().Reverse().ElementAt(3), 0);

        static long Bytes<T>(Func<T> call)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            call();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }

        static void Row<T>(string name, Func<T> call, long expected)
        {
            var first = Bytes(call);
            var later = long.MaxValue;
            for (var round = 0; round < 5; round++)
            {
                later = Math.Min(later, Bytes(call));
            }

            Console.WriteLine(name + " " + first + " " + later + " " + expected);
        }
        """;

    [Fact]
    public void LaterCallsAllocateOnlyWhatTheyReturnAndNoCallMoreThanSystemLinq()
    {
        var expected = Rows(Harness.Classic(Program));
        var generated = Harness.Run(Program);

        Assert.NotEmpty(generated.GeneratedSources);
        var actual = Rows(generated);
        Assert.Equal(expected.Select(row => row.Name), actual.Select(row => row.Name));
        Assert.All(actual.Zip(expected), pair =>
        {
            var (on, off) = pair;
            var figures = string.Create(CultureInfo.InvariantCulture, $"{on} against {off}");
            TestContext.Current.TestOutputHelper?.WriteLine(figures);
            Assert.True(on.First <= off.First + FirstCallAllowance, figures);
            Assert.True(on.Later <= off.Later, figures);
            Assert.True(on.Expected < 0 || on.Later == on.Expected, figures);
        });
    }

    private static List<(string Name, long First, long Later, long Expected)> Rows(HarnessResult result) =>
        [.. result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim().Split(' '))
            .Select(parts => (parts[0], long.Parse(parts[1], CultureInfo.InvariantCulture),
                long.Parse(parts[2], CultureInfo.InvariantCulture),
                long.Parse(parts[3], CultureInfo.InvariantCulture)))];
}
