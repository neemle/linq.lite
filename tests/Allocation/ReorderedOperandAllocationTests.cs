using System.Globalization;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// Named arguments written in another order than declared cost no more bytes than under System.Linq (LINQ-516).
public sealed class ReorderedOperandAllocationTests
{
    // Each line: the chain, the length, the answer and the bytes of one call after the first ones.
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var length in new[] { 0, 1, 5, 100 })
        {
            var a = Enumerable.Range(1, length).ToArray();
            var l = new List<int>(a);
            var b = new[] { 2, 4, 9 };
            var h = new HashSet<int> { 4, 5 };
            Cost.Of("zip3 list", length, () => a.Zip(third: l, second: b).Count());
            Cost.Of("zip3 set", length, () => a.Zip(third: h, second: l).ToArray().Length);
            Cost.Of("zip3 range", length, () => a.Zip(third: Enumerable.Range(1, 3), second: l).Count());
            Cost.Of("zip selector", length, () => a.Zip(resultSelector: (int x, int y) => x + y, second: l).Count());
            Cost.Of("union", length, () => a.Union(comparer: null, second: l).ToArray().Length);
            Cost.Of("except", length, () => l.Except(comparer: null, second: b).Count());
            Cost.Of("intersect", length, () => a.Intersect(comparer: null, second: l).ToList().Count);
            Cost.Of("union by", length, () => a.UnionBy(keySelector: x => x % 3, second: b).Count());
            Cost.Of("except by", length, () => a.ExceptBy(keySelector: x => x % 3, second: l).ToArray().Length);
            Cost.Of("intersect by", length, () => a.IntersectBy(keySelector: x => x % 3, second: b).Count());
            Cost.Of("join", length, () => a.Join(resultSelector: (int x, int y) => x + y,
                innerKeySelector: y => y, outerKeySelector: x => x, inner: l).Count());
            Cost.Of("group join", length, () => a.GroupJoin(resultSelector: (int x, IEnumerable<int> ys) => x,
                innerKeySelector: y => y, outerKeySelector: x => x, inner: b).ToArray().Length);
            Cost.Of("left join", length, () => a.LeftJoin(resultSelector: (int x, int y) => x + y,
                innerKeySelector: y => y, outerKeySelector: x => x, inner: l).Count());
            Cost.Of("right join", length, () => l.RightJoin(resultSelector: (int x, int y) => x + y,
                innerKeySelector: y => y, outerKeySelector: x => x, inner: b).Count());
            Cost.Of("static concat", length, () => Enumerable.Concat(second: l, first: a).ToArray().Length);
            Cost.Of("static union", length, () => Enumerable.Union(second: l, first: a).Count());
            Cost.Of("static except", length, () => Enumerable.Except(second: b, first: a).Count());
            Cost.Of("static intersect", length, () => Enumerable.Intersect(second: l, first: a).Count());
            Cost.Of("static zip", length, () => Enumerable.Zip(second: l, first: a).ToArray().Length);
            Cost.Of("static zip3", length, () => Enumerable.Zip(third: l, second: b, first: a).Count());
            Cost.Of("static join", length, () => Enumerable.Join(outer: a, inner: l, outerKeySelector: x => x,
                innerKeySelector: y => y, resultSelector: (x, y) => x + y).Count());
            Cost.Of("static group join", length, () => Enumerable.GroupJoin(inner: b, outer: a,
                innerKeySelector: y => y, outerKeySelector: x => x, resultSelector: (x, ys) => x).ToArray().Length);
            Cost.Of("static left join", length, () => Enumerable.LeftJoin(outer: l, inner: b,
                outerKeySelector: x => x, innerKeySelector: y => y, resultSelector: (x, y) => x + y).Count());
            Cost.Of("static right join", length, () => Enumerable.RightJoin(inner: l, outer: a,
                innerKeySelector: y => y, outerKeySelector: x => x, resultSelector: (x, y) => x + y).Count());
        }

        static class Cost
        {
            public static void Of(string name, int length, Func<int> chain)
            {
                var made = 0;
                for (var warm = 0; warm < 8; warm++) made = chain();
                var before = GC.GetAllocatedBytesForCurrentThread();
                made = chain();
                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                Console.WriteLine(name + " " + length + " " + made + "|" + bytes);
            }
        }
        """;

    [Fact]
    public void AChainWithReorderedNamedArgumentsAllocatesNoMoreThanSystemLinq()
    {
        string[] properties = ["-p:Configuration=Release", "-p:TieredCompilation=false"];

        var off = ConsumerBuild.Run(Program, [.. properties, "-p:LinqLiteEnabled=false"]);
        var on = ConsumerBuild.Run(Program, properties);

        Assert.True(off.ExitCode == 0, off.BuildLog + off.Output);
        Assert.True(on.ExitCode == 0, on.BuildLog + on.Output);
        Assert.Contains("0 Warning(s)", on.BuildLog, StringComparison.Ordinal);
        var intercepted = "\"ruleId\": \"" + ReportDescriptors.InterceptedId + "\"";
        Assert.InRange(on.ErrorLog.Split('\n').Count(line => line.Contains(intercepted, StringComparison.Ordinal)),
            24, int.MaxValue);
        var (reference, generated) = (Rows(off.Output), Rows(on.Output));
        Assert.Equal(96, reference.Count);
        Assert.Equal(reference.Select(row => row.Answer), generated.Select(row => row.Answer));
        var more = generated.Zip(reference).Where(pair => pair.First.Bytes > pair.Second.Bytes)
            .Select(pair => pair.First.Answer + ": " + pair.First.Bytes + " > " + pair.Second.Bytes);
        Assert.Equal(string.Empty, string.Join("; ", more));
    }

    private static List<(string Answer, long Bytes)> Rows(string output) =>
    [
        .. output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r').Split('|'))
            .Select(parts => (parts[0], long.Parse(parts[1], CultureInfo.InvariantCulture))),
    ];
}
