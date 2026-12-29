using LinqLite.Emit;

namespace LinqLite.Generator;

internal sealed record PlanDocument(string Hint, EquatableArray<ChainPlan> Sites);
