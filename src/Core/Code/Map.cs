// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>Replaces the item with the result of the slot.</summary>
public sealed record Map(SlotId Slot, TypeRef Output) : PipeStep;
