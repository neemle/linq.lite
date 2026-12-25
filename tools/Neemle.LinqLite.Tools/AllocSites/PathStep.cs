namespace Neemle.LinqLite.Tools;

internal sealed record PathStep(int Method, PathFacts Facts, PathStep? Caller, CallEdge? Reached);
