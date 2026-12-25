using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The seam between a frame and the loops: a frame declares the kernel, this writes it. One segment until barriers.
internal static class KernelWriter
{
    public static IEnumerable<CsStatement> Body(CorePlan plan) =>
        CoreSinks.Of(plan.Sink.Kind).Write(plan.Sink, Driver(plan));

    public static IEnumerable<CsTypeDeclaration> Helpers(CorePlan plan) =>
        CoreSinks.Of(plan.Sink.Kind).Helpers(Driver(plan));

    private static LoopDriver Driver(CorePlan plan) => new(plan.Segments[plan.Segments.Length - 1]);
}
