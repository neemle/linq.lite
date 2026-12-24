using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record ShardRunPlan(
    string Executable,
    string Directory,
    string Label,
    IReadOnlyList<string> Ids,
    int Budget)
{
    // Ids of cases that each run in a process of their own, after the batches of Ids.
    public IReadOnlyList<string> Apart { get; init; } = [];
}
