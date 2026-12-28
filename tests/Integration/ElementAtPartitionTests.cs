using Xunit;

namespace LinqLite.Integration.Tests;

// ElementAt, ElementAtOrDefault and Contains over one chain per partition state: the guards of the index, the one
// element the selector runs on, and nothing read or called after the hit.
public sealed class ElementAtPartitionTests
{
    // The element at index 1 of each chain; Upto is that element.
    private static readonly ArmedRow[] Found =
    [
        new(".Skip(1).Take(3)"),
        new(".Select(W.G).Skip(1).Take(3)", Only: 3),
        new(".Skip(1).Take(3).Select(W.G)", Only: 3),
        new(".Select(W.G).Skip(0)", Only: 2),
        new(".Skip(1).Where(W.P)", 4, From: 2),
        new(".Skip(1).Where(W.P).Select(W.G)", 4, 4, From: 2),
        new(".Where(W.P).Skip(1)", 4),
        new(".Where(W.P).Skip(1).Take(2)", 4),
        new(".Where(W.P).Take(2)", 3),
        new(".Where(W.P).Select(W.G).Skip(1)", 4, 4),
        new(".Select(W.U).Where(W.P).Skip(1)", 4),
        new(".Select(W.U).Where(W.P).Select(W.G).Skip(1)", 4, 4),
        new(".Where(W.P).Take(3).Where(W.Q).Skip(1)", 4),
        new(".Where(W.P).Skip(1).Where(W.Q).Take(2)", 4),
        new(".Where(W.P).Skip(1).Select(W.G)", 4, 4),
        new(".Where(W.P).Take(4).Select(W.G).Skip(1)", 4, 4),
        new(".Where(W.P).Select(W.G).Skip(0)", 3, 3),
        new(".Where(W.P).Skip(0).Select(W.G).Skip(1)", 4, 4),
    ];

    // At most two elements: an index of 2 is past the limit, and no element is read to know it.
    private static readonly ArmedRow[] Limited =
    [
        new(".Skip(1).Take(2)"),
        new(".Select(W.G).Skip(1).Take(2)"),
        new(".Where(W.P).Take(2)"),
        new(".Where(W.P).Skip(1).Take(2)"),
        new(".Where(W.P).Select(W.G).Skip(1).Take(2)"),
        new(".Where(W.P).Skip(1).Take(2).Select(W.G)"),
        new(".Select(W.U).Where(W.P).Take(2)"),
        new(".Skip(1).Where(W.P).Take(2)"),
        new(".Where(W.P).Skip(1).Where(W.Q).Take(2)"),
        new(".Where(W.P).Take(0)"),
        new(".Where(W.P).Take(2).Skip(2)"),
        new(".Where(W.P).Take(2).Select(W.G).Skip(2)"),
    ];

    // The sum of the skipped count and an index of 1 is above int.MaxValue.
    private static readonly ArmedRow[] Beyond =
    [
        new(".Skip(int.MaxValue)"),
        new(".Select(W.G).Skip(int.MaxValue)"),
        new(".Where(W.P).Skip(int.MaxValue)"),
        new(".Where(W.P).Skip(int.MaxValue).Skip(int.MaxValue)"),
        new(".Where(W.P).Select(W.G).Skip(int.MaxValue)"),
        new(".Where(W.P).Skip(int.MaxValue).Select(W.G)"),
        new(".Select(W.U).Where(W.P).Skip(int.MaxValue)"),
        new(".Skip(1).Where(W.P).Skip(int.MaxValue)"),
        new(".Where(W.P).Skip(1).Where(W.Q).Skip(int.MaxValue)"),
    ];

    private static readonly ArmedRow[] Short =
    [
        new(".Where(W.P).Skip(4)", 5),
        new(".Where(W.P).Skip(3).Select(W.G)", 5),
        new(".Where(W.P).Select(W.G).Skip(3)", 5),
        new(".Where(W.P).Skip(3).Take(9)", 5),
    ];

    // Each chain hands on 3 and then 4.
    private static readonly ArmedRow[] Searched =
    [
        new(".Skip(1).Take(3)"),
        new(".Select(W.U).Skip(1).Take(3)", 3, From: 2),
        new(".Skip(1).Take(3).Select(W.U)", 3, From: 2),
        new(".Skip(1).Where(W.P)", 3, From: 2),
        new(".Where(W.P).Skip(1)", 3),
        new(".Where(W.P).Skip(1).Take(2)", 3),
        new(".Where(W.P).Select(W.U).Skip(1)", 3),
        new(".Select(W.U).Where(W.P).Skip(1)", 3),
        new(".Where(W.P).Skip(1).Where(W.Q).Take(2)", 3),
        new(".Where(W.P).Skip(1).Select(W.U)", 3),
        new(".Where(W.P).Skip(1).Select(W.U).Where(W.Q)", 3),
        new(".Where(W.P).Skip(0)", 3),
        new(".Where(W.P).Select(W.U).Skip(-1)", 3),
    ];

