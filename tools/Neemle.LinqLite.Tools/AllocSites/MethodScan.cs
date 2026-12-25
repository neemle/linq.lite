using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record MethodScan
{
    public List<LocalSite> Sites { get; } = [];

    public List<CallEdge> Edges { get; } = [];
}
