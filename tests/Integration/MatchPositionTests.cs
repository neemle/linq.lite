using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
[Collection(nameof(WholeCorpusCollection))]
public sealed class MatchPositionTests
{
    private const string Invalid = "!System.InvalidOperationException";

    private static readonly string[] Missing = ["FirstPredicate", "LastPredicate", "SinglePredicate"];

    private static readonly string[] Defaulted =
        ["FirstOrDefaultPredicate", "LastOrDefaultPredicate", "SingleOrDefaultPredicate"];

    private static readonly Func<int, bool>[] Accepted = [x => x % 2 != 0, x => x > 0, x => x != 7];

    private static readonly Func<int, int>[] Mapped = [x => x * 2, x => x - 1, x => x + 10];

    // One run of a record: a counted state runs once per tuple of its counts, over the elements they and its Wheres
    // leave. Whole says that the counts leave every element.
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
            left.Handed,
            left.Counted == length));
    }

    private static List<(int Handed, int Counted)> Elements(string state, string name)
    {
        var entry = OracleSweeps.Entry(name);
        var shape = Reached(state);
        var slotted = shape.Operators.Where(ArgumentSlots.Holds).ToList();
        var counting = Enumerable.Range(0, slotted.Count).Where(at => ArgumentSlots.Counts(slotted[at])).ToList();
        var counted = counting.Select(at => slotted[at]).ToList();
        IReadOnlyList<IReadOnlyList<int>> tuples = slotted.Count == 0 ? [[]] : ArgumentSlots.Tuples(shape, entry);
        return
        [
            .. tuples.Select(arguments => (
                Left(shape.Operators, entry, arguments),
                Left(counted, entry, [.. counting.Select(at => arguments[at])]))),
        ];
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

    private static int Left(IReadOnlyList<OperatorKind> operators, CorpusEntry entry, IReadOnlyList<int> counts)
    {
        IEnumerable<int> left = entry.Values ?? [];

        // The items a row appends and prepends: the source's first element or the default, then 11 and 0.
        int[] items = [left.FirstOrDefault(), 11, 0];
        for (var link = 0; link < operators.Count; link++)
        {
            left = After(left, operators, link, counts, items, entry.Arming);
        }

        return left.Count();
    }

    // The predicate and selector of a link go by how many links of its kind stand before it.
    private static IEnumerable<int> After(
        IEnumerable<int> left,
        IReadOnlyList<OperatorKind> operators,
        int link,
        IReadOnlyList<int> counts,
        int[] items,
        string arming)
    {
        var slot = operators.Take(link).Count(ArgumentSlots.Holds);
        var seen = operators.Take(link).Count(earlier => earlier == operators[link]) % Accepted.Length;
        var every = arming.Contains("whereAccepts: true", StringComparison.Ordinal);
        bool Accepts(int value) => every || Accepted[seen](value);
        return operators[link] switch
        {
            OperatorKind.Skip => left.Skip(counts[slot]),
            OperatorKind.Take => left.Take(counts[slot]),
            OperatorKind.Append => left.Append(items[counts[slot]]),
            OperatorKind.Prepend => left.Prepend(items[counts[slot]]),
            OperatorKind.Where => left.Where(Accepts),
            OperatorKind.WhereIndexed => left.Where((x, i) => Accepts(x + i)),
            OperatorKind.Select => left.Select(Mapped[seen]),
            OperatorKind.SelectIndexed => left.Select((x, i) => Mapped[seen](x + i)),
            _ => left,
        };
    }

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

    // The Last and Single of a state that enumerates test forwards: the second element is tested, and it throws.
    [Fact]
    public void AnEnumeratingStateTestsItsElementsForwardsUntilTheThrow()
    {
        var rows = Rows("throwTerminalLater")
            .Where(row => !Reaching(row) && !row.Terminal.StartsWith("First", StringComparison.Ordinal))
            .ToList();

        Assert.Contains(rows, row => row.State.StartsWith("IEnumerableSkipTake", StringComparison.Ordinal)
            && row.Elements > 1);
        Assert.Contains(rows, row => row.State.StartsWith("IteratorSelect", StringComparison.Ordinal)
            && row.Elements > 1);
        Assert.All(rows, row => Assert.True(row.Tested == Math.Min(2, row.Elements), Name(row)));
        Assert.All(rows.Where(row => row.Tested == 2), row => Assert.True(row.Outcome == Invalid, Name(row)));
        Assert.All(rows.Where(row => row.Tested == 0), row => Assert.True(NoneAccepted(row), Name(row)));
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
        // An appended or prepended item makes two of the source's one element, and such a row is no source of one.
        var rows = Over("n1").Where(row => row.Elements <= 1).ToList();

        Assert.Contains(rows, row => row.Elements > 0);
        Assert.All(rows, row => Assert.True(
            row.Elements > 0 ? !Failed(row) && row.Tested == 1 : row.Tested == 0 && NoneAccepted(row),
            Name(row)));
    }
}
