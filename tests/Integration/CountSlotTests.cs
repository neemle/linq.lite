using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
public sealed class CountSlotTests
{
    private static readonly string[] Plain = ["n0", "n1", "n2", "n5"];

    private static IEnumerable<int> Values(string entry) => Corpus.Entries.Single(one => one.Name == entry).Values!;

    private static int[] Counts(string entry)
    {
        var length = Values(entry).Count();
        return [.. new[] { -1, 0, 1, length - 1, length, length + 1, int.MaxValue }.Distinct()];
    }

    private static string[] Outcomes(string id) => OracleRecords.Off[id].Split('\t')[1].Split('|');

    private static string Show(IEnumerable<int> values) => "[" + string.Join(",", values) + "]";

    // The id of a Table chain: the state the chain ends in, or starts its last link at, and that step.
    private static string Root(string root) => root + "Root";

    private static string Window(string root) => "IListSkipTake[" + root + "Root]";

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void EveryCountOfACorpusEntryRunsThroughTheOneRowOfItsChain(string root)
    {
        foreach (var entry in Plain)
        {
            var skipped = Counts(entry).Select(count => Show(Values(entry).Skip(count)));
            var taken = Counts(entry).Select(count => Show(Values(entry).Take(count)));

            Assert.Equal(skipped, Outcomes(Root(root) + ".Skip." + entry));
            Assert.Equal(taken, Outcomes(Root(root) + ".Take." + entry));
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

            Assert.Equal(expected, Outcomes(Window(root) + ".Take." + entry));
        }
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void AnyOtherEntryRunsEachSlotThroughEveryValueWhileTheOthersLetEverythingThrough(string root)
    {
        const string Entry = "nullTerminal";
        var first = Counts(Entry).Select(skip => (Skip: skip, Take: int.MaxValue));
        var second = Counts(Entry).Select(take => (Skip: 0, Take: take));

        var expected = first.Concat(second).Distinct()
            .Select(pair => Show(Values(Entry).Skip(pair.Skip).Take(pair.Take)));

        Assert.Equal(expected, Outcomes(Window(root) + ".Take." + Entry));
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void ATerminalArmedToThrowOnItsFirstCallThrowsForEveryCountThatReachesIt(string root)
    {
        const string Entry = "throwTerminal";

        var expected = Counts(Entry)
            .Select(count => Values(Entry).Skip(count).Any() ? "!System.InvalidOperationException" : "0");

        Assert.Equal(expected, Outcomes(Window(root) + ".CountPredicate." + Entry));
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
    public void ACountChainThatStaysRefusedHasACountAfterAWhereAndIsRefusedAtThatLink()
    {
        var chains = OracleSet.Default.Chains().Where(chain => chain.Family == ChainFamily.CountRefusals).ToList();

        Assert.Equal(Enum.GetValues<RootKind>(), chains.Select(chain => chain.Root).Distinct().Order());
        foreach (var chain in chains)
        {
            Assert.Contains(chain.Operators[^1], new[] { OperatorKind.Skip, OperatorKind.Take });
            Assert.Contains(OperatorKind.Where, chain.Operators.SkipLast(1));
            Assert.Equal(
                (RefusalReason.LinkOutsideUnitTable, chain.Operators.Count - 1),
                (chain.Fold.Refusal, chain.Fold.FailingLink));
        }

        var stateful = chains.Where(chain => chain.Operators.Count > 2).Select(chain => chain.Operators.Count);
        Assert.Equal([3, 4], stateful.Distinct().Order());
    }
}
