// The query plan of docs/design-stage-composition.md, 3.1: what the front reads from a call chain, and what a programmatic front builds, before any BCL rule is applied.
namespace Neemle.LinqLite.Core.Plan;

/// <summary>The facts of the call site that the rules need: whether the arithmetic is checked (the project, or an enclosing checked region) and the id of the site.</summary>
public sealed record PlanContext(SiteId Site, bool Checked = false);
