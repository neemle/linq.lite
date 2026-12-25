namespace LinqLite.Integration.Tests;

// One data situation: the array's length, the filters' answers bit by call, what is null and which call throws.
internal sealed record PlanSituation(
    int Size,
    ulong Verdicts = 0,
    int? Absent = null,
    int ThrowAt = -1,
    bool Disturbs = false);
