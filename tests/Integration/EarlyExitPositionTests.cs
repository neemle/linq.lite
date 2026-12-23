using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EarlyExitPositionTests
{
    private const string Invalid = "!System.InvalidOperationException";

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

    private static IEnumerable<Record> ArmedRows() => Exiting().Where(record => Armed.Contains(record.Entry));

    private static IEnumerable<(Record Record, string Counted)> Counted(IEnumerable<Record> records)
    {
        foreach (var record in records)
        {
            var parts = record.Id.Split('.');
            parts[^2] = "Count";
            if (OracleRecords.Off.TryGetValue(string.Join('.', parts), out var counted))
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
        Assert.All(filled.Where(record => record.Terminal != "First"), record => Assert.False(Throws(record)));
        Assert.Contains(filled, record => record.Terminal == "First" && record.Outcome != Invalid);
    }

    [Fact]
    public void AnEmptySourceCallsNoLambdaAndFailsOnlyInFirst()
    {
        var empty = Exiting().Where(record => record.Entry == "n0").ToList();

        Assert.NotEmpty(empty);
        Assert.All(empty, record => Assert.Equal(string.Empty, record.Calls));
        Assert.All(empty, record => Assert.All(
            record.Outcomes,
            outcome => Assert.Equal(record.Terminal == "First", outcome == Invalid)));
    }
}
