using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The switch between the two emitters: a plan goes here only if the old one takes it and every role of it exists.
internal static class CoreEmitter
{
    public static bool Renders(IReadOnlyList<ChainPlan> sites) =>
        sites.Count == 1 && CorePlanner.Of(sites[0]) is not null && Emitter.Check(sites[0]).Accepted;

    public static CsDocument Emit(ChainPlan site, string scope) => ClosedFrame.Document(CorePlanner.Of(site)!, scope);
}
