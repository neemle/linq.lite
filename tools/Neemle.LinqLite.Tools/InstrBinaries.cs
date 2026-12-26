using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class InstrBinaries
{
    public const string OffJit = "off-jit";
    public const string OnJit = "on-jit";
    public const string OffAot = "off-aot";
    public const string OnAot = "on-aot";

    public static readonly IReadOnlyList<string> Labels = [OffJit, OnJit, OffAot, OnAot];

    internal static readonly Dictionary<string, string> Untiered = new()
    {
        ["DOTNET_TieredCompilation"] = "0",
        ["DOTNET_TieredPGO"] = "0",
        ["DOTNET_ReadyToRun"] = "0",
    };

    public static IReadOnlyList<InstrBinary> FromArtifacts(string directory, string channel, string commit)
    {
        var verified = DemoVerifier.Verify(directory, channel, commit);
        return Labels.Select(label => Command(verified.First(v => v.Label == label))).ToList();
    }

    private static InstrBinary Command(VerifiedBinary binary)
    {
        return binary.Kind == DemoArtifacts.Aot
            ? new InstrBinary(binary.Label, [binary.Path], null)
            : new InstrBinary(binary.Label, ["dotnet", binary.Path], Untiered);
    }
}
