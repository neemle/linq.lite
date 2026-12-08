# Limitations

What stays on the .NET operators (the original `System.Linq` call is kept, the site is reported `Fallback` with a reason) or differs from them on purpose. The exact list of sites and reasons is generated, not kept here: every CI run publishes `corpus-status.md` and `spec-conformance.md` (see `docs/ci.md`) and every build writes `report.json` with one record per site (`status`, `reason`, `lambdas`). A fallback is never a wrong result: the corpus compares every site with System.Linq on values, order of calls, exceptions and allocation.

## Concrete type of an escaping deferred query (section 15.2 deviation, accepted)

The concrete type of a deferred query that escapes a method is not guaranteed to match the internal .NET iterator type; interfaces and behaviour are the same.

A query that is consumed inside the method that builds it is compiled to a loop. A deferred query that is returned, stored or passed on is still an `IEnumerable<T>` (or `IOrderedEnumerable<T>`, `IQueryable<T>` and so on) with the same elements, laziness, exceptions and ordering as the plain System.Linq result, but `GetType()` of the object, and any cast to an internal BCL iterator type (which is not public API), may differ.

Status: the deviation from section 15.2 of the specification was accepted by the user (decision 6ed36013, recorded on LINQ-21); the bounds B1 to B4 of that decision stay in force. No code change belongs to this record.

## Designed fallbacks

These stay on the BCL because the observable behaviour cannot be reproduced by generated code, or the result is owned by user code.

- **Results that hand BCL objects to user code.** `ToLookup` returns the lookup and its groups belong to the caller. A group object a lambda receives is the generated grouping, not the BCL's type, so a lambda is compiled only when it cannot keep, return or inspect the group beyond the uses the planner proves safe (`Key`, enumeration by a known consumer). Anything else, including a LINQ call on the group inside a lambda whose chain the planner cannot place, keeps the call.
- **Counts the BCL answers from the runtime type.** A deferred chain held in an `IEnumerable<T>` variable, or a value whose static type hides the iterator, can be answered by the BCL from a cheap count (`GetCount`, `TryGetNonEnumeratedCount`) without running a selector. Where the planner cannot see the runtime iterator, it keeps the call (`Count`, `Any`, `ElementAt` and `Last` over such chains).
- **Sources with their own enumeration contract.** A type whose public `GetEnumerator` is not its `IEnumerable<T>` implementation, a non-generic `IEnumerable` behind `Cast` or `OfType` in shapes the BCL treats specially, and a user collection whose `Count`, `CopyTo` or indexer is observable are compiled only in the shapes a corpus row proves equal.
- **Bare numeric terminals.** `Sum`, `Min`, `Max` and `Average` with nothing in front of them to fuse are already one vectorized loop in the BCL; a generated loop would be slower. Under Strict such a call is an `LL9002` error, as every LINQ call left in user code is.
- **Other query families.** Async enumerables, PLINQ links, and `IQueryable` over an unknown provider (Strict fails for these, Soft keeps them). `Shuffle` keeps its BCL randomness: only the shapes whose result does not depend on the random order are compiled.
- **Lambdas that cannot move.** A lambda is inlined into the generated helper only when that cannot change what it computes. It keeps the delegate when it captures a variable that is written or aliased (`ref`, `in`, address taken), uses caller-info or constant locals whose type the move would change, sits under `#pragma warning disable`, in an obsolete member, or in a primary constructor parameter's scope that other members can write. The site is still compiled; the `lambdas` field of the report says `delegate` or `partial`.

## Shapes not yet composed

Some chains of heads (joins, GroupBy, orderings, SelectMany) with some terminals or stages in front or behind are still planned as special cases and decline the rest with a reason that names the shape (for example "compiled only as the first stage"). They are not designed fallbacks; they are the backlog of the planner and the reason text says which shape. The planner is being reworked so that every stage answers count, first, last, element, array and list itself and terminals are composed from the chain (LINQ-100); this section shrinks as that lands, and the generated status report is the live list.

## Unsupported surroundings

LINQ added by an IL weaver that runs after the audit, reflection or dynamic invocation of LINQ, and external DLLs are outside the audit (FR-013). LINQ-like APIs that are not `System.Linq` (`ImmutableArrayExtensions`, `DataTableExtensions`, XML LINQ, `MemoryExtensions`, third-party libraries) are not rewritten; see `docs/msbuild-integration.md`. Inlined lambda bodies have no `#line` mapping.
