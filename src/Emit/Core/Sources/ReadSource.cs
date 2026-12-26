using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// What every source shares: a foreach over the items, and a read of each position below an end.
internal abstract class ReadSource : ISource
{
    public abstract SourceKind Kind { get; }

    public abstract Capabilities Capabilities { get; }

    public abstract CsType Type(SourceNode node);

    public abstract CsExpression Length(CsExpression items);

    public virtual CsStatement Each(SourceNode node, CsExpression items, IReadOnlyList<CsStatement> body) =>
        TypeSpelling.ForEach(TypeText.Parse(node.Element), CoreNames.Item, items, Cs.Body([.. body]));

    public CsStatement Indexed(
        SourceNode node,
        CsExpression items,
        CsExpression end,
        IReadOnlyList<CsStatement> body)
    {
        var index = Cs.Id(CoreNames.Index);
        var read = Cs.Local(TypeText.Parse(node.Element), CoreNames.Item, Read(items, index));
        return Cs.For(
            NodeFactory.Counter(CoreNames.Index, Cs.Literal(0)),
            Cs.Binary(CsOperator.LessThan, index, end),
            new Values<CsExpression>([Arithmetic.Next(index)]),
            Cs.Body([read, .. body]));
    }

    protected virtual CsExpression Read(CsExpression items, CsExpression index) => NodeFactory.Index(items, index);
}
