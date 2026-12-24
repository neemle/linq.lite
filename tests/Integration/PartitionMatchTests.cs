using Xunit;

namespace LinqLite.Integration.Tests;

// First and Last with a predicate and the Single forms over one chain per partition state: which elements the
// predicate sees, in which order, and that nothing runs after the answer is known.
public sealed class PartitionMatchTests
{
    // Each chain hands on 3 and then 4: Upto is the last element it reads when nothing stops it, and Second the
    // element that makes a second one.
    private static readonly (ArmedRow Row, int Second)[] Enumerated =
    [
        (new(".Select(W.U).Skip(1).Take(3)", 4, 3, From: 2), 3),
        (new(".Skip(1).Take(3).Select(W.U)", 4, 3, From: 2), 3),
        (new(".Skip(1).Where(W.P)", 5, 3, From: 2), 4),
        (new(".Where(W.P).Skip(1)", 5, 3), 4),
        (new(".Where(W.P).Take(3)", 4, 3), 3),
        (new(".Where(W.P).Skip(1).Take(2)", 4, 3), 4),
        (new(".Where(W.P).Select(W.U).Skip(1).Take(2)", 4, 3), 4),
        (new(".Select(W.U).Where(W.P).Skip(1)", 5, 3), 4),
        (new(".Where(W.P).Skip(1).Where(W.Q).Take(2)", 4, 3), 4),
        (new(".Where(W.P).Take(3).Where(W.Q).Skip(1)", 4, 3), 4),
        (new(".Where(W.P).Skip(1).Where(W.Q).Select(W.U)", 5, 3), 4),
        (new(".Where(W.P).Skip(1).Select(W.U)", 5, 3), 4),
        (new(".Where(W.P).Take(4).Select(W.U).Skip(1)", 5, 3), 4),
        (new(".Where(W.P).Skip(1).Select(W.U).Where(W.Q)", 5, 3), 4),
        (new(".Where(W.P).Skip(0)", 5, 3), 3),
        (new(".Where(W.P).Select(W.U).Skip(-1)", 5, 3), 3),
    ];

    private static readonly ArmedRow[] Bare = [new(".Skip(1).Take(3)", Only: 3), new(".Take(4).Skip(1)", Only: 3)];

    private static readonly ArmedRow[] One =
    [
        new(".Skip(4)"),
        new(".Skip(1).Take(1)"),
        new(".Select(W.U).Skip(1).Take(1)", 2, From: 2),
        new(".Where(W.P).Take(1)", 1),
        new(".Where(W.P).Skip(1).Take(1)", 3),
        new(".Where(W.P).Take(1).Select(W.U)", 1),
        new(".Where(W.P).Take(1).Where(W.Q)", 1),
    ];

    private static readonly ArmedRow[] Collapsed =
    [
        new(".Take(0)"),
        new(".Take(2).Skip(2)"),
        new(".Where(W.P).Take(0)"),
        new(".Where(W.P).Take(2).Skip(2)"),
        new(".Where(W.P).Take(2).Select(W.U).Skip(2)"),
    ];

    private static ArmedRow[] Read(Func<(ArmedRow Row, int Second), int> upto) =>
        [.. Enumerated.Select(chain => chain.Row with { Upto = upto(chain) })];

    [Theory]
    [InlineData("First(W.M)")]
    [InlineData("FirstOrDefault(W.M)")]
    public void FirstStopsAtTheFirstPassInEveryState(string terminal)
    {
        ArmedRow[] rows = [.. Read(chain => 3), .. Bare.Select(row => row with { From = 2, Upto = 3 })];

        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(rows, terminal));

