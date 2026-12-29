namespace LinqLite.Integration.Tests;

// What a batch of chains gave: the chains that differ and how many calls the generator took over.
internal sealed record RandomChainOutcome(IReadOnlyList<RandomChainFailure> Failures, int Intercepted);
