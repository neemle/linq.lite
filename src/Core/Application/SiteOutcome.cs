// The result of compiling one site (docs/design-stage-composition.md, 2.3).
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Ports;

namespace Neemle.LinqLite.Core.Application;

/// <summary>What the core made of a plan: a program, a decline with a BCL reason, or a plan that is outside what the core does for a reason that is not about the BCL (an operator or a terminal that is not registered yet, a source that is nothing to fuse). Every outcome carries its evidence.</summary>
public abstract record SiteOutcome(SiteEvidence Evidence);

/// <summary>
/// A compiled site. <see cref="ElidedCaptures"/> is default for a program the ladders made, whose call passes the source, the values of the terminal, the plan's captures and its delegates; for a program an elision replaced it is the variables the call passes after the source and
/// nothing else (the vector elision takes the captured ints by value and has no lambda).
/// </summary>
public sealed record Compiled(Program Program, SiteEvidence Evidence, System.Collections.Immutable.ImmutableArray<string> ElidedCaptures = default) : SiteOutcome(Evidence)
{
    public bool IsElided => !ElidedCaptures.IsDefault;
}

public sealed record Declined(Reason Reason, SiteEvidence Evidence) : SiteOutcome(Evidence);

public sealed record OutOfScope(string Why, SiteEvidence Evidence) : SiteOutcome(Evidence);
