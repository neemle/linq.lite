using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
[Collection(nameof(WholeCorpusCollection))]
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

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void ASumThatOverflowsBeforeTheLastElementStopsTheLambdaCallsAtTheOverflow(string root)
    {
        Assert.Equal(
            root + "Where.Sum.overflowTail\t!System.OverflowException\tWhere0(2147483647) Where0(1)",
            Records.Value[root + "Where.Sum.overflowTail"]);
        Assert.Equal(
            root + "Select.Sum.overflowSelectTail\t!System.OverflowException\tSelect0(1073741825) Select0(1073741825)",
            Records.Value[root + "Select.Sum.overflowSelectTail"]);
        Assert.Equal(
            "Length4." + root + ".Where.Where.Where.Where.Sum.overflowTail\t!System.OverflowException\t"
            + "Where0(2147483647) Where1(2147483647) Where2(2147483647) Where3(2147483647) "
            + "Where0(1) Where1(1) Where2(1) Where3(1)",
            Records.Value["Length4." + root + ".Where.Where.Where.Where.Sum.overflowTail"]);
    }

    [Fact]
    public void TheOverflowEntriesWithTrailingElementsAreBranchesOfEveryFamilyThatRunsASum()
    {
        const string After = " overflows with elements after it";
        var required = Coverage.Required();
        var dropped = Coverage.Uncovered(["overflowTail", "overflowSelectTail"]);

        Assert.Contains("ArrayWhere.Sum" + After, required);
        Assert.Contains("ListWhereSelect.Sum" + After, required);
        Assert.Contains("Length4 chain Where.Where.Select.Select.Sum of the Array root" + After, required);
        Assert.Contains("Nested chain Select.Sum around Where.Select.ToList of the List root" + After, required);
        Assert.DoesNotContain(required, branch => branch.StartsWith("Cycle ", StringComparison.Ordinal)
            && branch.EndsWith(After, StringComparison.Ordinal));
        Assert.Contains("ArrayWhere.Sum" + After, dropped);
        Assert.Contains("Length4 chain Where.Where.Select.Select.Sum of the Array root" + After, dropped);
        Assert.DoesNotContain("ArrayWhere.Sum" + After, Coverage.Uncovered(["overflowTail"]));
    }

    [Fact]
    public void ARecordNeverCarriesAnExceptionMessage()
    {
        var failures = Records.Value.Values.Where(record => record.Split('\t')[1].StartsWith('!'));

        Assert.NotEmpty(failures);
        Assert.All(failures, record => Assert.Matches(@"^[^\t]+\t![A-Za-z.]+(\([A-Za-z]+\))?(\|[^\t]*)?\t[^\t]*$",
            record));
    }

    [Fact]
    public void NoRecordOfTheReferenceFlagsAnAliasedResultOrAChangedSource()
    {
        Assert.DoesNotContain(Records.Value.Values,
            record => record.Contains("!aliased", StringComparison.Ordinal)
                || record.Contains("!source-changed", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryChainRunsOverEveryCorpusEntry()
    {
        var records = Records.Value.Keys
            .Where(id => !id.StartsWith(nameof(ChainFamily.Generated) + ".", StringComparison.Ordinal))
            .ToList();
        var suffixes = records.Select(id => id.Split('.').Last()).Distinct().ToList();
        var overflow = new[] { "overflow", "overflowSelect", "overflowTail", "overflowSelectTail" };
        var typed = records.Count(id => id.StartsWith("Typed.", StringComparison.Ordinal)
            || id.StartsWith("Cycle.", StringComparison.Ordinal));

        Assert.Equal(Corpus.EntryCount, suffixes.Count);
        var others = (records.Count - typed) / Corpus.EntryCount;
        var typedShapes = typed / (Corpus.EntryCount - overflow.Length);

        Assert.Equal(records.Count, (others * Corpus.EntryCount) + typed);
        Assert.All(suffixes.Except(overflow), suffix => Assert.Equal(others + typedShapes,
            records.Count(id => id.EndsWith("." + suffix, StringComparison.Ordinal))));
        Assert.All(overflow, suffix => Assert.Equal(others,
            records.Count(id => id.EndsWith("." + suffix, StringComparison.Ordinal))));
    }
}
