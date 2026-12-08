// The plan set of docs/design-stage-composition.md, 2.6 and 2.3.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Plan;

/// <summary>One argument of the call of a helper, in parameter order: an expression as the consumer wrote it, or the call of the helper of an earlier unit (a terminal nested in the chain, 2.6), which is known once that unit is compiled.</summary>
public abstract record CallArgument;

public sealed record TextArgument(string Text) : CallArgument;

public sealed record UnitResultArgument(SiteId Unit) : CallArgument;

/// <summary>A plan with the arguments of its call site. The arguments are the front's: the source, the values of the terminal, the captured variables, then the lambdas that are passed as delegates.</summary>
public sealed record PlanUnit(SiteId Site, QueryPlan Plan, ImmutableArray<CallArgument> Arguments);

/// <summary>The units of one site, inner first: a terminal nested in another query (2.6) is a unit of its own with `SiteId.Nested`, and the unit that uses its result passes it as <see cref="UnitResultArgument"/>.</summary>
public sealed record PlanSet(ImmutableArray<PlanUnit> Units)
{
    public PlanUnit Outer => Units[^1];
}

/// <summary>What the front made of a site: a plan set, or the reason the front itself cannot model it (an expression tree, a type the helper cannot name, an operator that has no plan record yet). A BCL reason is the rules' business.</summary>
public abstract record PlanOutcome;

public sealed record PlanRead(PlanSet Set) : PlanOutcome;

public sealed record PlanOutOfScope(string Why) : PlanOutcome;
