namespace LinqLite.Integration.Tests;

// How one chain of a batch differs from System.Linq: the build, what a run shows or the bytes it allocates.
internal sealed record RandomChainFailure(int Index, RandomChainFailureKind Kind, string Detail);
