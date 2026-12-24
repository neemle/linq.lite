using System.Collections.Generic;

namespace LinqLite.Emit;

public static class RootTraits
{
    public static IReadOnlyList<RootKind> Collections { get; } = [RootKind.Array, RootKind.List];

    public static IReadOnlyList<RootKind> Generators { get; } = [RootKind.Range, RootKind.Repeat];

    public static bool Generated(RootKind root) => root is RootKind.Range or RootKind.Repeat;
}
