// The result of compiling one site (docs/design-stage-composition.md, 2.3).
using Neemle.LinqLite.Core.Code;
using Neemle.LinqLite.Core.Ports;

namespace Neemle.LinqLite.Core.Application;

/// <summary>What the core made of a plan: a program, a decline with a BCL reason, or a plan that is outside what the core does for a reason that is not about the BCL (an operator or a terminal that is not registered yet, a source that is nothing to fuse). Every outcome carries its evidence.</summary>
public abstract record SiteOutcome(SiteEvidence Evidence);

public sealed record Compiled(Program Program, SiteEvidence Evidence) : SiteOutcome(Evidence);

public sealed record Declined(Reason Reason, SiteEvidence Evidence) : SiteOutcome(Evidence);

public sealed record OutOfScope(string Why, SiteEvidence Evidence) : SiteOutcome(Evidence);
