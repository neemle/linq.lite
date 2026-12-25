using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// A source length of the strict gate: the calls a measure counts and the calls before them.
internal sealed record StrictLength(int Length, int Calls, int Warmup)
{
    public static readonly IReadOnlyList<StrictLength> All =
    [
        new(0, 20000, 200), new(1, 20000, 200), new(8, 10000, 200), new(100, 2000, 200), new(10000, 100, 20),
    ];
}
