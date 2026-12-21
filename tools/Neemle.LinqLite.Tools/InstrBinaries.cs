using System.Collections.Generic;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal static class InstrBinaries
{
    public const string OffJit = "off-jit";
    public const string OnJit = "on-jit";
    public const string OffAot = "off-aot";
    public const string OnAot = "on-aot";

    public static readonly IReadOnlyList<string> Labels = [OffJit, OnJit, OffAot, OnAot];

    private static readonly Dictionary<string, string> Untiered = new()
    {
        ["DOTNET_TieredCompilation"] = "0",
        ["DOTNET_TieredPGO"] = "0",
    };

    public static IReadOnlyList<InstrBinary> Build(string root, string sdk, string work)
    {
        var aot = Path.Combine(work, "aot");
        Script(root, "demo-aot.sh", [sdk, "both", "instr"], new Dictionary<string, string> { ["DEMO_OUT"] = aot });
        foreach (var mode in new[] { "off", "on" })
        {
            var enabled = mode == "on" ? "true" : "false";
            var output = Path.Combine(work, $"jit-{mode}");
            Script(root, "consumer.sh", ["samples/Demo", "Demo", $"jit-{mode}", enabled, output], null);
        }

        return
        [
            Jit("off", work),
            Jit("on", work),
            new InstrBinary(OffAot, [Path.Combine(aot, "off", "Demo")], null),
            new InstrBinary(OnAot, [Path.Combine(aot, "on", "Demo")], null),
        ];
    }

    private static InstrBinary Jit(string mode, string work)
    {
        var dll = Path.Combine(work, $"jit-{mode}", "bin", "Demo.dll");
        return new InstrBinary($"{mode}-jit", ["dotnet", dll], Untiered);
    }

    private static void Script(string root, string name, string[] arguments, Dictionary<string, string>? variables)
    {
        var code = ProcessRunner.Inherit(Path.Combine(root, "scripts", name), arguments, variables);
        if (code != 0)
        {
            throw new ToolFailure($"scripts/{name} exited {code}");
        }
    }
}
