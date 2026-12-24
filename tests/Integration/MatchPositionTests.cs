using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
public sealed class MatchPositionTests
{
    private const string Invalid = "!System.InvalidOperationException";

    private static readonly string[] Missing = ["FirstPredicate", "LastPredicate", "SinglePredicate"];

    private static readonly string[] Defaulted =
        ["FirstOrDefaultPredicate", "LastOrDefaultPredicate", "SingleOrDefaultPredicate"];

    // One run of a record: a window state runs once per count of its Skip, over what that count leaves.
    private sealed record Row(
        string State,
        string Terminal,
        string Entry,
        string Outcome,
        int Tested,
        int Elements,
        bool Whole);

    private static IEnumerable<Row> Rows(string entry) => OracleRecords.Off
        .Select(pair => (Parts: pair.Key.Split('.'), pair.Value))
        .Where(pair => pair.Parts.Length == 3 && pair.Parts[2] == entry && Matching(pair.Parts[1]))
        .SelectMany(pair => Parse(pair.Parts, pair.Value));

    private static bool Matching(string terminal) => Missing.Contains(terminal) || Defaulted.Contains(terminal);

    private static IEnumerable<Row> Parse(string[] parts, string record)
    {
        var tag = TerminalForms.Method(Enum.Parse<TerminalKind>(parts[1]));
        var length = OracleSweeps.Entry(parts[2]).Values?.Count ?? 0;
        var elements = Elements(parts[0], parts[2]);
        var runs = OracleSweeps.Of(record);

        Assert.Equal(elements.Count, runs.Count);
        return runs.Zip(elements, (run, left) => new Row(
            parts[0],
            parts[1],
            parts[2],
            run.Outcome,
            run.Calls.Split(' ').Count(call => call.StartsWith(tag, StringComparison.Ordinal)),
            left,
            left == length));
    }

    private static IReadOnlyList<int> Elements(string state, string name)
    {
        var entry = OracleSweeps.Entry(name);
        var values = entry.Values ?? [];
        var shape = Reached(state);
        var counted = shape.Operators.Where(ArgumentSlots.Counts).ToList();
        return counted.Count == 0
            ? [values.Count]
            : [.. ArgumentSlots.Tuples(shape, entry).Select(counts => Left(counted, values, counts))];
    }

    private static Shape Reached(string state)
    {
        var root = state.Contains("Array", StringComparison.Ordinal) ? RootKind.Array : RootKind.List;
        var path = StatePaths.From(UnitTable.Start(root)).Single(reached => reached.Key.Name == state).Value;
        return new Shape(root, path, TerminalKind.Count);
    }

    private static bool Window(string state) =>
        state.Contains("IListSkipTake[", StringComparison.Ordinal)
        || state.Contains("IListSkipTakeSelect[", StringComparison.Ordinal)
        || state.Contains("IEnumerableSkipTake", StringComparison.Ordinal);

    private static int Left(
        IReadOnlyList<OperatorKind> counted,
        IReadOnlyList<int> values,
        IReadOnlyList<int> counts) =>
        counted.Select((op, slot) => (op, slot)).Aggregate(
            (IEnumerable<int>)values,
            (left, link) => link.op == OperatorKind.Skip ? left.Skip(counts[link.slot]) : left.Take(counts[link.slot]))
            .Count();

    // Only the window without a selector is an IList<T> in System.Linq.
    private static bool ListWindow(string state) => state.StartsWith("IListSkipTake[", StringComparison.Ordinal);

    private static bool Reaching(Row row) => !row.State.Contains("IEnumerable", StringComparison.Ordinal);

    private static List<Row> Over(string entry, string method = "") => Rows(entry)
        .Where(row => Reaching(row) && row.Terminal.StartsWith(method, StringComparison.Ordinal))
        .ToList();

    private static bool Failed(Row row) => row.Outcome.StartsWith('!');

    // What a run that accepts no element gives: the throwing forms fail, the others give the default.
    private static bool NoneAccepted(Row row) =>
        Missing.Contains(row.Terminal) ? row.Outcome == Invalid : !Failed(row);

    private static string Name(Row row) => row.State + "." + row.Terminal + " over " + row.Elements;

    [Theory]
    [InlineData("decideFirst", 1)]
    [InlineData("decideThird", 3)]
    public void ASingleAcceptedElementIsTheAnswerWhereverTheScanFindsIt(string entry, int position)
    {
        var rows = Rows(entry).ToList();

        Assert.Contains(rows, row => row.Elements >= position);
        Assert.All(rows, row => Assert.True(
            row.Elements >= position ? !Failed(row) : NoneAccepted(row), Name(row)));
    }

    [Fact]
    public void NoAcceptedElementFailsTheThrowingFormsAndGivesTheOtherFormsTheDefault()
    {
        var rows = Rows("decideNever").ToList();

        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.True(NoneAccepted(row), Name(row)));
    }

    [Fact]
    public void ASecondAcceptedElementFailsBothSingleForms()
    {
        var rows = Over("n5", "Single").Where(row => row.Whole).ToList();

        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.Equal(Invalid, row.Outcome));
        Assert.All(rows, row => Assert.True(row.Tested >= 2, Name(row)));
    }

    // A window is a list in System.Linq, so its Last scans from the end and stops at its match there, as First does.
    // A window under a selector is no list: its Last scans forwards, and meets the throw only with a second element.
    [Fact]
    public void AScanThatStopsAtItsMatchNeverReachesTheThrowAfterItWhileSingleAndAForwardLastDo()
    {
        var first = Over("throwTerminalLater", "First").Where(row => row.Elements > 0).ToList();
        var last = Over("throwTerminalLater", "Last");
        var backward = last.Where(row => ListWindow(row.State) && row.Elements > 0).ToList();
        var forward = last.Where(row => !ListWindow(row.State)).ToList();
        var single = Over("throwTerminalLater", "Single").Where(row => row.Whole).ToList();

        Assert.NotEmpty(first);
        Assert.NotEmpty(backward);
        Assert.All(first.Concat(backward), row => Assert.True(!Failed(row) && row.Tested == 1, Name(row)));
        Assert.Contains(forward, row => Window(row.State) && row.Elements > 1);
        Assert.Contains(forward, row => Window(row.State) && row.Elements == 1);
        Assert.NotEmpty(single);
        Assert.All(forward.Where(row => row.Elements > 1).Concat(single), row =>
            Assert.True(row.Outcome == Invalid && row.Tested == 2, Name(row)));
        Assert.All(forward.Where(row => row.Elements == 1), row =>
            Assert.True(!Failed(row) && row.Tested == 1, Name(row)));
        Assert.All(forward.Where(row => row.Elements == 0), row =>
            Assert.True(NoneAccepted(row) && row.Tested == 0, Name(row)));
    }

    [Fact]
    public void AThrowBeforeAnyMatchLeavesEveryFormAtTheFirstCall()
    {
        var rows = Over("throwTerminal");

        Assert.Contains(rows, row => row.Elements > 0);
        Assert.All(rows, row => Assert.True(
            row.Elements > 0 ? row.Outcome == Invalid && row.Tested == 1 : row.Tested == 0 && NoneAccepted(row),
            Name(row)));
    }

    [Fact]
    public void ASourceOfOneElementIsTheAnswerOfEveryFormThatAcceptsIt()
    {
        var rows = Over("n1");

        Assert.Contains(rows, row => row.Elements > 0);
        Assert.All(rows, row => Assert.True(
            row.Elements > 0 ? !Failed(row) && row.Tested == 1 : row.Tested == 0 && NoneAccepted(row),
            Name(row)));
    }
}
