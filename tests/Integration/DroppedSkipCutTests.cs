using Xunit;

namespace LinqLite.Integration.Tests;

// A Skip of nothing leaves the chain: a selector behind it then sits under the Take, and runs for every element read.
public sealed class DroppedSkipCutTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = { 10, 20, 30, 40 };
        var l = new List<int>(a);
        foreach (var n in new[] { -1, 0, 1, 2, 9 })
        {
            var calls = 0;
            int Go(int x)
            {
                calls++;
                return x + 1;
            }

            Show(n, a.Where(x => x > 0).Select(x => x).Skip(n).Select(Go).Take(2).Select(x => x).Last(), ref calls);
            Show(n, l.Where(x => x > 0).Select(x => x).Skip(n).Select(Go).Take(2).Select(x => x).Last(), ref calls);
            Show(
                n,
                a.Where(x => x > 0).Select(x => x).Skip(n).Select(Go).Take(2).Select(x => x).LastOrDefault(),
                ref calls);
            Show(
                n,
                a.Where(x => x > 0).Select(x => x).Skip(n).Select(Go).Take(3).Select(x => x).ElementAtOrDefault(1),
                ref calls);
            Show(
                n,
                l.Where(x => x > 0).Select(x => x).Skip(n).Select(Go).Take(3).Select(x => x).FirstOrDefault(),
                ref calls);
            Show(n, a.Where(x => x > 0).Select(x => x).Skip(n).Select(Go).Take(2).Select(x => x).Count(), ref calls);
            Show(
                n,
                l.Where(x => x > 0).Select(x => x).Skip(n).Select(Go).Take(2).Select(x => x).Any() ? 1 : 0,
                ref calls);
            Show(n, a.Where(x => x > 0).Select(x => x).Skip(n).Select(Go).Take(2).Select(x => x).Sum(), ref calls);
            Show(
                n,
                a.Where(x => x > 0).Select(x => x).Skip(n).Select(Go).Skip(1).Select(x => x).LastOrDefault(),
                ref calls);
        }

        static void Show(int n, int answer, ref int calls)
        {
            Console.WriteLine(n + " " + answer + " " + calls);
            calls = 0;
        }
        """;

    [Fact]
    public void TheSelectorRunsAsOftenAsUnderSystemLinqWhetherTheSkipIsDroppedOrNot() => Parity.Intercepted(Program);
}
