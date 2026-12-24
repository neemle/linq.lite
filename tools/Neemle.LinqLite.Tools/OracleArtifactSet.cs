using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// Default: built with the System.Linq the package sets. Compact: built with UseSizeOptimizedLinq=true.
internal sealed record OracleArtifactSet(
    LoadedArtifact JitOn,
    LoadedArtifact AotOff,
    LoadedArtifact AotOn,
    LoadedArtifact CompactOff,
    LoadedArtifact CompactOn)
{
    public IReadOnlyList<LoadedArtifact> Default => [JitOn, AotOff, AotOn];

    public IReadOnlyList<LoadedArtifact> Compact => [CompactOff, CompactOn];

    public IReadOnlyList<LoadedArtifact> Aot => [AotOff, AotOn, CompactOff, CompactOn];

    public IReadOnlyList<LoadedArtifact> All => [.. Default, .. Compact];

    public static OracleArtifactSet Of(IReadOnlyList<LoadedArtifact> slots)
    {
        return new OracleArtifactSet(slots[0], slots[1], slots[2], slots[3], slots[4]);
    }
}
