using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record ShardRunPlan(
    string Executable,
    string Directory,
    string Label,
    IReadOnlyList<string> Ids,
    int Budget);
