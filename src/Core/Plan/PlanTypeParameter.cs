// The query plan of docs/design-stage-composition.md, 3.1: what the front reads from a call chain, and what a programmatic front builds, before any BCL rule is applied.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Plan;

/// <summary>A type parameter of the enclosing method that the helper repeats (8.1): its name and its constraints as the front spells them (`notnull`, `class`, `struct`, `new()`, a type).</summary>
public sealed record PlanTypeParameter(string Name, ImmutableArray<string> Constraints);
