using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// Min and Max over int over one chain per partition state: only delivered elements take part, the selected value is
// compared, and a chain that delivers nothing raises.
public sealed class PartitionExtremeTests
{
    private const string Header = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Text;

        int[][] sources =
        {
            new[] { 9, 5, 7, 6, 8 }, new[] { 1, 5, 7, 6, 8 }, new[] { 5, 4, 9, 6, 7 }, new[] { 5, 6, 7, 4, 1 },
            new[] { 4, 7, 7, 3, 3, 7 }, new[] { 0, int.MinValue, int.MaxValue, 5, 6 },
            new[] { int.MaxValue, 3, 4, int.MinValue }, new[] { 5, 5, 5 }, new[] { 6 }, new int[0],
        };


        """;

    private const string Runtime = """

        static class T
        {
            public static readonly StringBuilder Trace = new();

            public static void Write(string label, int[] source, Func<int> go)
            {
                Trace.Clear();
                string outcome;
                try { outcome = "= " + go(); }
                catch (Exception e) { outcome = "! " + e.GetType().Name; }
                Console.WriteLine(label + " of " + string.Join(",", source) + " " + outcome + Trace);
            }
        }

        static class W
        {
            public static bool P(int x)
            {
                T.Trace.Append(" p").Append(x);
                return x != 5;
            }

            public static int S(int x)
            {
                T.Trace.Append(" s").Append(x);
                return ~x;
            }
        }
        """;

    private static readonly string[] Chains =
    [
        ".Skip(1).Take(3)",
        ".Select(W.S).Skip(1).Take(3)",
        ".Skip(1).Take(3).Select(W.S)",
        ".Skip(1).Take(3).Where(W.P)",
        ".Where(W.P).Skip(1)",
        ".Where(W.P).Skip(1).Take(2)",
        ".Select(W.S).Where(W.P).Skip(1)",
        ".Where(W.P).Skip(1).Where(W.P).Take(2)",
        ".Where(W.P).Skip(1).Select(W.S)",
        ".Where(W.P).Take(3).Select(W.S).Skip(1)",
    ];

    // Upto is the element that fills the limit.
    private static readonly ArmedRow[] Limited =
    [
        new(".Skip(1).Take(3)"),
        new(".Select(W.U).Skip(1).Take(2)", 3, From: 2),
        new(".Skip(1).Take(2).Where(W.P)", 3, From: 2),
        new(".Where(W.P).Take(2)", 3),
        new(".Where(W.P).Skip(1).Take(2)", 4),
        new(".Where(W.P).Skip(1).Where(W.Q).Take(2)", 4),
        new(".Where(W.P).Take(3).Where(W.Q).Take(9)", 4),
        new(".Where(W.P).Take(3).Select(W.U)", 4),
    ];

    private static readonly ArmedRow[] Empty =
    [
        new(".Skip(9)"),
        new(".Take(0)"),
        new(".Select(W.U).Skip(9)"),
        new(".Where(W.P).Take(0)"),
        new(".Where(W.P).Take(2).Skip(2)"),
        new(".Where(W.P).Take(2).Select(W.U).Skip(2)"),
        new(".Where(W.P).Take(0).Where(W.Q)"),
    ];

    private static readonly ArmedRow[] PastTheEnd =
    [
        new(".Where(W.P).Skip(9)", 5),
        new(".Where(W.P).Skip(9).Take(2)", 5),
        new(".Where(W.P).Skip(9).Select(W.U)", 5),
    ];

    [Theory]
    [InlineData("Min", "5", "= -8 s5 s7 s6")]
    [InlineData("Max", "7", "= -6 s5 s7 s6")]
    public void AnExtremeOnASkippedElementOrPastTheLimitDoesNotWin(string method, string kept, string selected)
    {
        var text = new StringBuilder(Header).Append("foreach (var source in sources)\n{\n");
        foreach (var root in new[] { "source", "new List<int>(source)" })
        {
            foreach (var call in Chains.Select(chain => chain + "." + method + "()"))
            {
                text.Append("    T.Write(\"" + call + "\", source, () => " + root + call + ");\n");
            }
        }

        var result = Parity.Intercepted(text.Append("}\n").Append(Runtime).ToString());

        Assert.Equal(
            2 * Chains.Sum(chain => Parity.Links("a" + chain + ".Min()")), Parity.InterceptorCount(result));
        var lines = ArmedPrograms.Lines(result);
        var least = method == "Min" ? "1,5,7,6,8" : "9,5,7,6,8";
        Assert.Contains(".Skip(1).Take(3)." + method + "() of " + least + " = " + kept, lines);
        Assert.Contains(".Skip(1).Take(3).Select(W.S)." + method + "() of 9,5,7,6,8 " + selected, lines);
        Assert.Contains(".Where(W.P).Skip(1)." + method + "() of 6 ! InvalidOperationException p6", lines);
    }

    [Theory]
    [InlineData("Min()")]
    [InlineData("Max()")]
    public void NothingIsReadOrCalledAfterTheElementThatFillsTheLimit(string terminal)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(Limited, terminal));

        Assert.All(lines, line => Assert.Contains(" = ", line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Min()")]
    [InlineData("Max()")]
    public void NoElementRaisesAfterTheCallsThatFoundNone(string terminal)
    {
        var none = ArmedPrograms.Lines(ArmedPrograms.Answered(Empty, terminal));
        var past = ArmedPrograms.Lines(ArmedPrograms.Answered(PastTheEnd, terminal));

        Assert.All(none, line => Assert.EndsWith(
            " ! InvalidOperationException ", line, StringComparison.Ordinal));
        Assert.All(past, line => Assert.EndsWith(
            " ! InvalidOperationException  p1 p2 p3 p4 p5", line, StringComparison.Ordinal));
    }
}
