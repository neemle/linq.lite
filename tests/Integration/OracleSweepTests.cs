using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleSweepTests
{
    private static readonly int[] Indexes = [int.MinValue, -1, 0, 1, 2, 3, 4, 5, int.MaxValue];

    private static readonly int[] Plain = [3, -2, 7, 0, 5];

    private static readonly int[] Repeated = [3, 5, 3, 5, 3];

    private const string OutOfRange = "!System.ArgumentOutOfRangeException(index)";

    private static (string[] Outcomes, List<string[]> Calls) Record(string id)
    {
        var fields = OracleRecords.Off[id].Split('\t');
        var groups = new List<List<string>>();
        foreach (var call in fields[2].Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (call == "#")
            {
                groups.Add([]);
            }
            else
            {
                groups[^1].Add(call);
            }
        }

        return (fields[1].Split('|'), groups.Select(group => group.ToArray()).ToList());
    }

    [Theory]
    [InlineData("ArraySelect")]
    [InlineData("ListSelect")]
    public void TheIndexSweepOfASelectStateReachesEveryEdgeAndCallsTheSelectorOnlyOnAHit(string state)
    {
        var (outcomes, calls) = Record(state + ".ElementAt.n5");

        var results = Plain.Select(x => x * 2).ToArray();
        Assert.Equal(Indexes.Length, outcomes.Length);
        Assert.Equal(Indexes.Length, calls.Count);
        for (var at = 0; at < Indexes.Length; at++)
        {
            var hit = Indexes[at] >= 0 && Indexes[at] < results.Length;
            Assert.Equal(hit ? results[Indexes[at]].ToString() : OutOfRange, outcomes[at]);
            Assert.Equal(hit ? 1 : 0, calls[at].Length);
        }
    }

    [Theory]
    [InlineData("ArraySelect.Contains.n5", 0)]
    [InlineData("ListSelect.Contains.n5", 0)]
    [InlineData("ArraySelect.Contains.repeated", 1)]
    [InlineData("ListSelect.Contains.repeated", 1)]
    public void TheValueSweepFindsTheFirstMiddleAndLastElementAndAnAbsentValueAndStopsAtTheFirstOfRepeated(
        string id,
        int source)
    {
        var results = (source == 0 ? Plain : Repeated).Select(x => x * 2).ToArray();
        var (outcomes, calls) = Record(id);

        var wanted = new[] { 0, 1_000_003, results[0], results[results.Length / 2], results[^1] }.Distinct().ToArray();
        Assert.Equal(wanted.Length, outcomes.Length);
        for (var at = 0; at < wanted.Length; at++)
        {
            var position = Array.IndexOf(results, wanted[at]);
            Assert.Equal(position >= 0 ? "true" : "false", outcomes[at]);
            Assert.Equal(position >= 0 ? position + 1 : results.Length, calls[at].Length);
        }
    }

    [Fact]
    public void TheNullValueOfTheReferenceAndNullableDomainsIsComparedAgainstTheNullElement()
    {
        var typed = OracleRecords.Off
            .Where(pair => pair.Key.EndsWith(".Select.Contains.n5", StringComparison.Ordinal)
                && pair.Key.StartsWith("Typed.", StringComparison.Ordinal)
                && (pair.Key.Contains(".string-string.", StringComparison.Ordinal)
                    || pair.Key.Contains(".nullable-nullable.", StringComparison.Ordinal)))
            .ToList();

        Assert.NotEmpty(typed);
        Assert.All(typed, pair => Assert.Equal("true", pair.Value.Split('\t')[1].Split('|')[0]));
    }
}
