// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>The id of a lambda slot, allocated by the front in plan order. Calls print as the slot's local function or delegate.</summary>
public readonly record struct SlotId(int Value);
