// The structured predicate fact of docs/design-stage-composition.md, 3.6: a small typed expression tree the Roslyn front hands to Core.
namespace Neemle.LinqLite.Core.Plan;

/// <summary>What the front knows about a predicate lambda: an <see cref="IntPredicate"/> when it is plain int arithmetic and comparison, or <see cref="NotApplied"/> with the reason in the front's own words.</summary>
public abstract record PredicateFact;
