using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A terminal in parts: before the walk, for each element and after it.
internal sealed record TerminalParts(
    CsStatement[] Before,
    Func<string, CsStatement[]> Element,
    CsStatement[] After,
    Func<string, CsStatement[]>? Straight = null)
{
    public IReadOnlyList<ElementPhase> Phases { get; init; } = [];

    public IEnumerable<CsStatement> Fused(
        ChainShape shape,
        bool discardLast = false,
        Func<int, CsStatement?>? whole = null) => Before
        .Concat(SegmentWalk.Over(shape, shape.Stages, discardLast, Element, Straight, whole)).Concat(After);
}
