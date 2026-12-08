// The structured predicate fact of docs/design-stage-composition.md, 3.6: a small typed expression tree the Roslyn front hands to Core.
namespace Neemle.LinqLite.Core.Plan;

/// <summary>The predicate has no fact (a call, a division, a non-int node, a ref capture, ...). Not a decline of the site: the site is compiled by the ordinary ladders.</summary>
public sealed record NotApplied(string Reason) : PredicateFact;
