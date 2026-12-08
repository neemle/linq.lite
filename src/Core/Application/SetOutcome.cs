// The result of compiling the units of a plan set (docs/design-stage-composition.md, 2.6).
using System.Collections.Immutable;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Application;

/// <summary>A unit and what became of it.</summary>
public sealed record UnitOutcome(PlanUnit Unit, SiteOutcome Outcome);

/// <summary>The outcomes of the units in order, up to the first that was not compiled; <see cref="Compiled"/> is true when every unit was.</summary>
public sealed record SetOutcome(ImmutableArray<UnitOutcome> Units, bool Compiled)
{
    /// <summary>The outcome that declined the set, or null when every unit was compiled.</summary>
    public SiteOutcome? Failure => Compiled ? null : Units[^1].Outcome;
}
