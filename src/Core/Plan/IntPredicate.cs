// The structured predicate fact of docs/design-stage-composition.md, 3.6: a small typed expression tree the Roslyn front hands to Core.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Plan;

/// <summary>
/// A predicate over an int element that is pure by construction: no call, no division, no checked arithmetic, no write, so it cannot throw, has no effect and gives the same value for an element however many lanes are computed together.
/// <see cref="Captures"/> are the names of the int locals and parameters it reads, each once, in first-use order; <see cref="IntCapture"/> refers to them by index.
/// </summary>
public sealed record IntPredicate(BoolExpr Body, ImmutableArray<string> Captures) : PredicateFact;
