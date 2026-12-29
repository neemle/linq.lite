using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// Distinct and Union last: the array or list is copied out of the set, as DistinctIterator and UnionIterator do.
public sealed class SetCopyAllocationTests
{
    private const long FirstCallAllowance = 48;

    // One element type a row, so that every row meets an empty array pool.
    private const string Program = """
        using System;
        using System.Linq;

        var arrays = new OfArray[2000];
        var lists = new OfList[2000];
        var joined = new OfUnion[2000];
        var listed = new OfUnionList[2000];
        var filtered = new OfWhere[2000];
        var values = new OfStruct[2000];
        for (var i = 0; i < 2000; i++)
        {
            arrays[i] = new OfArray(i);
            lists[i] = new OfList(i);
            joined[i] = new OfUnion(i);
            listed[i] = new OfUnionList(i);
            filtered[i] = new OfWhere(i);
            values[i] = new OfStruct(i);
        }

        var more = new OfUnion[] { new(-1), new(1) };
        var tail = new OfUnionList[] { new(-1), new(1) };

        Row("array", () => arrays.Distinct().ToArray().Length);
        Row("list", () => lists.Distinct().ToList().Count);
        Row("union", () => joined.Union(more).ToArray().Length);
        Row("union-list", () => listed.Union(tail).ToList().Count);
        Row("where", () => filtered.Where(x => x.Value % 2 == 0).Distinct().ToArray().Length);
        Row("struct", () => values.Distinct().ToArray().Length);

        static void Row(string name, Func<int> call)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            var count = call();
            var first = GC.GetAllocatedBytesForCurrentThread() - before;
            var later = long.MaxValue;
            for (var round = 0; round < 5; round++)
            {
                before = GC.GetAllocatedBytesForCurrentThread();
                call();
                later = Math.Min(later, GC.GetAllocatedBytesForCurrentThread() - before);
            }

            Console.WriteLine(name + " " + count + " " + first + " " + later);
        }

        record OfArray(int Value);
        record OfList(int Value);
        record OfUnion(int Value);
        record OfUnionList(int Value);
        record OfWhere(int Value);
        record struct OfStruct(int Value);
        """;

    [Fact]
    public void TheFirstAndLaterCallsAllocateNoMoreThanSystemLinq()
    {
        var expected = Rows(Harness.Classic(Program));
        var generated = Harness.Run(Program);

        Assert.NotEmpty(generated.GeneratedSources);
        var actual = Rows(generated);
        Assert.Equal(expected.Select(row => (row.Name, row.Count)), actual.Select(row => (row.Name, row.Count)));
        Assert.All(actual.Zip(expected), pair =>
        {
            var (on, off) = pair;
            var figures = string.Create(CultureInfo.InvariantCulture, $"{on} against {off}");
            TestContext.Current.TestOutputHelper?.WriteLine(figures);
            Assert.True(on.First <= off.First + FirstCallAllowance, figures);
            Assert.True(on.Later <= off.Later, figures);
        });
    }

    private static List<(string Name, int Count, long First, long Later)> Rows(HarnessResult result) =>
        [.. result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim().Split(' '))
            .Select(parts => (parts[0], int.Parse(parts[1], CultureInfo.InvariantCulture),
                long.Parse(parts[2], CultureInfo.InvariantCulture),
                long.Parse(parts[3], CultureInfo.InvariantCulture)))];
}
