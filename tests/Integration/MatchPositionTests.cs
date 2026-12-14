using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MatchPositionTests
{
    private const string Invalid = "!System.InvalidOperationException";

    private static readonly string[] Missing = ["FirstPredicate", "LastPredicate", "SinglePredicate"];

    private static readonly string[] Defaulted =
        ["FirstOrDefaultPredicate", "LastOrDefaultPredicate", "SingleOrDefaultPredicate"];

    private sealed record Row(string State, string Terminal, string Entry, string Outcome, int Tested);

    private static IEnumerable<Row> Rows() => OracleRecords.Off
        .Select(pair => (Parts: pair.Key.Split('.'), pair.Value))
        .Where(pair => pair.Parts.Length == 3 && Matching(pair.Parts[1]))
        .Select(pair => Parse(pair.Parts, pair.Value));

    private static bool Matching(string terminal) => Missing.Contains(terminal) || Defaulted.Contains(terminal);

    private static Row Parse(string[] parts, string record)
    {
        var fields = record.Split('\t');
        var kind = Enum.Parse<TerminalKind>(parts[1]);
        var tag = TerminalForms.Method(kind);
        var tested = fields[2].Split(' ').Count(call => call.StartsWith(tag, StringComparison.Ordinal));
        return new Row(parts[0], parts[1], parts[2], fields[1].Split('|')[0], tested);
    }

    private static bool Reaching(Row row) => !row.State.Contains("IEnumerable", StringComparison.Ordinal);

    private static List<Row> Over(string entry, string method = "") => Rows()
        .Where(row => row.Entry == entry && Reaching(row)
            && row.Terminal.StartsWith(method, StringComparison.Ordinal))
        .ToList();

    private static bool Failed(Row row) => row.Outcome.StartsWith('!');

    [Theory]
    [InlineData("decideFirst")]
    [InlineData("decideThird")]
    public void ASingleAcceptedElementIsTheAnswerWhereverTheScanFindsIt(string entry)
    {
        var rows = Rows().Where(row => row.Entry == entry).ToList();

        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.False(Failed(row), row.State + "." + row.Terminal));
    }

    [Fact]
    public void NoAcceptedElementFailsTheThrowingFormsAndGivesTheOtherFormsTheDefault()
    {
        var rows = Rows().Where(row => row.Entry == "decideNever").ToList();

        Assert.NotEmpty(rows);
        Assert.All(rows.Where(row => Missing.Contains(row.Terminal)), row => Assert.Equal(Invalid, row.Outcome));
        Assert.All(rows.Where(row => Defaulted.Contains(row.Terminal)), row => Assert.False(Failed(row)));
    }

    [Fact]
    public void ASecondAcceptedElementFailsBothSingleForms()
    {
        var rows = Over("n5", "Single");

        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.Equal(Invalid, row.Outcome));
        Assert.All(rows, row => Assert.True(row.Tested >= 2, row.State + "." + row.Terminal));
    }

    [Fact]
    public void FirstNeverReachesTheThrowAfterItsMatchWhileSingleAndLastDo()
    {
        var first = Over("throwTerminalLater", "First");
        var single = Over("throwTerminalLater", "Single");
        var last = Over("throwTerminalLater", "Last");

        Assert.NotEmpty(first);
        Assert.All(first, row => Assert.True(!Failed(row) && row.Tested == 1, row.State));
        Assert.NotEmpty(single);
        Assert.All(single, row => Assert.True(row.Outcome == Invalid && row.Tested == 2, row.State));
        Assert.NotEmpty(last);
        Assert.All(last, row => Assert.True(row.Outcome == Invalid && row.Tested == 2, row.State));
    }

    [Fact]
    public void AThrowBeforeAnyMatchLeavesEveryFormAtTheFirstCall()
    {
        var rows = Over("throwTerminal");

        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.True(row.Outcome == Invalid && row.Tested == 1, row.State));
    }

    [Fact]
    public void ASourceOfOneElementIsTheAnswerOfEveryFormThatAcceptsIt()
    {
        var rows = Over("n1");

        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.True(!Failed(row) && row.Tested == 1, row.State));
    }
}
