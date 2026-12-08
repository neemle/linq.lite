// The decline of docs/design-stage-composition.md, 2.3.
namespace Neemle.LinqLite.Core.Application;

/// <summary>A BCL file and member: where the behaviour that cannot be reproduced is written. A decline without one does not type-check, which makes "fallback only with a source-grounded reason" a compile-time property.</summary>
public sealed record BclRef(string File, string Member)
{
    public override string ToString() => File + " " + Member;
}

/// <summary>Why a site is declined: the BCL reference and the reason in words.</summary>
public sealed record Reason(BclRef Source, string Why);
