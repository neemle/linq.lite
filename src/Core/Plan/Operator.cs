// The query plan of docs/design-stage-composition.md, 3.1: what the front reads from a call chain, and what a programmatic front builds, before any BCL rule is applied.
namespace Neemle.LinqLite.Core.Plan;

/// <summary>One operator of the chain: one record per BCL operator overload family.</summary>
public abstract record Operator;

/// <summary>`Where(predicate)` with a predicate that does not take the index.</summary>
public sealed record WhereOp(LambdaSlot Predicate) : Operator;

/// <summary>`Select(selector)` with a selector that does not take the index.</summary>
public sealed record SelectOp(LambdaSlot Selector) : Operator;

/// <summary>`Append(element)`: the element is a value of the call (its name is unique in the plan), added after the items of the sequence in front.</summary>
public sealed record AppendOp(ValueSlot Element) : Operator;

/// <summary>`Prepend(element)`: the element is a value of the call, added before the items of the sequence in front.</summary>
public sealed record PrependOp(ValueSlot Element) : Operator;

/// <summary>`DefaultIfEmpty()` (<paramref name="Default"/> is null: the default of the element type) or `DefaultIfEmpty(defaultValue)`: the value is a value of the call, the one item of the sequence when the one in front has none.</summary>
public sealed record DefaultIfEmptyOp(ValueSlot? Default) : Operator;
