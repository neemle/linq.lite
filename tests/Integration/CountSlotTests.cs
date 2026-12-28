using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture(nameof(OracleRecords))]
[Collection(nameof(WholeCorpusCollection))]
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

    private static string Short(string root) => "Short." + root + ".Take";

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

        var taken = Counts(Entry).Select(take => (Take: take, Skip: 0));
        var skipped = Counts(Entry).Select(skip => (Take: int.MaxValue, Skip: skip));

        var turned = taken.Concat(skipped).Distinct()
            .Select(pair => Show(Values(Entry).Take(pair.Take).Skip(pair.Skip)));

        Assert.Equal(turned, Outcomes(Short(root) + ".Skip.ToList." + Entry));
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

        var taken = Counts(Entry)
            .Select(count => Values(Entry).Take(count).Any() ? "!System.InvalidOperationException" : "0");

        Assert.Equal(taken, Outcomes(Short(root) + ".CountPredicate." + Entry));
    }

    [Fact]
    public void ANullSourceFailsEveryCountOfEveryChainWithNoLambdaCall()
    {
        var rows = OracleRecords.Off
            .Where(pair => (pair.Key.StartsWith("DeepSkips.", StringComparison.Ordinal)
                    || CorpusRoots.All.Any(root =>
                        pair.Key.StartsWith(Short(root.ToString()), StringComparison.Ordinal)))
                && pair.Key.EndsWith(".nullSource", StringComparison.Ordinal))
            .Select(pair => pair.Value.Split('\t'))
            .ToList();

        Assert.Contains(rows, row => row[0].StartsWith("DeepSkips.", StringComparison.Ordinal));
        Assert.Contains(rows, row => row[0].StartsWith("Short.", StringComparison.Ordinal));
        Assert.All(rows, row => Assert.All(
            row[1].Split('|'),
            outcome => Assert.Equal("!System.ArgumentNullException(source)", outcome)));
        Assert.All(rows, row => Assert.All(row[2].Split(' '), call => Assert.Equal("#", call)));
    }

    [Fact]
    public void AChainWithMoreSkipsThanABodyEachIsWrittenWithEveryTerminalAndAccepted()
    {
        var chains = OracleSet.Default.Chains().Where(chain => chain.Family == ChainFamily.DeepSkips).ToList();

        Assert.Equal(CorpusRoots.All, chains.Select(chain => chain.Root).Distinct().Order());
        Assert.Equal(
            TerminalForms.Tabled.Where(kind => !TerminalForms.Builds(kind)),
            chains.Select(chain => chain.Terminal).Distinct().Order());
        Assert.All(chains, chain => Assert.True(chain.Fold.Accepted));
        // Under a filter the two selectors of one chain join, so its dropped Skips make few enough bodies for a tree.
        OperatorKind[] joined =
        [
            OperatorKind.Where, OperatorKind.Skip, OperatorKind.Select, OperatorKind.Skip, OperatorKind.Select,
            OperatorKind.Take, OperatorKind.Where, OperatorKind.Skip,
        ];
        Assert.Contains(chains, chain => chain.Operators.SequenceEqual(joined));
        Assert.All(chains, chain => Assert.Equal(
            chain.Operators.SequenceEqual(joined) ? 1 << UnitTable.DeadSkipBound : null,
            SkipTree.Of(chain.Root, chain.Operators)?.Leaves));
    }
}
