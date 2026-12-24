using Xunit;

namespace LinqLite.Integration.Tests;

// Last and LastOrDefault over one chain per partition state: one read, a bounded forward scan, or a scan from the end.
public sealed class PartitionLastTests
{
    private static readonly ArmedRow[] ReadOnce =
    [
        new(".Skip(1)"),
        new(".Take(9)"),
        new(".Skip(1).Take(2)"),
        new(".Select(W.G).Skip(0)", Only: 5),
        new(".Select(W.G).Skip(1)", Only: 5),
        new(".Select(W.G).Take(5)", Only: 5),
        new(".Select(W.G).Take(9)", Only: 5),
        new(".Select(W.G).Skip(1).Take(2)", Only: 3),
        new(".Skip(1).Take(2).Select(W.G)", Only: 3),
    ];

    // The last element read fills the limit or ends the source; a selector behind the last partition runs once.
    private static readonly ArmedRow[] Forward =
    [
        new(".Skip(1).Take(2).Where(W.P)", 3, From: 2),
        new(".Skip(1).Take(2).Where(W.P).Select(W.G)", 3, 3, From: 2),
        new(".Where(W.P).Skip(1)", 5),
        new(".Where(W.P).Skip(1).Take(2)", 4),
        new(".Where(W.P).Take(2).Skip(1)", 3),
        new(".Where(W.P).Select(W.U).Skip(1)", 5),
        new(".Where(W.P).Select(W.U).Skip(1).Take(2)", 4),
        new(".Select(W.U).Where(W.P).Skip(0)", 5),
        new(".Select(W.U).Where(W.P).Skip(1).Take(2)", 4),
        new(".Select(W.U).Where(W.P).Select(W.U).Take(2)", 3),
        new(".Skip(1).Where(W.P).Take(2)", 4, From: 2),
        new(".Where(W.P).Skip(1).Where(W.Q).Take(2)", 4),
        new(".Where(W.P).Take(2).Where(W.Q).Take(9)", 3),
        new(".Where(W.P).Take(4).Where(W.Q).Take(2)", 3),
        new(".Where(W.P).Take(3).Where(W.Q).Select(W.G)", 4, 4),
        new(".Where(W.P).Skip(1).Select(W.G)", 5, 5),
        new(".Where(W.P).Skip(1).Take(2).Select(W.G)", 4, 4),
        new(".Where(W.P).Take(3).Select(W.G).Skip(1)", 4, 4),
    ];

    private static readonly ArmedRow[] FromTheEnd =
    [
        new(".Where(W.P).Skip(-1)", 5, From: 5),
        new(".Where(W.P).Skip(0)", 5, From: 5),
        new(".Where(W.P).Select(W.G).Skip(-1)", 5, 5, From: 5),
        new(".Where(W.P).Select(W.G).Skip(0)", 5, 5, From: 5),
        new(".Where(W.P).Skip(0).Select(W.G).Skip(-1)", 5, 5, From: 5),
    ];

    private static readonly ArmedRow[] Empty =
    [
        new(".Skip(9)"),
        new(".Take(2).Skip(2)"),
        new(".Select(W.G).Skip(9)"),
        new(".Where(W.P).Take(0)"),
        new(".Where(W.P).Take(2).Skip(2)"),
        new(".Where(W.P).Take(2).Select(W.G).Skip(2)"),
        new(".Where(W.P).Take(0).Where(W.Q).Select(W.G)"),
    ];

    private static readonly ArmedRow[] PastTheEnd =
    [
        new(".Where(W.P).Skip(9)", 5),
        new(".Where(W.P).Skip(9).Take(2)", 5),
        new(".Where(W.P).Skip(9).Select(W.G)", 5),
        new(".Where(W.P).Skip(int.MaxValue)", 5),
        new(".Where(W.P).Skip(int.MaxValue).Skip(int.MaxValue)", 5),
    ];

    [Theory]
    [InlineData("Last()")]
    [InlineData("LastOrDefault()")]
    public void AWindowReadsItsLastElementAndRunsTheSelectorOnItAlone(string terminal)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(ReadOnce, terminal));

        Assert.Contains("array.Skip(1).Take(2)." + terminal + " = 3", lines);
        Assert.Contains("list.Select(W.G).Skip(1).Take(2)." + terminal + " = 30 g3", lines);
        Assert.Contains("list.Select(W.G).Take(9)." + terminal + " = 50 g5", lines);
    }

    [Theory]
    [InlineData("Last()")]
    [InlineData("LastOrDefault()")]
    public void ALiveSkipOrTakeIsScannedForwardsAndNothingRunsAfterTheElementThatFillsTheLimit(string terminal)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(Forward, terminal));

        Assert.Contains("array.Where(W.P).Skip(1)." + terminal + " = 5 p1 p2 p3 p4 p5", lines);
        Assert.Contains("list.Where(W.P).Select(W.U).Skip(1).Take(2)." + terminal + " = 4 p1 u1 p2 p3 u3 p4 u4", lines);
        Assert.Contains("list.Where(W.P).Skip(1).Take(2).Select(W.G)." + terminal + " = 40 p1 p2 p3 p4 g4", lines);
    }

    [Theory]
    [InlineData("Last()")]
    [InlineData("LastOrDefault()")]
    public void ADeadSkipOverAWhereLeavesTheScanFromTheEnd(string terminal)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(FromTheEnd, terminal));

        Assert.Contains("array.Where(W.P).Skip(0)." + terminal + " = 5 p5", lines);
        Assert.Contains("list.Where(W.P).Select(W.G).Skip(-1)." + terminal + " = 50 p5 g5", lines);
    }

    [Theory]
    [InlineData("Last()", " ! InvalidOperationException ")]
    [InlineData("LastOrDefault()", " = 0")]
    public void NothingLeftCallsNoLambdaAndASkipPastTheEndRunsThePredicateOnEveryElement(
        string terminal,
        string outcome)
    {
        var none = ArmedPrograms.Lines(ArmedPrograms.Answered(Empty, terminal));
        var past = ArmedPrograms.Lines(ArmedPrograms.Answered(PastTheEnd, terminal));

        Assert.All(none, line => Assert.EndsWith(outcome, line, StringComparison.Ordinal));
        Assert.All(past, line => Assert.EndsWith(outcome + " p1 p2 p3 p4 p5", line, StringComparison.Ordinal));
    }
}
