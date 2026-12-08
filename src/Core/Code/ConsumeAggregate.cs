// Part of the statement language of docs/design-stage-composition.md, 3.3.
namespace Neemle.LinqLite.Core.Code;

/// <summary>
/// `Aggregate` (Aggregate.cs): with a <paramref name="Seed"/> the result starts as the seed and each item is folded in; without one the first item is the result and no item is the exception of no elements. The function is called with the result and the item;
/// <paramref name="ResultSelector"/>, when there is one, is called once with the result after the last item.
/// </summary>
public sealed record ConsumeAggregate(SlotId Func, TypeRef Accumulator, TypeRef Result, Expr? Seed = null, SlotId? ResultSelector = null) : Consumer;
