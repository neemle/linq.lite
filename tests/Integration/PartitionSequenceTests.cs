using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// Skip and Take behind an index overload of Where or Select, and behind a Select of one: the counts that are dead over
// the one and live over the other, what each answer reads, and the index sums above int.MaxValue.
public sealed class PartitionSequenceTests
{
    // Each chain hands on 3 and then 4, and Upto is the element that fills its limit.
    private static readonly ArmedRow[] Limited =
    [
        new(".Where(W.X).Skip(1).Take(2)", 4),
        new(".Select(W.Y).Skip(2).Take(2)", 4),
        new(".Select(W.Y).Select(W.U).Skip(2).Take(2)", 4),
        new(".Where(W.X).Select(W.U).Take(3).Skip(1)", 4),
        new(".Where(W.X).Skip(1).Take(2).Select(W.U)", 4),
        new(".Where(W.X).Skip(1).Take(2).Where(W.Q)", 4),
        new(".Where(W.X).Where(W.Q).Skip(1).Take(2)", 4),
        new(".Where(W.X).Skip(1).Where(W.Q).Take(2)", 4),
        new(".Select(W.Y).Where(W.P).Select(W.U).Skip(1).Take(2)", 4),
    ];

    private static readonly ArmedRow[] Collapsed =
    [
        new(".Where(W.X).Take(0)"),
        new(".Select(W.Y).Select(W.U).Take(-1)"),
        new(".Where(W.X).Take(2).Skip(2)"),
        new(".Select(W.Y).Skip(1).Take(0).Select(W.U)"),
    ];

    // The index overflows in the skip-take that stands on the sequence itself, which is then read to its end.
    private static readonly ArmedRow[] ReadWhole =
    [
        new(".Where(W.X).Skip(int.MaxValue)", 5),
        new(".Select(W.Y).Skip(int.MaxValue)", 5),
        new(".Select(W.Y).Skip(0).Skip(int.MaxValue).Skip(-1)", 5),
        new(".Where(W.X).Skip(int.MaxValue).Take(5)", 5),
        new(".Select(W.Y).Skip(int.MaxValue).Select(W.U)", 5),
        new(".Select(W.Y).Skip(int.MaxValue).Skip(int.MaxValue - 2)", 5),
        new(".Where(W.X).Skip(7).Take(int.MaxValue).Skip(int.MaxValue - 3)", 5),
    ];

    private static readonly ArmedRow[] FirstReadsWhole =
    [
        new(".Where(W.X).Skip(int.MaxValue).Skip(1)", 5),
        new(".Select(W.Y).Skip(int.MaxValue).Skip(int.MaxValue)", 5),
        new(".Where(W.X).Skip(int.MaxValue).Skip(int.MaxValue).Take(int.MaxValue)", 5),
        new(".Select(W.Y).Skip(1).Skip(int.MaxValue).Skip(0)", 5),
        new(".Where(W.X).Skip(int.MaxValue - 1).Skip(1).Skip(1)", 5),
        new(".Where(W.X).Skip(int.MaxValue).Skip(1).Select(W.U)", 5),
    ];

    // It overflows in a skip-take over another one, or over a Select of the sequence: neither is asked any further.
    private static readonly ArmedRow[] ReadsNothing =
    [
        new(".Where(W.X).Skip(int.MaxValue).Skip(1)"),
        new(".Select(W.Y).Skip(1).Skip(int.MaxValue)"),
        new(".Where(W.X).Skip(int.MaxValue).Skip(1).Select(W.U)"),
        new(".Select(W.Y).Select(W.U).Skip(1)"),
        new(".Where(W.X).Select(W.U).Skip(int.MaxValue).Take(int.MaxValue)"),
        new(".Where(W.X).Take(3)"),
    ];

    private static readonly ArmedRow[] FirstReadsNothing =
    [
        new(".Where(W.X).Skip(int.MaxValue).Skip(int.MaxValue).Skip(1)"),
        new(".Select(W.Y).Skip(int.MaxValue).Skip(1).Skip(int.MaxValue)"),
        new(".Select(W.Y).Skip(int.MaxValue).Skip(int.MaxValue).Skip(1).Select(W.U)"),
        new(".Select(W.Y).Select(W.U).Skip(int.MaxValue).Skip(1)"),
    ];

