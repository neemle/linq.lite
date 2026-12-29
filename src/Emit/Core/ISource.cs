using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Each names the element CoreNames.Item; Indexed and Read, for indexed access only, count CoreNames.Index.
internal interface ISource
{
    SourceKind Kind { get; }

    Capabilities Capabilities { get; }

    CsType Type(SourceNode node);

    CsExpression Length(CsExpression items);

    CsStatement Each(SourceNode node, CsExpression items, IReadOnlyList<CsStatement> body);

    CsStatement Indexed(SourceNode node, CsExpression items, LoopBounds bounds, IReadOnlyList<CsStatement> body);

    CsExpression Read(CsExpression items, CsExpression index);
}
