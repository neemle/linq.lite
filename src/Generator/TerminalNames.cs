using System;
using System.Collections.Generic;
using LinqLite.Emit;

namespace LinqLite.Generator;

internal static class TerminalNames
{
    private static readonly HashSet<string> Names = new(TerminalForms.Methods, StringComparer.Ordinal);

    public static bool TryGet(string name, out string method)
    {
        method = name;
        return Names.Contains(name);
    }
}
