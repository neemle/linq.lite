using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The roots the new core reads; a source added here is admitted by the planner.
internal static class CoreSources
{
    private static readonly Dictionary<SourceKind, ISource> Known =
        new ISource[] { new ArraySource() }.ToDictionary(source => source.Kind);

    public static bool Has(SourceKind kind) => Known.ContainsKey(kind);

    public static ISource Of(SourceKind kind) => Known[kind];
}
