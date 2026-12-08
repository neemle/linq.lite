// The query plan of docs/design-stage-composition.md, 3.1: what the front reads from a call chain, and what a programmatic front builds, before any BCL rule is applied.
namespace Neemle.LinqLite.Core.Plan;

/// <summary>The terminal of the chain: the call that produces the answer.</summary>
public abstract record Terminal;

/// <summary>`Count()` or `Count(predicate)`.</summary>
public sealed record CountT(LambdaSlot? Predicate = null, bool Long = false) : Terminal;

/// <summary>`Any()` or `Any(predicate)`.</summary>
public sealed record AnyT(LambdaSlot? Predicate = null) : Terminal;

/// <summary>`First`, `FirstOrDefault`, with or without a predicate.</summary>
public sealed record AllT(LambdaSlot Predicate) : Terminal;

public sealed record FirstT(bool OrDefault, LambdaSlot? Predicate = null) : Terminal;

/// <summary>`Last`, `LastOrDefault`, with or without a predicate.</summary>
public sealed record LastT(bool OrDefault, LambdaSlot? Predicate = null) : Terminal;

/// <summary>`ElementAt(int)` and `ElementAtOrDefault(int)`.</summary>
public sealed record ElementAtT(ValueSlot Index, bool OrDefault) : Terminal;

/// <summary>`Contains(value)` without a comparer.</summary>
public sealed record ContainsT(ValueSlot Value) : Terminal;

/// <summary>
/// `Sum`, `Average`, `Min` and `Max` over the numeric type <see cref="Kind"/> (int, long, float, double or decimal, not nullable): over the elements of the chain, or over the values of <see cref="Selector"/> (a `Func&lt;TSource, Kind&gt;`). The plain forms are the
/// overloads over `IEnumerable&lt;Kind&gt;`, the others the overloads with a selector (Sum.cs, Average.cs, Min.cs, Max.cs, MaxMin.cs).
/// </summary>
public abstract record NumericT(string Kind, LambdaSlot? Selector, bool Nullable) : Terminal;

public sealed record SumT(string Kind, LambdaSlot? Selector = null, bool Nullable = false) : NumericT(Kind, Selector, Nullable);

public sealed record AverageT(string Kind, LambdaSlot? Selector = null, bool Nullable = false) : NumericT(Kind, Selector, Nullable);

public sealed record MinT(string Kind, LambdaSlot? Selector = null, bool Nullable = false) : NumericT(Kind, Selector, Nullable);

public sealed record MaxT(string Kind, LambdaSlot? Selector = null, bool Nullable = false) : NumericT(Kind, Selector, Nullable);

/// <summary>`Single` and `SingleOrDefault` (Single.cs): of the chain, or of the items the predicate accepts; <see cref="Default"/> is the `defaultValue` of the overloads that take one (a value of the call).</summary>
public sealed record SingleT(bool OrDefault, LambdaSlot? Predicate = null, ValueSlot? Default = null) : Terminal;

/// <summary>
/// `Min` or `Max` of a type the numeric overloads do not cover (Min.cs, Max.cs): `Min&lt;TSource&gt;(source)`, `Min&lt;TSource&gt;(source, comparer)` and `Min&lt;TSource, TResult&gt;(source, selector)` compare with the comparer (a value of the call) or `Comparer&lt;T&gt;.Default`.
/// <see cref="Type"/> is the type compared (the element, or the result of the selector) and <see cref="AcceptsNull"/> is `default(T) is null` (a reference type or a nullable value type), which the BCL decides at JIT time and the front tells here.
/// </summary>
public sealed record ExtremeT(bool Max, ElementType Type, bool AcceptsNull, LambdaSlot? Selector = null, ValueSlot? Comparer = null) : Terminal;

/// <summary>`MinBy` or `MaxBy` (Min.cs, Max.cs): the element with the smallest (largest) key; <see cref="KeyAcceptsNull"/> and <see cref="ElementAcceptsNull"/> are `default(TKey) is null` and `default(TSource) is null`.</summary>
public sealed record ExtremeByT(bool Max, ElementType Key, bool KeyAcceptsNull, bool ElementAcceptsNull, LambdaSlot KeySelector, ValueSlot? Comparer = null) : Terminal;

/// <summary>`Aggregate` (Aggregate.cs): the function of two items alone, or with the seed (a value of the call), and a result selector. <see cref="Func"/> has the second input, the item.</summary>
public sealed record AggregateT(LambdaSlot Func, ValueSlot? Seed = null, LambdaSlot? ResultSelector = null) : Terminal;

public sealed record ToArrayT : Terminal;

public sealed record ToListT : Terminal;

/// <summary>`ToHashSet()` and `ToHashSet(comparer)`.</summary>
public sealed record ToHashSetT(ValueSlot? Comparer = null) : Terminal;

/// <summary>`ToDictionary(keySelector[, comparer])` and `ToDictionary(keySelector, elementSelector[, comparer])` (the pair forms are the Dictionary constructor and have no plan record).</summary>
public sealed record ToDictionaryT(ElementType Key, ElementType Value, LambdaSlot KeySelector, LambdaSlot? ElementSelector = null, ValueSlot? Comparer = null) : Terminal;

/// <summary>`SequenceEqual(second[, comparer])`: the second sequence is a value of the call, as is the comparer.</summary>
public sealed record SequenceEqualT(ValueSlot Second, ValueSlot? Comparer = null) : Terminal;
