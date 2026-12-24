using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// The first call of a long run of counts behind a Select makes one carrier, as System.Linq keeps one iterator.
public sealed class CountRunFirstCallTests
{
    private const long Allowed = 48;

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = { 1, 2, 3 };
        var list = new List<int> { 1, 2, 3 };
        Func<int, (int, int)> f = static x => (x, x);
        for (var round = 0; round < 3; round++)
        {
            Cost.Of(() => Linq(a, f, 9)[2]);
            Cost.Of(() => LinqSkip(list, f)[2]);
        }

        Cost.Row("array take", () => Fused(a, f, 9)[2], () => Linq(a, f, 9)[2]);
        Cost.Row("list skip", () => FusedSkip(list, f)[2], () => LinqSkip(list, f)[2]);
        Cost.Row("array take again", () => Fused(a, f, 9)[2], () => Linq(a, f, 9)[2]);
        Cost.Row("list skip again", () => FusedSkip(list, f)[2], () => LinqSkip(list, f)[2]);

        static (int, int)[] Fused(int[] a, Func<int, (int, int)> f, int n) =>
            a.Select(f).Take(n).Take(n).Take(n).Take(n).Take(n).Take(n).Take(n).ToArray();

        static (int, int)[] Linq(int[] a, Func<int, (int, int)> f, int n)
        {
            var kept = Enumerable.Select(a, f);
            for (var link = 0; link < 7; link++) kept = Enumerable.Take(kept, n);
            return Enumerable.ToArray(kept);
        }

        static (int, int)[] FusedSkip(List<int> a, Func<int, (int, int)> f) =>
            a.Select(f).Skip(0).Skip(0).Skip(0).Skip(0).Skip(0).Skip(0).Skip(0).ToArray();

        static (int, int)[] LinqSkip(List<int> a, Func<int, (int, int)> f)
        {
            var kept = Enumerable.Select(a, f);
            for (var link = 0; link < 7; link++) kept = Enumerable.Skip(kept, 0);
            return Enumerable.ToArray(kept);
        }

        static class Cost
        {
            public static void Row(string name, Func<object> generated, Func<object> linq)
            {
                var (made, first) = Of(generated);
                var (reference, second) = Of(linq);
                Console.WriteLine(name + "|" + made + "|" + reference + "|" + first + "|" + second);
            }

            public static (long Bytes, object Result) Of(Func<object> go)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                var result = go();
                return (GC.GetAllocatedBytesForCurrentThread() - before, result);
            }
        }
        """;

    [Fact]
    public void AFirstCallBehindSevenCountsAllocatesAtMostTheAllowedBytesMoreAndALaterOneNoMore()
    {
        var result = AllocationConsumer.Run(Program, "-p:Configuration=Release", "-p:TieredCompilation=false");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal(18, result.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1));
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|')).ToArray();
        Assert.Equal(4, rows.Length);
        Assert.All(rows, row => Assert.Equal(row[4], row[3]));
        Assert.All(rows, row => Assert.True(
            Bytes(row[1]) <= Bytes(row[2]) + (row[0].EndsWith("again", StringComparison.Ordinal) ? 0 : Allowed),
            string.Join(' ', row)));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);
}