    private static readonly string[] Swept =
    [
        ".Where(W.X).Skip(a).Select(W.U).Skip(b)",
        ".Select(W.Y).Skip(a).Select(W.U).Skip(b)",
        ".Select(W.Y).Select(W.U).Skip(a).Select(W.U).Skip(b)",
        ".Where(W.X).Skip(a).Skip(b).Select(W.U)",
        ".Where(W.X).Skip(a).Take(b)",
        ".Select(W.Y).Take(a).Skip(b)",
        ".Where(W.X).Select(W.U).Take(a).Skip(b)",
        ".Where(W.X).Skip(a).Where(W.Q).Skip(b)",
        ".Select(W.Y).Select(W.U).Skip(a).Where(W.Q).Take(b)",
        ".Where(W.X).Where(W.Q).Skip(a).Skip(b)",
        ".Select(W.Y).Where(W.P).Select(W.U).Skip(a).Select(W.U).Take(b)",
    ];

    private static readonly string[] Terminals =
    [
        "Count()", "Any()", "First()", "FirstOrDefault()", "Last()", "LastOrDefault()", "ElementAt(1)",
        "ElementAtOrDefault(2)", "ElementAtOrDefault(-1)", "ElementAtOrDefault(int.MaxValue)", "Single()",
        "Contains(4)", "ToArray()", "ToList()", "Sum()", "Max()", "Count(W.Q)", "First(W.Q)", "Last(W.Q)",
        "Aggregate(W.F)", "Aggregate(1, W.F, W.R)",
    ];

    [Theory]
    [InlineData("Count()", " = 2 ")]
    [InlineData("Sum()", " = 7 ")]
    [InlineData("First()", " = 3 ")]
    [InlineData("Last()", " = 4 ")]
    [InlineData("ElementAt(1)", " = 4 ")]
    [InlineData("ToArray()", " = 3,4 ")]
    [InlineData("ToList()", " = 3,4 ")]
    [InlineData("Single(W.D)", " ! InvalidOperationException ")]
    [InlineData("Contains(9)", " = False ")]
    public void NothingIsReadAfterTheElementThatFillsTheLimit(string terminal, string answer)
    {
        var rows = terminal == "Single(W.D)" ? [.. Limited.Select(row => row with { Only = 3 })] : Limited;

        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(rows, terminal));

        Assert.All(lines, line => Assert.Contains(answer, line, StringComparison.Ordinal));
        Assert.All(lines, line => Assert.DoesNotContain("@5", line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Count()", " = 0")]
    [InlineData("Any()", " = False")]
    [InlineData("ElementAtOrDefault(0)", " = 0")]
    [InlineData("ToArray()", " = ")]
    public void ACollapsedChainCallsNothing(string terminal, string answer)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered(Collapsed, terminal));

        Assert.All(lines, line => Assert.EndsWith(answer, line, StringComparison.Ordinal));
    }

    [Fact]
    public void AnIndexSumThatOverflowsOverTheSequenceItselfReadsAllOfItAndFindsNothing()
    {
        var at = ArmedPrograms.Lines(ArmedPrograms.Answered(ReadWhole, "ElementAtOrDefault(2)"));
        var first = ArmedPrograms.Lines(ArmedPrograms.Answered(FirstReadsWhole, "FirstOrDefault()"));
        var any = ArmedPrograms.Lines(ArmedPrograms.Answered(FirstReadsWhole, "Any()"));

        Assert.All([.. at, .. first], line => Assert.Contains(" = 0 ", line, StringComparison.Ordinal));
        Assert.All(any, line => Assert.Contains(" = False ", line, StringComparison.Ordinal));
        Assert.All([.. at, .. first, .. any], line => Assert.Equal(5, line.Split('@').Length - 1));
    }

    [Fact]
    public void AnIndexSumThatOverflowsFurtherOutReadsNothing()
    {
        var at = ArmedPrograms.Lines(ArmedPrograms.Answered(ReadsNothing, "ElementAt(int.MaxValue)"));
        var first = ArmedPrograms.Lines(ArmedPrograms.Answered(FirstReadsNothing, "First()"));

        Assert.All(at, line => Assert.EndsWith(
            " ! ArgumentOutOfRangeException index", line, StringComparison.Ordinal));
        Assert.All(first, line => Assert.EndsWith(" ! InvalidOperationException ", line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(".Where(W.X).Skip(0).Select(W.U).Skip(2)", " = 4 x0@1 x1@2 x2@3 x3@4 u4")]
    [InlineData(".Select(W.Y).Skip(-1).Select(W.U).Skip(3)", " = 4 y0@1 y1@2 y2@3 y3@4 u4")]
    [InlineData(".Select(W.Y).Select(W.U).Skip(0).Select(W.U).Skip(3)", " = 4 y0@1 y1@2 y2@3 y3@4 u4 u4")]
    [InlineData(".Select(W.Y).Select(W.U).Skip(1).Select(W.U).Skip(2)", " = 4 y0@1 y1@2 y2@3 y3@4 u4 u4")]
    public void FirstRunsTheSelectorsOnTheElementItFindsAlone(string links, string expected)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered([new ArmedRow(links, 4)], "First()"));

        Assert.All(lines, line => Assert.EndsWith(expected, line, StringComparison.Ordinal));
    }