    private static readonly ArmedRow[] Absent =
    [
        new(".Skip(1).Take(2)"),
        new(".Select(W.U).Skip(1).Take(2)", 3, From: 2),
        new(".Where(W.P).Take(2)", 3),
        new(".Where(W.P).Skip(1).Take(2)", 4),
        new(".Where(W.P).Take(3).Select(W.U)", 4),
        new(".Where(W.P).Skip(1).Where(W.Q).Take(2)", 4),
        new(".Where(W.P).Take(0)"),
        new(".Where(W.P).Take(2).Skip(2)"),
    ];

    [Theory]
    [InlineData("ElementAt(1)")]
    [InlineData("ElementAtOrDefault(1)")]
    public void TheElementIsAskedOfTheSourceAndTheSelectorRunsOnItAlone(string terminal)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(Found, terminal));

        Assert.All(lines, line => Assert.Contains(" = ", line, StringComparison.Ordinal));
        Assert.Contains("array.Select(W.G).Skip(1).Take(3)." + terminal + " = 30 g3", lines);
        Assert.Contains("list.Where(W.P).Select(W.G).Skip(1)." + terminal + " = 40 p1 p2 p3 p4 g4", lines);
        Assert.Contains("list.Where(W.P).Skip(1).Select(W.G)." + terminal + " = 40 p1 p2 p3 p4 g4", lines);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("int.MinValue")]
    public void ANegativeIndexIsNotFoundWithNoCallInAnyState(string index) =>
        AssertOutsideWithNoCall([.. Found.Select(row => new ArmedRow(row.Links))], index);

    [Theory]
    [InlineData("2")]
    [InlineData("3")]
    [InlineData("int.MaxValue")]
    public void AnIndexAtOrPastTheLimitIsNotFoundWithNoCall(string index) => AssertOutsideWithNoCall(Limited, index);

    [Fact]
    public void AnIndexSumAboveIntMaxValueIsNotFoundWithNoCall() => AssertOutsideWithNoCall(Beyond, "1");

    [Fact]
    public void ASourceThatIsTooShortIsReadToItsEndAndNoSelectorRuns()
    {
        var raised = ArmedPrograms.Lines(ArmedPrograms.Answered(Short, "ElementAt(1)"));
        var defaulted = ArmedPrograms.Lines(ArmedPrograms.Answered(Short, "ElementAtOrDefault(1)"));

        Assert.All(raised, line => Assert.EndsWith(
            " ! ArgumentOutOfRangeException index p1 p2 p3 p4 p5", line, StringComparison.Ordinal));
        Assert.All(defaulted, line => Assert.EndsWith(" = 0 p1 p2 p3 p4 p5", line, StringComparison.Ordinal));
    }

    [Fact]
    public void ContainsStopsAtTheFirstMatchAndRunsTheSelectorOfTheSourceOnSkippedElements()
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(Searched, "Contains(3)"));

        Assert.All(lines, line => Assert.Contains(" = True", line, StringComparison.Ordinal));
        Assert.Contains("list.Where(W.P).Select(W.U).Skip(1).Contains(3) = True p1 u1 p2 p3 u3", lines);
        Assert.Contains("array.Where(W.P).Skip(1).Select(W.U).Contains(3) = True p1 p2 p3 u3", lines);
    }

    [Fact]
    public void AnAbsentValueIsSearchedUpToTheLimitAndNoFurther()
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(Absent, "Contains(9)"));

        Assert.All(lines, line => Assert.Contains(" = False", line, StringComparison.Ordinal));
    }

    private static void AssertOutsideWithNoCall(ArmedRow[] rows, string index)
    {
        var raised = ArmedPrograms.Lines(ArmedPrograms.Answered(rows, "ElementAt(" + index + ")"));
        var defaulted = ArmedPrograms.Lines(ArmedPrograms.Answered(rows, "ElementAtOrDefault(" + index + ")"));

        Assert.All(raised, line => Assert.EndsWith(
            " ! ArgumentOutOfRangeException index", line, StringComparison.Ordinal));
        Assert.All(defaulted, line => Assert.EndsWith(" = 0", line, StringComparison.Ordinal));
    }
}
