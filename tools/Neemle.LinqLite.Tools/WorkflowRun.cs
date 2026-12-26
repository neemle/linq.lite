using System;

namespace Neemle.LinqLite.Tools;

internal sealed record WorkflowRun(string Created, string Id, string Status, string Workflow, string Name)
{
    public DateTime Instant { get; init; }
}
