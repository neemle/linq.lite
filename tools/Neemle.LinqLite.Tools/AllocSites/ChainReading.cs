using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed record ChainReading(ImmutableArray<ChainSite> Sites, ImmutableArray<string> Uncovered)
{
    public static ChainReading Of(ImmutableArray<byte> image, string space, IReadOnlyList<ListedChain> chains)
    {
        var scans = AllocationScanner.ScanChains(image, space, [.. chains.Select(chain => chain.Entry)]);
        var read = chains.Zip(scans).ToList();
        return new ChainReading(
            [.. read.SelectMany(pair => pair.Second.Sites.Select(site => Placed(pair.First, site)))],
            [.. read.Select(pair => Gap(pair.First, pair.Second)).OfType<string>()]);
    }

    private static ChainSite Placed(ListedChain chain, FoundSite site) => new(chain.Label, chain.Cell, site);

    private static string? Gap(ListedChain chain, ChainScan scan)
    {
        var named = chain.Label + " (" + chain.Entry.Class + "." + chain.Entry.Method + ", " + chain.Cell.Text + ")";
        if (!scan.Found)
        {
            return "the image has no single method for " + named;
        }

        return (chain.Accepted, scan.Entered) switch
        {
            (true, false) => "listed as intercepted but calls no generated code: " + named,
            (false, true) => "listed as refused but calls generated code: " + named,
            _ => null,
        };
    }
}
