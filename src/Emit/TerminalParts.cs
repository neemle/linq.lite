using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A terminal in parts: before the walk, for each element and after it.
internal sealed record TerminalParts(
    CsStatement[] Before,
    Func<string, CsStatement[]> Element,
    CsStatement[] After)
{
    public IEnumerable<CsStatement> Fused(
        ChainShape shape,
        bool discardLast = false,
        Func<int, CsStatement?>? whole = null)
    {
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, discardLast, body);
        body.AddRange(Element(current));
        return Before.Concat(FusedLoop.Over(shape, body, whole)).Concat(After);
    }
}
