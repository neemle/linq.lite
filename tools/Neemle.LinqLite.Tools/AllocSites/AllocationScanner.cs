using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class AllocationScanner
{
    // The sites of each method of one type, for code that is itself in the scanned namespace.
    public static IReadOnlyDictionary<string, ImmutableArray<FoundSite>> ScanMethods(
        ImmutableArray<byte> bytes,
        string space,
        string type)
    {
        using var image = new IlImage(bytes);
        var traversal = new CallTraversal(new ImageAnalysis(image, space));
        return image.Types.Values
            .Single(candidate => candidate.Name == type
                || candidate.Name.EndsWith("." + type, StringComparison.Ordinal))
            .Methods.ToDictionary(method => image.Methods[method].Name, method => traversal.Walk([method]));
    }

    // One scan per entry, in the order given: the sites of the generated code its method calls.
    public static ImmutableArray<ChainScan> ScanChains(
        ImmutableArray<byte> bytes,
        string space,
        IReadOnlyList<ChainEntry> entries)
    {
        using var image = new IlImage(bytes);
        var analysis = new ImageAnalysis(image, space);
        var callers = new CallerCode(image, analysis, entries);
        var traversal = new CallTraversal(analysis);
        return [.. entries.Select(entry => Scan(callers, traversal, entry))];
    }

    private static ChainScan Scan(CallerCode callers, CallTraversal traversal, ChainEntry entry)
    {
        if (callers.Find(entry) is not { } method)
        {
            return new ChainScan(false, false, []);
        }

        var called = callers.Generated(method);
        return new ChainScan(true, called.Count > 0, traversal.Walk(called));
    }
}
