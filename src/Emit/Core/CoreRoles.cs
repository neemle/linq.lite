using System;

namespace LinqLite.Emit.Core;

// Where a renderer finds the role of a link: the registered ones, or those a test of a seam gives.
internal sealed record CoreRoles(Func<OperatorKind, IStage> Stage, Func<OperatorKind, IBarrier> Barrier)
{
    public static CoreRoles Registered { get; } = new(CoreStages.Of, CoreBarriers.Of);
}
