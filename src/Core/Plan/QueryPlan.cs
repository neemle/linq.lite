// The query plan of docs/design-stage-composition.md, 3.1: what the front reads from a call chain, and what a programmatic front builds, before any BCL rule is applied.
using System.Collections.Immutable;

namespace Neemle.LinqLite.Core.Plan;

/// <summary>
/// The typed call chain of one site: the context, the source, the operators in call order and the terminal, with the type parameters of the enclosing method that the helper repeats. The front (Roslyn, or <see cref="PlanBuilder"/>) fills it; the rules
/// read nothing else.
/// </summary>
public sealed record QueryPlan(PlanContext Context, Source Source, ImmutableArray<Operator> Operators, Terminal Terminal, ImmutableArray<PlanTypeParameter> TypeParameters = default, ImmutableArray<Capture> Captures = default)
{
    public ImmutableArray<PlanTypeParameter> TypeParameters { get; init; } = TypeParameters.IsDefault ? [] : TypeParameters;

    /// <summary>True when an operand expression of the site can be observed to run before a check of the calls in front of it: the helper is then emitted as stages, so that C# evaluates the operands where the BCL does.</summary>
    public bool Staged { get; init; }

    /// <summary>The variables the inlined lambdas read, in first-use order (2.4).</summary>
    public ImmutableArray<Capture> Captures { get; init; } = Captures.IsDefault ? [] : Captures;
}
