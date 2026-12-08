// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Keeps the items for which the slot returns true; a dropped item takes the Next edge.</summary>
public sealed record Filter(SlotId Slot) : PipeStep;
