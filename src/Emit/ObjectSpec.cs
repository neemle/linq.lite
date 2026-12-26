using System.Collections.Generic;

namespace LinqLite.Emit;

internal sealed record ObjectSpec(
    string ClassName,
    IReadOnlyList<string> Parameters,
    IReadOnlyList<string>? Signatures,
    bool PerSite,
    int Stages,
    IReadOnlyList<string>? Implemented,
    bool Stepped = false);
