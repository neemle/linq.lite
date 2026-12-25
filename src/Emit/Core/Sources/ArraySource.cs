using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

internal sealed class ArraySource : ISource
{
    public SourceKind Kind => SourceKind.Array;

    public Capabilities Capabilities => new(CountCost.Free, AccessKind.Indexed, ElementOrder.Source);

    public CsType Type(SourceNode node) => TypeSpelling.ArrayOf(TypeText.Parse(node.Element));

    public CsExpression Length(CsExpression items) => items.Member("Length");

    // The foreach System.Linq writes over an array: no index in the source and no bounds test of its own.
    public CsStatement Each(SourceNode node, CsExpression items, IReadOnlyList<CsStatement> body) =>
        TypeSpelling.ForEach(TypeText.Parse(node.Element), CoreNames.Item, items, Cs.Body([.. body]));

    public CsStatement Indexed(
        SourceNode node,
        CsExpression items,
        CsExpression end,
        IReadOnlyList<CsStatement> body)
    {
        var index = Cs.Id(CoreNames.Index);
        var read = Cs.Local(TypeText.Parse(node.Element), CoreNames.Item, NodeFactory.Index(items, index));
        return Cs.For(
            NodeFactory.Counter(CoreNames.Index, Cs.Literal(0)),
            Cs.Binary(CsOperator.LessThan, index, end),
            new Values<CsExpression>([Arithmetic.Next(index)]),
            Cs.Body([read, .. body]));
    }
}
