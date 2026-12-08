// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>A lambda slot as a value, for the check of a delegate slot at the position the BCL checks it. A call is a <see cref="CallSlot"/>.</summary>
public sealed record SlotRef(SlotId Slot) : Expr;
