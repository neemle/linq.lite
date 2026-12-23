using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CountSlotTests
{
    private static readonly string[] CountLinks = ["Skip", "Take"];

    private static readonly string[] Plain = ["n0", "n1", "n2", "n5"];

    private static IEnumerable<int> Values(string entry) => Corpus.Entries.Single(one => one.Name == entry).Values!;

    private static int[] Counts(string entry)
    {
        var length = Values(entry).Count();
        return [.. new[] { -1, 0, 1, length - 1, length, length + 1, int.MaxValue }.Distinct()];
    }

    private static string[] Outcomes(string id) => OracleRecords.Off[id].Split('\t')[1].Split('|');

    private static string Show(IEnumerable<int> values) => "[" + string.Join(",", values) + "]";

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void EveryCountOfACorpusEntryRunsThroughTheOneRowOfItsChain(string root)
    {
        foreach (var entry in Plain)
        {
            var skipped = Counts(entry).Select(count => Show(Values(entry).Skip(count)));
            var taken = Counts(entry).Select(count => Show(Values(entry).Take(count)));

            Assert.Equal(skipped, Outcomes("CountRefusals." + root + ".Skip.ToList." + entry));
            Assert.Equal(taken, Outcomes("CountRefusals." + root + ".Take.ToList." + entry));
        }
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void AValueEntryRunsTheFullCrossProductOfTheSlots(string root)
    {
        foreach (var entry in Plain)
        {
            var expected =
                from skip in Counts(entry)
                from take in Counts(entry)
                select Show(Values(entry).Skip(skip).Take(take));

            Assert.Equal(expected, Outcomes("CountRefusals." + root + ".Skip.Take.ToList." + entry));
        }
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void AnyOtherEntryRunsEachSlotThroughEveryValueWhileTheOthersLetEverythingThrough(string root)
    {
        const string Entry = "nullTerminal";
        var first = Counts(Entry).Select(take => (Take: take, Skip: 0));
        var second = Counts(Entry).Select(skip => (Take: int.MaxValue, Skip: skip));

        var expected = first.Concat(second).Distinct()
            .Select(pair => Show(Values(Entry).Take(pair.Take).Skip(pair.Skip)));

        Assert.Equal(expected, Outcomes("CountRefusals." + root + ".Take.Skip.ToList." + Entry));
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void ATerminalArmedToThrowOnItsFirstCallThrowsForEveryCountThatReachesIt(string root)
    {
        const string Entry = "throwTerminal";

        var expected = Counts(Entry)
            .Select(count => Values(Entry).Take(count).Any() ? "!System.InvalidOperationException" : "0");

        Assert.Equal(expected, Outcomes("CountRefusals." + root + ".Take.CountPredicate." + Entry));
    }

    [Fact]
    public void ANullSourceFailsEveryCountOfEveryChainWithNoLambdaCall()
    {
        var rows = OracleRecords.Off
            .Where(pair => pair.Key.StartsWith("CountRefusals.", StringComparison.Ordinal)
                && pair.Key.EndsWith(".nullSource", StringComparison.Ordinal))
            .Select(pair => pair.Value.Split('\t'))
            .ToList();

        Assert.NotEmpty(rows);
        Assert.All(rows, row => Assert.All(
            row[1].Split('|'),
            outcome => Assert.Equal("!System.ArgumentNullException(source)", outcome)));
        Assert.All(rows, row => Assert.All(row[2].Split(' '), call => Assert.Equal("#", call)));
    }

    [Fact]
    public void EveryCountChainIsExpectedRefusedAtItsFirstCountLinkOverBothRoots()
    {
        var chains = OracleSet.Default.Chains().Where(chain => chain.Family == ChainFamily.CountRefusals).ToList();

        Assert.Equal(Enum.GetValues<RootKind>(), chains.Select(chain => chain.Root).Distinct().Order());
        foreach (var chain in chains)
        {
            var first = chain.Operators.ToList().FindIndex(op => CountLinks.Contains(op.ToString()));

            Assert.Equal((RefusalReason.LinkOutsideUnitTable, first), (chain.Fold.Refusal, chain.Fold.FailingLink));
        }
    }

}
