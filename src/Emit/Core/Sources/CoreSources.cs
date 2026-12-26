using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The sources a loop reads and, of those, the roots the planner admits; a frame may hand a loop another view of one.
internal static class CoreSources
{
    private static readonly Dictionary<SourceKind, ISource> Known =
        new ISource[]
        {
            new ArraySource(), new ListSource(), new IndexedSource(), new RangeSource(), new RepeatSource(),
            new CollectionSource(), new EnumerableSource(),
        }.ToDictionary(source => source.Kind);

    private static readonly HashSet<SourceKind> Roots =
        [SourceKind.Array, SourceKind.List, SourceKind.Range, SourceKind.Repeat];

    public static bool Has(SourceKind kind) => Roots.Contains(kind);

    public static ISource Of(SourceKind kind) => Known[kind];
}
