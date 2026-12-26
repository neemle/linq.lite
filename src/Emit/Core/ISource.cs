using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Each names the element CoreNames.Item; Indexed, for indexed access only, counts CoreNames.Index below the end.
internal interface ISource
{
    SourceKind Kind { get; }

    Capabilities Capabilities { get; }

    CsType Type(SourceNode node);

    CsExpression Length(CsExpression items);

    CsStatement Each(SourceNode node, CsExpression items, IReadOnlyList<CsStatement> body);

    CsStatement Indexed(SourceNode node, CsExpression items, CsExpression end, IReadOnlyList<CsStatement> body);
}
