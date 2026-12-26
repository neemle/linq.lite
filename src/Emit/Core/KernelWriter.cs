using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The seam between a frame and the loops: each segment fills its barrier, and the last one the sink.
internal static class KernelWriter
{
    public static IEnumerable<CsStatement> Body(CorePlan plan, CoreRoles? roles = null) =>
        From(plan, 0, null, roles ?? CoreRoles.Registered);

    public static IEnumerable<CsTypeDeclaration> Helpers(CorePlan plan, CoreRoles? roles = null)
    {
        var given = roles ?? CoreRoles.Registered;
        var last = plan.Segments.Length - 1;
        var buffer = last == 0 ? null : Buffer(plan.Segments[last - 1], given);
        return CoreSinks.Of(plan.Sink.Kind).Helpers(new LoopDriver(plan.Segments[last], given, buffer));
    }

    private static ISource Buffer(PlanSegment segment, CoreRoles roles) =>
        roles.Barrier(segment.Barrier!.Operator).Buffer(segment.Barrier);

    private static IEnumerable<CsStatement> From(CorePlan plan, int at, ISource? source, CoreRoles roles)
    {
        var segment = plan.Segments[at];
        var driver = new LoopDriver(segment, roles, source);
        if (segment.Barrier is not { } node)
        {
            return CoreSinks.Of(plan.Sink.Kind).Write(plan.Sink, driver);
        }

        var barrier = roles.Barrier(node.Operator);
        CsStatement[] rest = [.. barrier.Collect(node, driver), .. From(plan, at + 1, barrier.Buffer(node), roles)];
        CsStatement[] released = [.. barrier.Release(node)];
        return
        [
            .. barrier.Open(node, driver),
            .. released.Length == 0 ? rest : [Cs.Try(Cs.Body(rest), null, Cs.Body(released))],
        ];
    }
}
