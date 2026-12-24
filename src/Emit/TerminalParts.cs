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
    public IEnumerable<CsStatement> Fused(ChainShape shape) =>
        Before.Concat(SegmentWalk.Over(shape, shape.Stages, false, Element, Straight)).Concat(After);
}
