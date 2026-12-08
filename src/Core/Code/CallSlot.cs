// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>A call of a lambda slot; the arguments are evaluated in order.</summary>
public sealed record CallSlot(SlotId Slot, System.Collections.Immutable.ImmutableArray<Expr> Arguments) : Expr;
