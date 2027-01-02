using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// What a later call allocates where a later operator answers without what System.Linq makes on the way.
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
        int[] others = { 3, 5, 7, 200, 201 };
        List<int> listed = new(others);
        byte[] moreBytes = { 1, 7, 9 };
        List<byte> listedBytes = new(moreBytes);
        string[] moreWords = { "c", "d" };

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
        Row("index-array-array", () => ints.Index().ToArray(), Bytes(() => new (int, int)[95]));
        Row("index-list-array", () => list.Index().ToArray(), Bytes(() => new (int, int)[95]));
        // A non-empty array behind DefaultIfEmpty costs what the bare array chain costs.
        Row("default-array-count", () => ints.DefaultIfEmpty().Count(), Later(() => ints.Count()));
        Row("default-array-first", () => ints.DefaultIfEmpty().First(), Later(() => ints.First()));
        Row("default-array-any", () => ints.DefaultIfEmpty().Any(), Later(() => ints.Any()));
        Row("default-array-sum", () => ints.DefaultIfEmpty().Sum(), Later(() => ints.Sum()));
        Row("default-array-max", () => ints.DefaultIfEmpty().Max(), Later(() => ints.Max()));
        Row("default-array-where-count", () => ints.DefaultIfEmpty().Where(x => x > 3).Count(),
            Later(() => ints.Where(x => x > 3).Count()));
        Row("default-array-where-list", () => ints.DefaultIfEmpty().Where(x => x > 3).ToList(),
            Later(() => ints.Where(x => x > 3).ToList()));
        Row("distinct-bytes-count", () => bytes.Distinct().Count(), 0);
        Row("distinct-bools-count", () => bools.Distinct().Count(), 0);
        Row("distinct-bytes-array", () => bytes.Distinct().ToArray(), Bytes(() => new byte[3]));
        Row("distinct-bools-array", () => bools.Distinct().ToArray(), Bytes(() => new bool[2]));
        Row("distinct-int-count", () => ints.Distinct().Count(), 0);
        Row("distinct-string-count", () => words.Distinct().Count(), 0);
        Row("distinct-where-count", () => list.Where(x => x > 1).Distinct().Count(), 0);
        // Figures out of Union, Except, Intersect and the By forms over quiet keys: nothing once the first call ran.
        Row("union-bytes-count", () => bytes.Union(moreBytes).Count(), 0);
        Row("union-int-count", () => ints.Union(others).Count(), 0);
        Row("union-list-count", () => ints.Union(listed).Count(), 0);
        Row("union-int-sum", () => ints.Union(others).Sum(), 0);
        Row("union-string-count", () => words.Union(moreWords).Count(), 0);
        Row("except-bytes-count", () => bytes.Except(moreBytes).Count(), 0);
        Row("except-bytes-sum", () => bytes.Except(listedBytes).Sum(x => x), 0);
        Row("except-int-count", () => ints.Except(others).Count(), 0);
        Row("except-int-sum", () => ints.Except(listed).Sum(), 0);
        Row("except-string-count", () => words.Except(moreWords).Count(), 0);
        Row("intersect-bytes-count", () => bytes.Intersect(moreBytes).Count(), 0);
        Row("intersect-int-count", () => ints.Intersect(others).Count(), 0);
        Row("intersect-list-count", () => list.Intersect(listed).Count(), 0);
        Row("intersect-string-count", () => words.Intersect(moreWords).Count(), 0);
        Row("distinct-by-count", () => ints.DistinctBy(x => x % 7).Count(), 0);
        Row("distinct-by-byte-sum", () => ints.DistinctBy(x => (byte)x).Sum(), 0);
        Row("union-by-count", () => ints.UnionBy(others, x => x % 7).Count(), 0);
        Row("union-by-sum", () => ints.UnionBy(listed, x => (byte)x).Sum(), 0);
        Row("except-by-count", () => ints.ExceptBy(others, x => x % 7).Count(), 0);
        Row("except-by-byte-sum", () => ints.ExceptBy(moreBytes, x => (byte)x).Sum(), 0);
        Row("intersect-by-count", () => ints.IntersectBy(others, x => x % 11).Count(), 0);
        Row("intersect-by-byte-sum", () => ints.IntersectBy(moreBytes, x => (byte)x).Sum(), 0);
        // The set is given back where the counting is not the common walk's, and from outside a cursor's try.
        Row("except-skip-count", () => ints.Except(others).Skip(1).Count(), 0);
        Row("except-many-count", () => ints.Except(others).SelectMany(x => Array.Empty<byte>()).Count(), 0);
        Row("except-zip-count", () => ints.Except(others).Zip(others).Count(), 0);
        Row("intersect-zip-sum", () => ints.Intersect(listed).Zip(listed, (x, y) => x + y).Sum(), 0);
        // The first call at a site over nothing and over one element, where the reference makes little or no set.
        int[] nothing = new int[0];
        int[] single = { 4 };
        Row("distinct-by-nothing", () => nothing.DistinctBy(x => x % 7).Count(), 0);
        Row("distinct-by-single", () => single.DistinctBy(x => x % 7).Count(), 0);
        Row("union-sum-nothing", () => nothing.Union(nothing).Sum(), 0);
        Row("union-sum-single", () => single.Union(single).Sum(), 0);
        Row("union-count-nothing", () => nothing.Union(nothing).Count(), 0);
        Row("union-by-nothing", () => nothing.UnionBy(nothing, x => x % 7).Count(), 0);
        Row("except-nothing", () => nothing.Except(nothing).Count(), 0);
        Row("except-by-nothing", () => nothing.ExceptBy(nothing, x => x % 7).Count(), 0);
        Row("intersect-single", () => single.Intersect(single).Count(), 0);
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

        static long Later<T>(Func<T> call)
        {
            var least = long.MaxValue;
            for (var round = 0; round < 5; round++)
            {
                least = Math.Min(least, Bytes(call));
            }

            return least;
        }

        static void Row<T>(string name, Func<T> call, long expected)
        {
            var first = Bytes(call);
            var later = Later(call);

            Console.WriteLine(name + " first|" + first);
            Console.WriteLine(name + " later|" + later);
            Console.WriteLine(name + " expected|" + expected);
        }
        """;

    [Fact]
    public void LaterCallsAllocateOnlyWhatTheyReturnAndNoCallMoreThanSystemLinq()
    {
        var (classic, _) = FreshRuns.Least(Program, "-p:LinqLiteEnabled=false");
        var (generated, run) = FreshRuns.Least(Program);

        Assert.Contains(run.GeneratedFiles, file => file.Contains("InterceptsLocation(", StringComparison.Ordinal));
        Assert.Equal(classic.Keys, generated.Keys);
        Assert.All(Rows(generated).Zip(Rows(classic)), pair =>
        {
            var (on, off) = pair;
            var figures = string.Create(CultureInfo.InvariantCulture, $"{on} against {off}");
            TestContext.Current.TestOutputHelper?.WriteLine(figures);
            Assert.True(on.First <= off.First + FirstCallAllowance, figures);
            Assert.True(on.Later <= off.Later, figures);
            Assert.True(on.Expected < 0 || on.Later == on.Expected, figures);
        });
    }

    private static IEnumerable<(string Name, long First, long Later, long Expected)> Rows(
        Dictionary<string, double> figures) =>
        figures.Keys.Where(key => key.EndsWith(" first", StringComparison.Ordinal))
            .Select(key => key[..key.IndexOf(' ', StringComparison.Ordinal)])
            .Select(name => (name, (long)figures[name + " first"], (long)figures[name + " later"],
                (long)figures[name + " expected"]));
}
