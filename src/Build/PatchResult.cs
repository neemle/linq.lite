using System.Collections.Generic;

namespace LinqLite.Build;

// The image after the step, whether any byte of it differs, and the outcome of each chain.
public sealed class PatchResult(byte[] image, bool changed, IReadOnlyList<ChainPatch> chains)
{
    public byte[] Image { get; } = image;

    public bool Changed { get; } = changed;

    public IReadOnlyList<ChainPatch> Chains { get; } = chains;
}
