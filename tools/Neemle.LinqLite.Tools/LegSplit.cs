using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class LegSplit
{
    public static IReadOnlyList<string> Names(IReadOnlyList<string> expected, ShardSpec leg)
    {
        return expected.Where((_, position) => position % leg.Count == leg.Index).ToList();
    }
}
