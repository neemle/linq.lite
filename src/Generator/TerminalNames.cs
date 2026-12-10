using System;
using System.Collections.Generic;
using System.Linq;
using LinqLite.Emit;

namespace LinqLite.Generator;

internal static class TerminalNames
{
    private static readonly Dictionary<string, TerminalKind> Kinds =
        Enum.GetValues<TerminalKind>().ToDictionary(kind => kind.ToString(), StringComparer.Ordinal);

    public static bool TryGet(string name, out TerminalKind kind) => Kinds.TryGetValue(name, out kind);
}
