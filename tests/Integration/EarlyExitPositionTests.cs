using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
[Collection(nameof(WholeCorpusCollection))]
public sealed class EarlyExitPositionTests
{
    private const string Invalid = "!System.InvalidOperationException";

    private const string Concat = nameof(OperatorKind.Concat);

    private static readonly string[] Exits = ["Any", "First", "FirstOrDefault"];

    private static readonly string[] Armed = ["throwPredicate", "throwSelector"];

    private static readonly string[] Filled = ["n1", "n2", "n5"];

    private sealed record Record(string Id, string Terminal, string Entry, string[] Outcomes, string Calls)
    {
        public string Outcome => Outcomes[0];
    }

    private static IEnumerable<Record> Records() => OracleRecords.Off
        .Where(pair => pair.Key.Split('.') is [_, "Array" or "List", .., _, _] parts && !parts.Contains("around"))
        .Select(pair => Parse(pair.Key, pair.Value));

    private static Record Parse(string id, string record)
    {
        var parts = id.Split('.');
        var fields = record.Split('\t');
        var calls = fields[2].Split(' ').Where(call => call != "#");
        return new Record(id, parts[^2], parts[^1], fields[1].Split('|'), string.Join(' ', calls));
    }

    private static IEnumerable<Record> Exiting() => Records().Where(record => Exits.Contains(record.Terminal));

    private static bool Throws(Record record) => record.Outcome.StartsWith('!');

    // A run whose Range or Repeat operand refuses its count builds no chain, so the first run that does is judged.
    private static bool FirstRunOfTheChainThrows(Record record)
    {
        var refused = OracleSweeps.RefusesACount(record.Id, record.Outcomes.Length);
        return record.Outcomes.Where((_, run) => !refused[run]).First().StartsWith('!');
    }

    private static IEnumerable<Record> ArmedRows() => Exiting().Where(record => Armed.Contains(record.Entry));

    // The Count row of the same chain. One item alone is accepted with Count, so that row is the table's row of the
    // state, not the refused family's. A chain that the covering families wrote with no Count has none.
    private static string CountOf(string id)
    {
        var parts = id.Split('.');
        parts[^2] = "Count";
        var sibling = string.Join('.', parts);
        return OracleRecords.Off.ContainsKey(sibling) || Accepted(parts) is not { } state
            ? sibling
            : state.Name + "." + Operands(parts) + "Count." + parts[^1];
    }

    private static string Operands(string[] parts) => string.Concat(parts[2..^2]
        .Where(link => link.StartsWith(Concat, StringComparison.Ordinal))
        .Select(link => link[Concat.Length..] + "Operand."));

    // The table writes one row per state, over the first links that reach it: every chain with an index link shares a
    // state, so the state's row answers for this chain only where those links are this chain's.
    private static UnitState? Accepted(string[] parts)
    {
        var start = UnitTable.Start(Enum.Parse<RootKind>(parts[1]));
        UnitState? state = start;
        List<OperatorKind> links = [];
        foreach (var link in parts[2..^2])
        {
            var name = link.StartsWith(Concat, StringComparison.Ordinal) ? Concat : link;
            var known = Enum.TryParse<OperatorKind>(name, out var op);
            state = known ? state?.Next(op) : null;
            links.Add(op);
        }

        return state?.Answer(TerminalKind.Count) is not null && Written(start, state, links) ? state : null;
    }

    private static bool Written(UnitState start, UnitState state, List<OperatorKind> links) =>
        StatePaths.From(start).TryGetValue(state, out var path) && path.SequenceEqual(links);

    private static bool Adds(Record record) => Enum.GetValues<OperatorKind>()
        .Where(WrapperShapes.Adds)
        .Any(op => record.Id.Split('.')[2..^2].Any(link => link.StartsWith(op.ToString(), StringComparison.Ordinal)));

    // An item or an operand before a Where or a Select gives the lambda elements over an empty source too.
    private static bool HandsAnItemToALambda(Record record) => record.Id.Split('.')
        .SkipWhile(link => link is not ("Append" or "Prepend")
            && !link.StartsWith(Concat, StringComparison.Ordinal))
        .Any(link => link is "Where" or "Select" or "WhereIndexed" or "SelectIndexed");

    private static string[] OverNothing(Record record)
    {
        if (!Adds(record))
        {
            return record.Outcomes;
        }

        var lengths = OracleRecords.Off[CountOf(record.Id)].Split('\t')[1].Split('|');
        Assert.Equal(record.Outcomes.Length, lengths.Length);
        return [.. record.Outcomes.Where((_, tuple) => lengths[tuple] == "0")];
    }

    private static IEnumerable<(Record Record, string Counted)> Counted(IEnumerable<Record> records)
    {
        foreach (var record in records)
        {
            if (OracleRecords.Off.TryGetValue(CountOf(record.Id), out var counted))
            {
                yield return (record, counted.Split('\t')[1].Split('|')[0]);
            }
        }
    }

    [Fact]
    public void AFirstElementThatEndsTheScanLeavesALaterThrowingLambdaUnreached()
    {
        var armed = ArmedRows().Where(record => !Throws(record)).ToList();

        Assert.NotEmpty(armed);
        Assert.Contains(Counted(armed), pair => pair.Counted.StartsWith('!'));
    }

    [Fact]
    public void ALambdaThatThrowsBeforeAnyElementEndsTheScanThrowsFromTheExitTerminal()
    {
        var thrown = ArmedRows().Where(record => record.Terminal != "First" && Throws(record)).ToList();

        Assert.NotEmpty(thrown);
        var compared = Counted(thrown).ToList();
        Assert.NotEmpty(compared);
        Assert.All(compared, pair => Assert.Equal(pair.Record.Outcome, pair.Counted));
    }

    [Fact]
    public void ANonEmptySourceWithNoElementThatEndsTheScanFailsInFirstAndGivesDefaultOrFalseElsewhere()
    {
        var filled = Exiting().Where(record => Filled.Contains(record.Entry)).ToList();

        Assert.Contains(filled, record => record.Terminal == "First" && record.Outcome == Invalid);
        Assert.All(
            filled.Where(record => record.Terminal != "First"),
            record => Assert.False(FirstRunOfTheChainThrows(record), record.Id));
        Assert.Contains(filled, record => record.Terminal == "First" && record.Outcome != Invalid);
    }

    [Fact]
    public void AnEmptySourceCallsNoLambdaAndFailsOnlyInFirst()
    {
        var empty = Exiting()
            .Where(record => record.Entry == "n0" && !HandsAnItemToALambda(record))
            .Select(record => (Record: record, Outcomes: OverNothing(record)))
            .Where(pair => pair.Outcomes.Length > 0)
            .ToList();

        Assert.NotEmpty(empty);
        Assert.Contains(empty, pair => Adds(pair.Record) && pair.Record.Terminal == "First");
        Assert.All(empty, pair => Assert.Equal(string.Empty, pair.Record.Calls));
        Assert.All(empty, pair => Assert.All(
            pair.Outcomes,
            outcome => Assert.Equal(pair.Record.Terminal == "First", outcome == Invalid)));
    }
}
