using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleCoverageTests
{
    private static readonly string[] Terminals =
        [
            "Count", "Sum", "ToList", "CountPredicate", "AnyPredicate", "AllPredicate", "Any", "First",
            "FirstOrDefault", "Last", "LastOrDefault",
        ];

    [Fact]
    public void NoEmitterBranchIsLeftWithoutACorpusEntry()
    {
        Assert.True(Coverage.Required().Count > 0);
        Assert.True(Coverage.Uncovered([]).Count == 0, "uncovered: " + string.Join("; ", Coverage.Uncovered([])));
    }

    [Fact]
    public void TheRequiredBranchesNameBothToListPathsAndEveryTerminalOverEverySourceSize()
    {
        var required = Coverage.Required();

        Assert.Contains(required, branch => branch.Contains(".ToList sized over ", StringComparison.Ordinal));
        Assert.Contains(required, branch => branch.Contains(".ToList buffered over ", StringComparison.Ordinal));
        foreach (var terminal in Terminals)
        {
            foreach (var source in new[] { "Empty", "One", "Many" })
            {
                Assert.Contains(required, branch => branch.Contains("." + terminal + " ", StringComparison.Ordinal)
                    && branch.EndsWith(" over " + source, StringComparison.Ordinal));
            }
        }
    }

    [Theory]
    [InlineData("Array")]
    [InlineData("List")]
    public void TheRequiredBranchesNameEveryStateAndTheNullBranchesOfEachRoot(string root)
    {
        var required = Coverage.Required();

        Assert.Contains(required, branch => branch.StartsWith(root + "Where.Count fused over Many",
            StringComparison.Ordinal));
        Assert.Contains(required, branch => branch.StartsWith(root + "Select.Sum fused over One",
            StringComparison.Ordinal));
        Assert.Contains(required, branch => branch.StartsWith(root + "Select.ToList sized over Empty",
            StringComparison.Ordinal));
        Assert.Contains(required, branch => branch.StartsWith(root + "WhereSelect.ToList buffered over Many",
            StringComparison.Ordinal));
        Assert.Contains(required, branch => branch == "null source before the first Select of the " + root + " root");
        Assert.Contains(required, branch => branch
            == "null argument of Where at the first stage of the " + root + " root");
        Assert.Contains(required, branch => branch
            == "null argument of Select at a later stage of the " + root + " root");
    }

    [Theory]
    [InlineData("nullSource", "null source before the first Where of the List root")]
    [InlineData("nullPredicate", "null argument of Where at the first stage of the List root")]
    [InlineData("nullSelector", "null argument of Select at a later stage of the List root")]
    [InlineData("nullTerminal", "ListWhere.CountPredicate with a null predicate")]
    public void DroppingACorpusEntryUncoversTheListBranchesOnlyItReaches(string entry, string branch)
    {
        Assert.Contains(branch, Coverage.Uncovered([entry]));
    }

    [Theory]
    [InlineData("n0", " over Empty")]
    [InlineData("n1", " over One")]
    [InlineData("nullSource", "null source before the first")]
    [InlineData("nullPredicate", "null argument of Where at the first stage")]
    [InlineData("nullSelector", "null argument of Select at a later stage")]
    [InlineData("nullTerminal", "null predicate of CountPredicate at link 2")]
    public void DroppingACorpusEntryUncoversTheBranchesOnlyItReaches(string entry, string branch)
    {
        var uncovered = Coverage.Uncovered([entry]);

        Assert.Contains(uncovered, text => text.Contains(branch, StringComparison.Ordinal));
        Assert.True(uncovered.Count < Coverage.Required().Count);
    }

    [Fact]
    public void BothEntriesOfManyElementsMustGoBeforeTheManyBranchesAreUncovered()
    {
        Assert.DoesNotContain(Coverage.Uncovered(["n2"]),
            text => text.EndsWith(" over Many", StringComparison.Ordinal));
        Assert.Contains(Coverage.Uncovered(["n2", "n5"]),
            text => text.EndsWith(" over Many", StringComparison.Ordinal));
    }
}
