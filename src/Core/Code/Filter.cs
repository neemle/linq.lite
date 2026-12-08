// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Keeps the items for which the slot returns true (the items for which it returns false when <paramref name="Negate"/> is set, the filter of `All`); a dropped item takes the Next edge.</summary>
public sealed record Filter(SlotId Slot, bool Negate = false) : PipeStep;
