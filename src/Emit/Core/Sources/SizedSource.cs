using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// A source walked by position to a count the frame passes beside the items, so it holds through the whole walk.
internal abstract class SizedSource : ReadSource
{
    public const string Size = "size";

    public override CsExpression Length(CsExpression items) => Cs.Id(Size);

    public override CsStatement Each(SourceNode node, CsExpression items, IReadOnlyList<CsStatement> body) =>
        Indexed(node, items, new LoopBounds(null, Length(items), false), body);
}