    // A Skip of zero hands a Select of the sequence back, so the later Select joins it below the second Skip.
    [Theory]
    [InlineData(".Where(W.X).Skip(0).Select(W.U).Skip(3)", " = 1 x0@1 x1@2 x2@3 x3@4 x4@5 u5")]
    [InlineData(".Select(W.Y).Select(W.U).Skip(1).Select(W.M).Skip(3)",
        " = 1 y0@1 u1 y1@2 u2 y2@3 u3 y3@4 u4 y4@5 u5 m5")]
    [InlineData(".Select(W.Y).Select(W.U).Skip(0).Select(W.M).Skip(4)",
        " = 1 y0@1 u1 m1 y1@2 u2 m2 y2@3 u3 m3 y3@4 u4 m4 y4@5 u5 m5")]
    public void ADeadSkipIsNoLinkOverASelectOfTheSequenceAndALinkOverTheSequence(string links, string expected)
    {
        var lines = ArmedPrograms.Lines(ArmedPrograms.Answered([new ArmedRow(links, 5)], "Count()"));

        Assert.All(lines, line => Assert.EndsWith(expected, line, StringComparison.Ordinal));
    }

    [Fact]
    public void EveryPairOfCountsAnswersAsSystemLinqWithTheSameCalls()
    {
        var text = new StringBuilder("var counts = new[] { int.MinValue, -1, 0, 1, 3, 9, int.MaxValue };\n");
        var links = 0;
        foreach (var root in new[] { "array", "list" })
        {
            foreach (var chain in Swept)
            {
                foreach (var terminal in Terminals)
                {
                    var call = root + chain + "." + terminal;
                    links += Parity.Links(call);
                    text.Append("foreach (var a in counts) foreach (var b in counts)\n    T.Write(\"" + call
                        + " \" + a + \" \" + b, 1, 9, 0, () => " + call + ");\n");
                }
            }
        }

        var result = Parity.Intercepted(ArmedPrograms.Program(text.ToString()));

        Assert.Equal(links, Parity.InterceptorCount(result));
        Assert.DoesNotContain("NotSupportedException", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEmptyOrAbsentSourceAndANullLambdaRaiseWhatSystemLinqRaises()
    {
        const string Statements = """
            var none = new int[0];
            foreach (var count in new[] { -1, 0, 2 })
            {
                T.Write("skip", 1, 0, 0, () => none.Where(W.X).Skip(count).Count());
                T.Write("take", 1, 0, 0, () => none.Select(W.Y).Take(count).First());
                T.Write("select", 1, 0, 0, () => none.Select(W.Y).Select(W.U).Skip(count).Last());
                T.Write("list", 1, 0, 0, () => new List<int>().Select(W.Y).Skip(count).ElementAt(0));
                T.Write("null where", 1, 5, 0, () => array.Where((Func<int, int, bool>)null!).Skip(count).Count());
                T.Write("null select", 1, 5, 0, () => list.Where(W.X).Skip(count).Select((Func<int, int>)null!).Sum());
                T.Write("null later", 1, 5, 0, () => list.Select(W.Y).Take(count).Where((Func<int, bool>)null!).Any());
                T.Write("null last", 1, 5, 0, () => array.Select(W.Y).Skip(count).Count((Func<int, bool>)null!));
                T.Write("no array", 1, 5, 0, () => ((int[])null!).Where(W.X).Skip(count).Count());
                T.Write("no list", 1, 5, 0, () => ((List<int>)null!).Select(W.Y).Select(W.U).Take(count).Count());
            }

            """;

        var result = Parity.Intercepted(ArmedPrograms.Program(Statements));

        Assert.DoesNotContain("NotSupportedException", result.Output, StringComparison.Ordinal);
        Assert.Contains("! ArgumentNullException selector", result.Output, StringComparison.Ordinal);
        Assert.Contains("! ArgumentNullException source", result.Output, StringComparison.Ordinal);
    }
}
