using System.Collections.Generic;

namespace LinqLite.Emit;

internal sealed record PartSpec(
    ChainPlan Plan,
    IReadOnlyList<string> Signatures,
    int First,
    ChainShape? Upstream,
    bool Pulled,
    ChainShape? Prefix = null);
