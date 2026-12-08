// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// ToDictionary of ToCollection.cs: `d.Add(keySelector(item), elementSelector(item))` (the item itself without an element selector) into a dictionary of the capacity the call knows, <paramref name="Capacity"/> (null: none), with the empty
/// answer `new Dictionary(comparer)` when <paramref name="EmptyCount"/> (the count the BCL reads without enumerating, or null) is zero; with <paramref name="CountMayBeAbsent"/> a negative count means that the BCL has none (no capacity, no empty answer).
/// </summary>
public sealed record ConsumeToDictionary(SlotId KeySelector, SlotId? ElementSelector, TypeRef Key, TypeRef Value, Expr? Comparer, Expr? EmptyCount, bool CountMayBeAbsent = false) : Consumer;