        Assert.All(lines, line => Assert.Contains(" = 3 ", line, StringComparison.Ordinal));
        Assert.Contains("list.Where(W.P).Skip(1).Select(W.U)." + terminal + " = 3 p1 p2 p3 u3 m3", lines);
        Assert.Contains("array.Skip(1).Take(3)." + terminal + " = 3 m2 m3", lines);
    }

    [Theory]
    [InlineData("Last(W.M)")]
    [InlineData("LastOrDefault(W.M)")]
    [InlineData("Single(W.M)")]
    [InlineData("SingleOrDefault(W.M)")]
    public void AnEnumeratedStateIsTestedToTheEndOfTheWindowOrTheLimit(string terminal)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(Read(chain => chain.Row.Upto), terminal));

        Assert.All(lines, line => Assert.Contains(" = 3 ", line, StringComparison.Ordinal));
        Assert.Contains("list.Select(W.U).Skip(1).Take(3)." + terminal + " = 3 u2 m2 u3 m3 u4 m4", lines);
        Assert.Contains("array.Where(W.P).Skip(1).Take(2)." + terminal + " = 3 p1 p2 p3 m3 p4 m4", lines);
    }

    [Theory]
    [InlineData("Last(W.M)")]
    [InlineData("LastOrDefault(W.M)")]
    public void ABareWindowIsTestedFromTheEndAndNothingBeforeTheMatchIsSeen(string terminal)
    {
        var rows = Bare.Select(row => row with { From = 3, Upto = 4 }).ToList();

        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(rows, terminal));

        Assert.All(lines, line => Assert.EndsWith(" = 3 m4 m3", line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Single(W.D)")]
    [InlineData("SingleOrDefault(W.D)")]
    public void ASecondMatchRaisesAndNoLaterElementIsRead(string terminal)
    {
        ArmedRow[] rows = [.. Read(chain => 4), .. Bare.Select(row => row with { From = 2, Upto = 4 })];

        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(rows, terminal));

        Assert.All(lines, line => Assert.Contains(" ! InvalidOperationException ", line, StringComparison.Ordinal));
        Assert.All(lines, line => Assert.EndsWith(" m4", line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Single()")]
    [InlineData("SingleOrDefault()")]
    public void ASecondElementRaisesAndABareWindowRaisesFromItsCountAlone(string terminal)
    {
        ArmedRow[] rows = [.. Read(chain => chain.Second), .. Bare];

        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(rows, terminal));

        Assert.All(lines, line => Assert.Contains(" ! InvalidOperationException ", line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Single()")]
    [InlineData("SingleOrDefault()")]
    public void OneElementIsTheAnswerAndNothingIsReadAfterTheLimit(string terminal)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(One, terminal));

        Assert.All(lines, line => Assert.Contains(" = ", line, StringComparison.Ordinal));
        Assert.Contains("array.Where(W.P).Take(1)." + terminal + " = 1 p1", lines);
    }

    [Theory]
    [InlineData("First(W.M)", true)]
    [InlineData("Last(W.M)", true)]
    [InlineData("Single(W.M)", true)]
    [InlineData("Single()", true)]
    [InlineData("FirstOrDefault(W.M)", false)]
    [InlineData("LastOrDefault(W.M)", false)]
    [InlineData("SingleOrDefault(W.M)", false)]
    [InlineData("SingleOrDefault()", false)]
    public void ACollapsedChainRaisesOrGivesTheDefaultWithNoCall(string terminal, bool raises)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(Collapsed, terminal));

        Assert.All(lines, line => Assert.EndsWith(
            raises ? " ! InvalidOperationException " : " = 0", line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("First")]
    [InlineData("FirstOrDefault")]
    [InlineData("Last")]
    [InlineData("LastOrDefault")]
    [InlineData("Single")]
    [InlineData("SingleOrDefault")]
    public void ANullPredicateRaisesAtTheTerminalOverACollapsedChainToo(string method)
    {
        var lines = ArmedPrograms.Lines(
            ArmedPrograms.Answered([.. Collapsed, .. Bare], method + "((Func<int, bool>)null!)"));

        Assert.All(lines, line => Assert.EndsWith(
            " ! ArgumentNullException predicate", line, StringComparison.Ordinal));
    }
}
