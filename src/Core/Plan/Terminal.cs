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

public sealed record ToArrayT : Terminal;

public sealed record ToListT : Terminal;
