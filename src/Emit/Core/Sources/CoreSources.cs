using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

internal static class CoreSources
{
    private static readonly Dictionary<SourceKind, ISource> Known =
        new ISource[] { new ArraySource() }.ToDictionary(source => source.Kind);

    public static bool Has(SourceKind kind) => Known.ContainsKey(kind);

    public static ISource Of(SourceKind kind) => Known[kind];
}
