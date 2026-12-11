using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleExceptionTests
{
    private static readonly Lazy<IReadOnlyDictionary<string, string>> Records = new(() => OracleRecords.Off);

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void ThePredicateThatThrowsOnSevenRecordsItsCallsUpToAndIncludingTheThrowingCall(string root)
    {
        Assert.Equal(
            root + "Where.ToList.throwPredicate\t!System.InvalidOperationException\tWhere0(3) Where0(-2) Where0(7)",
            Records.Value[root + "Where.ToList.throwPredicate"]);
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void TheSelectorThatThrowsOnMinusTwoRecordsItsCallsUpToAndIncludingTheThrowingCall(string root)
    {
        Assert.Equal(
            root + "Select.ToList.throwSelector\t!System.InvalidOperationException\tSelect0(3) Select0(-2)",
            Records.Value[root + "Select.ToList.throwSelector"]);
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void TheSumOfMaxValueAndOneRecordsTheOverflowAndBothPredicateCalls(string root)
    {
        Assert.Equal(
            root + "Where.Sum.overflow\t!System.OverflowException\tWhere0(2147483647) Where0(1)",
            Records.Value[root + "Where.Sum.overflow"]);
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void TheNullSourceRecordsTheArgumentNullExceptionWithItsParamNameAndNoCalls(string root)
    {
        Assert.Equal(
            root + "Where.Count.nullSource\t!System.ArgumentNullException(source)\t",
            Records.Value[root + "Where.Count.nullSource"]);
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void ANullPredicateRecordsTheArgumentNullExceptionWithItsParamNameAndNoCalls(string root)
    {
        Assert.Equal(
            root + "Root.Where.nullPredicate\t!System.ArgumentNullException(predicate)\t",
            Records.Value[root + "Root.Where.nullPredicate"]);
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void ANullSelectorBehindAPredicateRecordsTheArgumentNullExceptionWithItsParamNameAndNoCalls(string root)
    {
        Assert.Equal(
            root + "Where.Select.nullSelector\t!System.ArgumentNullException(selector)\t",
            Records.Value[root + "Where.Select.nullSelector"]);
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void TheSumOfSelectedValuesThatOverflowRecordsTheOverflowAndBothSelectorCalls(string root)
    {
        Assert.Equal(
            root + "Select.Sum.overflowSelect\t!System.OverflowException\tSelect0(1073741825) Select0(1073741825)",
            Records.Value[root + "Select.Sum.overflowSelect"]);
    }

    [Fact]
    public void ARecordNeverCarriesAnExceptionMessage()
    {
        var failures = Records.Value.Values.Where(record => record.Split('\t')[1].StartsWith('!')).ToList();

        Assert.NotEmpty(failures);
        Assert.All(failures, record => Assert.Matches(@"^[^\t]+\t![A-Za-z.]+(\([A-Za-z]+\))?(\|[^\t]*)?\t[^\t]*$", record));
    }

    [Fact]
    public void NoRecordOfTheReferenceFlagsAnAliasedResultOrAChangedSource()
    {
        Assert.DoesNotContain(Records.Value.Values, record => record.Contains("!aliased", StringComparison.Ordinal) || record.Contains("!source-changed", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryChainRunsOverEveryCorpusEntry()
    {
        var suffixes = Records.Value.Keys.Select(id => id.Split('.').Last()).Distinct().ToList();
        var overflow = new[] { "overflow", "overflowSelect" };
        var typed = Records.Value.Keys.Count(id => id.StartsWith("Typed.", StringComparison.Ordinal) || id.StartsWith("Cycle.", StringComparison.Ordinal));

        Assert.Equal(Corpus.EntryCount, suffixes.Count);
        var others = (Records.Value.Count - typed) / Corpus.EntryCount;
        var typedShapes = typed / (Corpus.EntryCount - overflow.Length);

        Assert.Equal(Records.Value.Count, (others * Corpus.EntryCount) + typed);
        Assert.All(suffixes.Except(overflow), suffix => Assert.Equal(others + typedShapes, Records.Value.Keys.Count(id => id.EndsWith("." + suffix, StringComparison.Ordinal))));
        Assert.All(overflow, suffix => Assert.Equal(others, Records.Value.Keys.Count(id => id.EndsWith("." + suffix, StringComparison.Ordinal))));
    }
}
