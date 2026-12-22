using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MinMaxCorpusTests
{
    private const string Invalid = "!System.InvalidOperationException";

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

    private static List<Row> Rows(string terminal) =>
    [
        .. from pair in OracleRecords.Off
           let parts = pair.Key.Split('.')
           where parts[1] is "Array" or "List" && parts.Length > 3 && parts[^2] == terminal
           select new Row(
               parts[^1],
               [.. parts.Skip(2).SkipLast(2).Where(part => part is "Where" or "Select")],
               pair.Value.Split('\t')[1].Split('|')[0]),
    ];
}
