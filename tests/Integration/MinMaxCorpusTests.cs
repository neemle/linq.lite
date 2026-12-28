using System.Globalization;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
[Collection(nameof(WholeCorpusCollection))]
public sealed class MinMaxCorpusTests
{
    private const string Invalid = "!System.InvalidOperationException";

    private static readonly string[] Filters = ["Where", "WhereIndexed"];

    private sealed record Row(string Entry, string[] Operators, string Result);

    [Theory]
    [InlineData("Min", int.MinValue)]
    [InlineData("Max", int.MaxValue)]
    public void TheRecordsOfEachTerminalReachEverySituationOfTheCorpus(string terminal, int extreme)
    {
        var rows = Rows(terminal);

        Assert.NotEmpty(rows);
        Assert.NotEqual(0, rows.Count(row => row.Entry == "n0" && row.Result == Invalid));
        Assert.NotEqual(0, rows.Count(row => row.Entry == "n1" && row.Result != Invalid));
        Assert.NotEqual(0, rows.Count(row => row.Entry == "repeated" && row.Result != Invalid));
        var rejected = rows.Count(row => row.Entry != "n0" && row.Operators.Contains("Where") && row.Result == Invalid);
        Assert.NotEqual(0, rejected);
        var text = extreme.ToString(CultureInfo.InvariantCulture);
        var reached = rows.Count(row => row.Entry == "extremes" && row.Result.EndsWith(text, StringComparison.Ordinal));
        Assert.NotEqual(0, reached);
    }

    [Theory]
    [InlineData("Min")]
    [InlineData("Max")]
    public void TheRecordsReachAnAnswerTakenFromTheStartTheMiddleAndTheEndOfASource(string terminal)
    {
        var places =
            from row in Rows(terminal)
            where !row.Result.StartsWith('!') && row.Operators.All(Filters.Contains)
            let values = Corpus.Entries.Single(entry => entry.Name == row.Entry).Values
            where values is { Count: > 2 }
            select Place(values, row.Result);

        Assert.Superset(new HashSet<string>(["first", "middle", "last"]), places.ToHashSet());
    }

    // The rows of one filter form must not stand in for those of the other; no Min over the plain Where ends a source.
    [Theory]
    [InlineData("Min", "Where", "first middle")]
    [InlineData("Max", "Where", "first middle last")]
    [InlineData("Max", "WhereIndexed", "first middle last")]
    public void EachFilterFormReachesPlacesOfASourceByItsOwnRows(string terminal, string filter, string reached)
    {
        var places =
            from row in Rows(terminal)
            where !row.Result.StartsWith('!') && row.Operators.Contains(filter)
                && row.Operators.All(name => name == "Where" || name == filter)
            let values = Corpus.Entries.Single(entry => entry.Name == row.Entry).Values
            where values is { Count: > 2 }
            select Place(values, row.Result);

        Assert.Superset(new HashSet<string>(reached.Split(' ')), places.ToHashSet());
    }

    private static string Place(IReadOnlyList<int> values, string answer)
    {
        var number = int.Parse(answer, CultureInfo.InvariantCulture);
        var found = Enumerable.Range(0, values.Count).Where(at => values[at] == number).ToList();

        return found switch
        {
            [0] => "first",
            [var at] => at == values.Count - 1 ? "last" : "middle",
            _ => "not one place",
        };
    }

    private static List<Row> Rows(string terminal) =>
    [
        .. from pair in OracleRecords.Off
           let parts = pair.Key.Split('.')
           where parts[1] is "Array" or "List" && parts.Length > 3 && parts[^2] == terminal
           select new Row(
               parts[^1],
               parts[2..^2],
               pair.Value.Split('\t')[1].Split('|')[0]),
    ];
}
