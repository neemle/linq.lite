using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// Which code a row runs when its stack is read. The runtime reads a DOTNET_ number as hexadecimal.
internal sealed record StackState(string Name, int WarmCalls, IReadOnlyDictionary<string, string>? Variables)
{
    private const string Delay = "DOTNET_TC_CallCountingDelayMs";

    private const string Tiered = "DOTNET_TieredCompilation";

    private static readonly StackState[] Jit =
    [
        new("first tier", 0, new Dictionary<string, string> { [Delay] = "EA60" }),
        new("after warm-up", 1000, new Dictionary<string, string> { [Delay] = "0" }),
        new("untiered", 0, new Dictionary<string, string> { [Tiered] = "0" }),
    ];

    private static readonly StackState[] NativeAot = [new("NativeAOT", 0, null)];

    public static IReadOnlyList<StackState> Of(string binary)
    {
        return IsAssembly(binary) ? Jit : NativeAot;
    }

    public static IReadOnlyList<string> Command(string binary)
    {
        return IsAssembly(binary) ? ["dotnet", binary] : [binary];
    }

    public static bool IsAssembly(string binary)
    {
        return binary.EndsWith(".dll", StringComparison.Ordinal);
    }
}
