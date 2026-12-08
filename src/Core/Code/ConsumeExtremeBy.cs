// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// `MinBy` or `MaxBy` (Min.cs, Max.cs): the key of each item is selected once, in order, and the item with the smallest (largest) key is the result, the first of equal keys. A key type that accepts null skips the items with a null key (all null: the first item); no item
/// gives null for an element type that accepts null and the exception of no elements otherwise.
/// </summary>
public sealed record ConsumeExtremeBy(bool Max, SlotId KeySelector, TypeRef Key, TypeRef Element, bool KeyAcceptsNull, bool ElementAcceptsNull, Expr? Comparer = null) : Consumer;
