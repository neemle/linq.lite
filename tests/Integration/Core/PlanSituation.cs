using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// One data situation: the source and its length, the filters' answers bit by call, what is null and which call throws.
internal sealed record PlanSituation(
    int Size,
    ulong Verdicts = 0,
    int? Absent = null,
    int ThrowAt = -1,
    bool Disturbs = false)
{
    public SourceKind Source { get; init; } = SourceKind.Array;

    // What SequenceEqual is given: nothing, the source's length of elements or one fewer.
    public int Second { get; init; }
}
