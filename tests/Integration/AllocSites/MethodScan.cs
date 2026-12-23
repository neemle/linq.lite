namespace LinqLite.Integration;

public sealed record MethodScan
{
    public List<LocalSite> Sites { get; } = [];

    public List<CallEdge> Edges { get; } = [];

    public SortedSet<string> Unknown { get; } = new(StringComparer.Ordinal);
}
