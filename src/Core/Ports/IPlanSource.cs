// The plan port of docs/design-stage-composition.md, 2.3.
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Core.Ports;

/// <summary>The port the core reads plans through: the Roslyn front, the programmatic <see cref="PlanBuilder"/> of an embedding generator, or an in-memory source in a test.</summary>
public interface IPlanSource
{
    PlanOutcome Read(SiteId site);
}
