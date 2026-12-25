using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EnumDescendingOrderTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        enum Shade { Red, Green, Blue }

        enum Wide : long { Low, High = 5000000000 }

        static class Program
        {
            static void Main()
            {
                var a = new[] { Shade.Blue, Shade.Red, (Shade)9, Shade.Green, Shade.Blue };
                var l = new List<Shade>(a);
                var w = new[] { Wide.High, Wide.Low, Wide.High };
                Show("a.ToList", () => a.OrderDescending().ToList());
                Show("a.ToArray", () => a.OrderDescending().ToArray());
                Show("l.ToList", () => l.OrderDescending().ToList());
                Show("l.ToArray", () => l.OrderDescending().ToArray());
                Show("where.ToList", () => a.Where(x => x != Shade.Red).OrderDescending().ToList());
                Show("where.ToArray", () => l.Where(x => x != Shade.Red).OrderDescending().ToArray());
                Show("wide.ToList", () => w.OrderDescending().ToList());
                Show("wide.ToArray", () => w.OrderDescending().ToArray());
            }

            static void Show<T>(string name, Func<IEnumerable<T>> run)
            {
                var result = run();
                for (var warm = 0; warm < 3; warm++)
                {
                    result = run();
                }

                var least = long.MaxValue;
                for (var round = 0; round < 3; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    result = run();
                    least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
                }

                Console.WriteLine(name + "|" + string.Join(",", result) + "|" + least);
            }
        }
        """;

    [Fact]
    public void ADownwardSortOfAnEnumAnswersAsSystemLinqAndAllocatesNoMore()
    {
        var classic = Harness.Classic(Program);
        var generated = Harness.Run(Program);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(classic.Failure);
        Assert.Null(generated.Failure);
        Assert.True(Parity.InterceptorCount(generated) >= 8, "A chain was not intercepted.");
        var expected = Rows(classic.Output);
        var actual = Rows(generated.Output);
        Assert.Equal(expected.Select(row => row.Answer), actual.Select(row => row.Answer));
        Assert.All(expected.Zip(actual), pair => Assert.True(pair.Second.Bytes <= pair.First.Bytes,
            $"{pair.First.Answer}: System.Linq {pair.First.Bytes} bytes, generated {pair.Second.Bytes} bytes"));
    }

    private static List<(string Answer, long Bytes)> Rows(string output) =>
    [
        .. output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r'))
            .Select(line => (line[..line.LastIndexOf('|')],
                long.Parse(line.AsSpan(line.LastIndexOf('|') + 1), CultureInfo.InvariantCulture))),
    ];
}
