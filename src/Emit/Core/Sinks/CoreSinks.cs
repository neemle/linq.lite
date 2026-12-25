using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The terminals the new core writes; a sink added here is admitted by the planner.
internal static class CoreSinks
{
    private static readonly Dictionary<TerminalKind, ISink> Known =
        new ISink[] { new CountSink(), new ToArraySink() }.ToDictionary(sink => sink.Kind);

    public static bool Has(TerminalKind kind) => Known.ContainsKey(kind);

    public static ISink Of(TerminalKind kind) => Known[kind];
}
