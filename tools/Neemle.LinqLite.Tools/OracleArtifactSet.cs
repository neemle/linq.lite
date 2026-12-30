using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record OracleArtifactSet(LoadedArtifact JitOn, LoadedArtifact AotOff, LoadedArtifact AotOn)
{
    public IReadOnlyList<LoadedArtifact> Aot => [AotOff, AotOn];

    public IReadOnlyList<LoadedArtifact> All => [JitOn, AotOff, AotOn];

    public static OracleArtifactSet Of(IReadOnlyList<LoadedArtifact> slots)
    {
        return new OracleArtifactSet(slots[0], slots[1], slots[2]);
    }
}
