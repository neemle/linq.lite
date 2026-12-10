using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleExceptionTests
{
    private static readonly IReadOnlyDictionary<string, string> GeneratorOff = new Dictionary<string, string> { ["LinqLiteEnabled"] = "false" };

    private static readonly Lazy<IReadOnlyDictionary<string, string>> Records = new(() =>
    {
        var result = Harness.Run(OracleProgram.Build().Source, GeneratorOff);
        Assert.Null(result.Failure);
        return result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).ToDictionary(line => line.Split('\t')[0], StringComparer.Ordinal);
    });

    [Fact]
    public void ThePredicateThatThrowsOnSevenRecordsItsCallsUpToAndIncludingTheThrowingCall()
    {
        Assert.Equal(
            "ArrayWhere.ToList.throwPredicate\t!System.InvalidOperationException\tWhere0(3) Where0(-2) Where0(7)",
            Records.Value["ArrayWhere.ToList.throwPredicate"]);
    }

    [Fact]
    public void TheSelectorThatThrowsOnMinusTwoRecordsItsCallsUpToAndIncludingTheThrowingCall()
    {
        Assert.Equal(
            "ArraySelect.ToList.throwSelector\t!System.InvalidOperationException\tSelect0(3) Select0(-2)",
            Records.Value["ArraySelect.ToList.throwSelector"]);
    }

    [Fact]
    public void TheSumOfMaxValueAndOneRecordsTheOverflowAndBothPredicateCalls()
    {
        Assert.Equal(
            "ArrayWhere.Sum.overflow\t!System.OverflowException\tWhere0(2147483647) Where0(1)",
            Records.Value["ArrayWhere.Sum.overflow"]);
    }

    [Fact]
    public void TheNullSourceRecordsTheArgumentNullExceptionWithItsParamNameAndNoCalls()
    {
        Assert.Equal(
            "ArrayWhere.Count.nullSource\t!System.ArgumentNullException(source)\t",
            Records.Value["ArrayWhere.Count.nullSource"]);
    }

    [Fact]
    public void ANullPredicateRecordsTheArgumentNullExceptionWithItsParamNameAndNoCalls()
    {
        Assert.Equal(
            "ArrayRoot.Where.nullPredicate\t!System.ArgumentNullException(predicate)\t",
            Records.Value["ArrayRoot.Where.nullPredicate"]);
    }

    [Fact]
    public void ANullSelectorBehindAPredicateRecordsTheArgumentNullExceptionWithItsParamNameAndNoCalls()
    {
        Assert.Equal(
            "ArrayWhere.Select.nullSelector\t!System.ArgumentNullException(selector)\t",
            Records.Value["ArrayWhere.Select.nullSelector"]);
    }

    [Fact]
    public void TheSumOfSelectedValuesThatOverflowRecordsTheOverflowAndBothSelectorCalls()
    {
        Assert.Equal(
            "ArraySelect.Sum.overflowSelect\t!System.OverflowException\tSelect0(1073741825) Select0(1073741825)",
            Records.Value["ArraySelect.Sum.overflowSelect"]);
    }

    [Fact]
    public void ARecordNeverCarriesAnExceptionMessage()
    {
        var failures = Records.Value.Values.Where(record => record.Split('\t')[1].StartsWith('!')).ToList();

        Assert.NotEmpty(failures);
        Assert.All(failures, record => Assert.Matches(@"^[^\t]+\t![A-Za-z.]+(\([A-Za-z]+\))?\t[^\t]*$", record));
    }

    [Fact]
    public void EveryChainRunsOverEveryCorpusEntry()
    {
        var suffixes = Records.Value.Keys.Select(id => id.Split('.').Last()).Distinct().ToList();

        Assert.Equal(Corpus.EntryCount, suffixes.Count);
        Assert.All(suffixes, suffix => Assert.Equal(Records.Value.Count / Corpus.EntryCount, Records.Value.Keys.Count(id => id.EndsWith("." + suffix, StringComparison.Ordinal))));
    }
}
