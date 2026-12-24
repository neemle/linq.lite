using Xunit;

namespace LinqLite.Integration.Tests;

// Any, First and FirstOrDefault over one chain per partition state touch the one element System.Linq touches.
public sealed class PartitionFrontTests
{
    // Any answers from the length of these: it reads no element and calls no selector.
    private static readonly ArmedRow[] Counted =
    [
        new(".Skip(1).Take(2)"),
        new(".Select(W.G).Skip(1).Take(2)", Only: 2),
        new(".Skip(1).Take(2).Select(W.G)", Only: 2),
        new(".Select(W.G).Skip(-1)", Only: 1),
        new(".Select(W.G).Skip(0)", Only: 1),
        new(".Select(W.G).Skip(1)", Only: 2),
    ];

    private static readonly ArmedRow[] Asked =
    [
        new(".Skip(1).Take(3).Where(W.P)", 3),
        new(".Skip(1).Where(W.P).Select(W.G)", 3, 3),
        new(".Select(W.U).Skip(1).Take(3).Where(W.P)", 3, From: 2),
        new(".Where(W.P).Skip(1)", 3),
        new(".Where(W.P).Skip(1).Take(2)", 3),
        new(".Where(W.P).Take(2).Skip(1)", 3),
        new(".Where(W.P).Select(W.G).Skip(1)", 3, 3),
        new(".Where(W.P).Select(W.G).Skip(1).Take(2)", 3, 3),
        new(".Select(W.U).Where(W.P).Skip(1)", 3),
        new(".Select(W.U).Where(W.P).Select(W.G).Skip(1)", 3, 3),
        new(".Skip(1).Where(W.P).Skip(1)", 4, From: 2),
        new(".Skip(1).Where(W.P).Select(W.G).Skip(1)", 4, 4, From: 2),
        new(".Where(W.P).Skip(1).Where(W.Q).Select(W.G)", 3, 3),
        new(".Where(W.P).Skip(1).Where(W.Q).Skip(1)", 4),
        new(".Where(W.P).Take(3).Where(W.Q).Skip(1).Take(5)", 3),
        new(".Where(W.P).Skip(1).Select(W.G)", 3, 3),
        new(".Where(W.P).Take(3).Select(W.G).Skip(1)", 3, 3),
        new(".Where(W.P).Skip(1).Select(W.G).Skip(1)", 4, 4),
        new(".Where(W.P).Select(W.G).Skip(-1)", 1, 1),
        new(".Where(W.P).Select(W.G).Skip(0)", 1, 1),
        new(".Where(W.P).Skip(0).Select(W.G).Skip(1)", 3, 3),
    ];

    // Nothing is left, or the index is above int.MaxValue: no lambda is called.
    private static readonly ArmedRow[] Empty =
    [
        new(".Skip(9)"),
        new(".Take(2).Skip(2)"),
        new(".Select(W.G).Skip(9)"),
        new(".Where(W.P).Take(0)"),
        new(".Where(W.P).Take(2).Skip(2)"),
        new(".Where(W.P).Take(2).Select(W.G).Skip(2)"),
        new(".Where(W.P).Take(0).Where(W.Q).Select(W.G)"),
        new(".Where(W.P).Skip(int.MaxValue).Skip(int.MaxValue)"),
        new(".Where(W.P).Select(W.G).Skip(int.MaxValue).Skip(int.MaxValue)"),
        new(".Where(W.P).Skip(int.MaxValue).Skip(int.MaxValue).Select(W.G)"),
        new(".Select(W.U).Where(W.P).Skip(int.MaxValue).Skip(int.MaxValue)"),
        new(".Where(W.P).Skip(1).Where(W.Q).Skip(int.MaxValue).Skip(int.MaxValue)"),
    ];

    private static readonly ArmedRow[] Refused =
    [
        new(".Where(W.P).Select(W.G).Skip(1)", 3),
        new(".Where(W.P).Skip(1).Select(W.G)", 3),
        new(".Where(W.P).Take(3).Select(W.G).Skip(1)", 3),
    ];

    [Fact]
    public void AnyOverAWindowOfElementsCallsNoSelector()
    {
        var rows = Counted.Select(row => row with { Only = 0 }).ToList();

        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(rows, "Any()"));

        Assert.All(lines, line => Assert.EndsWith(" = True", line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("First()")]
    [InlineData("FirstOrDefault()")]
    public void TheFirstOfAWindowRunsTheSelectorOnThatElementAlone(string terminal)
    {
        var result = ArmedPrograms.Answered(Counted, terminal);

        Assert.Contains("array.Select(W.G).Skip(1).Take(2)." + terminal + " = 20 g2", ArmedPrograms.Lines(result));
        Assert.Contains("list.Select(W.G).Skip(0)." + terminal + " = 10 g1", ArmedPrograms.Lines(result));
    }

    [Theory]
    [InlineData("Any()", "True", "True")]
    [InlineData("First()", "30", "4")]
    [InlineData("FirstOrDefault()", "30", "4")]
    public void TheSourceIsAskedForTheElementAtTheSkipCountAndNothingRunsAfterIt(
        string terminal,
        string selected,
        string passed)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(Asked, terminal));

        Assert.Contains("array.Where(W.P).Select(W.G).Skip(1)." + terminal + " = " + selected + " p1 p2 p3 g3", lines);
        Assert.Contains("list.Where(W.P).Skip(1).Select(W.G)." + terminal + " = " + selected + " p1 p2 p3 g3", lines);
        Assert.Contains("list.Skip(1).Where(W.P).Skip(1)." + terminal + " = " + passed + " p2 p3 p4", lines);
        Assert.All(lines, line => Assert.Contains(" = ", line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Any()", " = False")]
    [InlineData("First()", " ! InvalidOperationException ")]
    [InlineData("FirstOrDefault()", " = 0")]
    public void AChainWithNothingLeftCallsNoLambda(string terminal, string outcome)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(Empty, terminal));

        Assert.All(lines, line => Assert.EndsWith(outcome, line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Any()")]
    [InlineData("First()")]
    [InlineData("FirstOrDefault()")]
    public void ASelectorThatThrowsOnTheElementFoundThrowsFromEveryFrontTerminal(string terminal)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Run(Refused, terminal));

        Assert.All(lines, line => Assert.EndsWith(
            " ! NotSupportedException  p1 p2 p3 g3", line, StringComparison.Ordinal));
    }
}
