// The query plan of docs/design-stage-composition.md, 3.1: what the front reads from a call chain, and what a programmatic front builds, before any BCL rule is applied.
namespace Neemle.LinqLite.Core.Plan;

/// <summary>The terminal of the chain: the call that produces the answer.</summary>
public abstract record Terminal;

/// <summary>`Count()` or `Count(predicate)`.</summary>
public sealed record CountT(LambdaSlot? Predicate = null) : Terminal;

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

public sealed record ToArrayT : Terminal;

public sealed record ToListT : Terminal;
