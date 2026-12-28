// The System.Linq switch this run saw, on standard error: the oracle scripts keep it as a fact of the artifact.
using System;
using System.Runtime.CompilerServices;

namespace Oracle;

internal static class LinqSwitch
{
    [ModuleInitializer]
    internal static void Report()
    {
        const string name = "System.Linq.Enumerable.IsSizeOptimized";
        var compact = AppContext.TryGetSwitch(name, out var on) && on;
        Console.Error.WriteLine($"{name}={compact}");
    }
}
