using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A boxed array view is unboxed once and read as a span; an instance without an array throws where it is enumerated.
internal static class BoxedLoop
{
    private const string View = "view";
    private const string Array = "array";
    private const string Span = "span";
    private const string Position = "position";

    public static IEnumerable<CsStatement> Length(ChainShape shape)
    {
        var view = Cs.Id(View);
        var array = Cs.Id(Array);
        var segment = shape.Plan.Collection!.Walk == CollectionWalk.Segment;
        return
        [
            .. Unboxed(shape),
            Cs.Return(segment ? view.Member("Count") : array.Member("Length")),
        ];
    }

    private static CsStatement[] Unboxed(ChainShape shape)
    {
        var type = shape.Plan.Collection!.Type(shape.ElementText(0));
        var view = Cs.Id(View);
        var segment = shape.Plan.Collection.Walk == CollectionWalk.Segment;
        var none = Cs.Binary(CsOperator.Equal, Cs.Id(Array), Cs.Literal(null));
        return
        [
            Cs.Local(type, View, NodeFactory.Cast(type, Cs.Id(ChainShape.ItemsName))),
            Cs.Local(
                Cs.Nullable(TypeSpelling.ArrayOf(shape.Element(0))),
                Array,
                segment ? view.Member("Array") : ImmutableSource.Array(view)),
            Cs.If(none, Cs.Body(Refused(shape))),
        ];
    }

    private static CsStatement[] Refused(ChainShape shape)
    {
        var sequence = Cs.Generic("global::System.Collections.Generic.IEnumerable", shape.Element(0));
        var boxed = NodeFactory.Cast(sequence, Cs.Id(ChainShape.ItemsName));
        return
        [
            Cs.Statement(boxed.Member("GetEnumerator").Call()),
            Cs.Throw(NodeFactory.New(Cs.Type("InvalidOperationException"))),
        ];
    }

    public static CsStatement[] Over(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var view = Cs.Id(View);
        var array = Cs.Id(Array);
        var segment = shape.Plan.Collection!.Walk == CollectionWalk.Segment;
        CsExpression[] part = segment ? [array, view.Member("Offset"), view.Member("Count")] : [array];
        var span = Cs.Generic("global::System.ReadOnlySpan", shape.Element(0));
        return
        [
            .. Unboxed(shape),
            Cs.Local(span, Span, NodeFactory.New(span, part)),
            Loop(shape, left, body),
        ];
    }

    private static CsStatement Loop(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var position = Cs.Id(Position);
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, NodeFactory.Index(Cs.Id(Span), position));
        var inside = Cs.Binary(CsOperator.LessThan, position, Cs.Id(Span).Member("Length"));
        var more = left is null ? inside : Cs.Binary(CsOperator.AndAlso, left, inside);
        var step = new Values<CsExpression>([Arithmetic.Next(position)]);
        return Cs.For(NodeFactory.Counter(Position, Cs.Literal(0)), more, step, Cs.Body([read, .. body]));
    }
}
