using LinqLite.Emit;

namespace LinqLite.Generator;

internal sealed record PlannedChain(ChainPlan? Plan, ChainFailure? Failure = null);
