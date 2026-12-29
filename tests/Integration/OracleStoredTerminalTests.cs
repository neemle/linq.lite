using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

// The eight bare chains the product takes without the unit table, pinned by name and count (LINQ-408).
[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleStoredTerminalTests
{
    [Theory]
    [InlineData("ToHashSet", 2)]
    [InlineData("ToDictionary", 4)]
    [InlineData("SequenceEqual", 2)]
    public void ABareSetDictionaryOrSequenceTerminalOverAnArrayOrAListIsExpectedIntercepted(string method, int chains)
    {
        var sites = OracleSet.Default.Families.SelectMany(selection => selection.Shapes)
            .Where(shape => shape.Operators.Count == 0 && shape.Root is RootKind.Array or RootKind.List)
            .SelectMany(shape => shape.Sites)
            .Where(site => site.Text == method)
            .ToList();

        Assert.Equal(chains, sites.Count);
        Assert.All(sites, site => Assert.True(site.Accepted, site.Root + " " + site.Text));
    }
}
