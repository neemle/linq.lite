using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// What every source shares: a foreach over the items, and a read of positions in turn or from the last back.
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
        LoopBounds bounds,
        IReadOnlyList<CsStatement> body)
    {
        var index = Cs.Id(CoreNames.Index);
        var read = Cs.Local(TypeText.Parse(node.Element), CoreNames.Item, Read(items, index));
        var first = bounds.Start ?? Cs.Literal(0);
        var last = Arithmetic.Difference(bounds.End, Cs.Literal(1));
        var more = bounds.FromEnd
            ? Cs.Binary(CsOperator.GreaterThanOrEqual, index, first)
            : Cs.Binary(CsOperator.LessThan, index, bounds.End);
        if (bounds.Live)
        {
            more = Cs.Binary(CsOperator.AndAlso, more, Cs.Binary(CsOperator.LessThan, index, Length(items)));
        }

        var step = bounds.FromEnd ? Arithmetic.Previous(index) : Arithmetic.Next(index);
        return Cs.For(
            NodeFactory.Counter(CoreNames.Index, bounds.FromEnd ? last : first),
            more,
            new Values<CsExpression>([step]),
            Cs.Body([read, .. body]));
    }

    public virtual CsExpression Read(CsExpression items, CsExpression index) => NodeFactory.Index(items, index);
}
