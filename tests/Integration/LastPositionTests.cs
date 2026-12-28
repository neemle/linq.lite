using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
[Collection(nameof(WholeCorpusCollection))]
public sealed class LastPositionTests
{
    private const string Invalid = "!System.InvalidOperationException";

    private static readonly string[] Terminals = ["Last", "LastOrDefault"];

    private static readonly string[] Roots = ["Array", "List"];

    private static readonly string[] FromEnd = ["ArrayWhere", "ListWhere", "ArrayWhereSelect", "ListWhereSelect"];

    // The partition states that enumerate their source; a window is one read and scans in no direction.
    private static readonly string[] Partitioned =
    [
        .. CorpusRoots.All.SelectMany(StatePaths.Rows)
            .Where(state => state.Kind is UnitKind.IEnumerableSkipTake or UnitKind.IteratorSelect
                or UnitKind.IEnumerableWhere or UnitKind.IEnumerableWhereSelect)
            .Select(state => state.Name),
    ];

    private static readonly string[] Forward =
    [
        "ArrayIEnumerableWhere", "ListIEnumerableWhere", "ArrayIEnumerableWhereSelect", "ListIEnumerableWhereSelect",
        .. Partitioned,
    ];

    private static readonly string[] Armed = ["throwPredicate", "throwSelector"];

    // One run of a record: a state with a count runs once per tuple of its counts.
    private sealed record Row(string State, string Terminal, string Entry, string Outcome, string[] Calls);

    private static IEnumerable<Row> Rows() => OracleRecords.Off
        .Select(pair => (Parts: pair.Key.Split('.'), pair.Value))
        .Where(pair => pair.Parts.Length == 3 && Rooted(pair.Parts[0]))
        .SelectMany(pair => Parse(pair.Parts, pair.Value));

    private static bool Rooted(string state) =>
        Partitioned.Contains(state) || Roots.Any(root => state.StartsWith(root, StringComparison.Ordinal));

    private static IEnumerable<Row> Parse(string[] parts, string record) =>
        from run in OracleSweeps.Of(record)
        let calls = run.Calls.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        select new Row(parts[0], parts[1], parts[2], run.Outcome, calls);

    private static IEnumerable<Row> Scanning(string[] states) =>
        Rows().Where(row => Terminals.Contains(row.Terminal) && states.Contains(row.State));

    private static bool Failed(Row row) => row.Outcome.StartsWith('!');

    private static bool IsArmed(Row row) =>
        Armed.Any(name => row.Entry.StartsWith(name, StringComparison.Ordinal));

    private static bool Empty(Row row) => row.Entry == "n0";

    private static int Lambdas(Row row) =>
        new[] { "Where", "Select" }.Sum(name => row.State.Split(name).Length - 1);

    private static bool ForwardThrows(Row row) => Rows().Any(other => other.State == row.State
        && other.Entry == row.Entry && other.Terminal == "Count" && Failed(other));

    [Fact]
    public void ABackwardScanHasARecordWhereTheLastElementPassesAndNoEarlierLambdaRuns()
    {
        var rows = Scanning(FromEnd).Where(row => !Failed(row) && !Empty(row) && !IsArmed(row)).ToList();

        Assert.Contains(rows, row => row.Calls.Length == Lambdas(row));
    }

    [Fact]
    public void ABackwardScanHasARecordWhereOnlyAnEarlierElementPassesSoTheScanContinues()
    {
        var rows = Scanning(FromEnd).Where(row => !Failed(row) && !Empty(row) && !IsArmed(row)).ToList();

        Assert.Contains(rows, row => row.Calls.Length > Lambdas(row));
    }

    [Fact]
    public void ABackwardScanHasARecordWhereAThrowIsReachedBeforeTheFirstPassFromTheEnd()
    {
        var rows = Scanning(FromEnd).Where(row => IsArmed(row) && Failed(row)).ToList();

        Assert.Contains(rows, row => row.Calls.Length > 1);
    }

    [Fact]
    public void ABackwardScanHasARecordWhereAForwardScanWouldReachAThrowThatTheScanNeverReaches()
    {
        var rows = Scanning(FromEnd).Where(row => IsArmed(row) && !Failed(row)).ToList();

        Assert.Contains(rows, ForwardThrows);
    }

    [Fact]
    public void ABackwardScanHasARecordOverANonEmptySourceWithNoPassingElement()
    {
        var rows = Scanning(FromEnd).Where(row => !Empty(row) && !IsArmed(row) && Failed(row)).ToList();

        Assert.Contains(rows, row => row.Outcome == Invalid);
    }

    [Fact]
    public void ASelectorThatRunsOnceOnTheElementFoundHasARecordWhereItThrows()
    {
        var rows = Scanning(["ArraySelect", "ListSelect", "ArrayWhereSelect", "ListWhereSelect"])
            .Where(row => row.Entry.StartsWith("throwSelector", StringComparison.Ordinal) && Failed(row)).ToList();

        Assert.NotEmpty(rows);
    }

    [Fact]
    public void AForwardScanHasRecordsForALaterPassAThrowANonEmptyNoPassAndAnEmptySource()
    {
        var rows = Scanning(Forward).ToList();

        Assert.Contains(rows, row => !Failed(row) && !Empty(row) && !IsArmed(row));
        Assert.Contains(rows, row => Failed(row) && IsArmed(row));
        Assert.Contains(rows, row => row.Outcome == Invalid && !Empty(row) && !IsArmed(row));
        Assert.Contains(rows, row => Empty(row) && row.Calls.Length == 0);
    }

    // The predicate accepts the first element of the entry and throws on the third.
    [Theory]
    [InlineData("ArrayWhere")]
    [InlineData("ListWhere")]
    public void ALimitEndsAForwardScanBeforeTheThrowThatALongerScanMeets(string source)
    {
        var rows = Scanning(["IEnumerableSkipTake(bounded=1)[" + source + "]"])
            .Where(row => row.Entry == "throwPredicate").ToList();

        Assert.Contains(rows, row => !Failed(row) && row.Calls.Length == 1);
        Assert.Contains(rows, row => Failed(row) && row.Calls.Length == 3);
    }

    [Fact]
    public void EveryScanDirectionHasAnEmptySourceThatCallsNoLambda()
    {
        var empty = Scanning([.. FromEnd, .. Forward]).Where(Empty).ToList();

        Assert.NotEmpty(empty);
        Assert.All(empty, row => Assert.True(row.Calls.Length <= OnAddedItems(row.State), row.State));
    }

    // An Append or a Prepend hands an item to the lambdas of the chain even over an empty source, and only
    // they may run.
    private static int OnAddedItems(string state)
    {
        var root = state.Contains("Array", StringComparison.Ordinal) ? RootKind.Array : RootKind.List;
        var path = StatePaths.From(UnitTable.Start(root)).Single(reached => reached.Key.Name == state).Value;
        return path.Count(op => op is OperatorKind.Append or OperatorKind.Prepend)
            * path.Count(op => OperatorTraits.Filters(op) || op is OperatorKind.Select or OperatorKind.SelectIndexed);
    }
}
