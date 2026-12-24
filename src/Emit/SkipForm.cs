using System.Collections.Generic;

namespace LinqLite.Emit;

internal sealed record SkipForm(int Id, IReadOnlyList<int> Run, SkipEdge? Dead, SkipEdge? Live, ChainShape? Leaf);
