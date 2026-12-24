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

    public static CsStatement[] Over(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var type = shape.Plan.Collection!.Type(shape.ElementText(0));
        var view = Cs.Id(View);
        var array = Cs.Id(Array);
        var segment = shape.Plan.Collection.Walk == CollectionWalk.Segment;
        CsExpression[] part = segment ? [array, view.Member("Offset"), view.Member("Count")] : [array];
        var none = Cs.Binary(CsOperator.Equal, array, Cs.Literal(null));
        var span = Cs.Generic("global::System.ReadOnlySpan", shape.Element(0));
        return
        [
            Cs.Var(View, NodeFactory.Cast(type, Cs.Id(ChainShape.ItemsName))),
            Cs.Var(Array, segment ? view.Member("Array") : ImmutableSource.Array(view)),
            Cs.If(none, Cs.Body(Cs.Throw(NodeFactory.New(Cs.Type("InvalidOperationException"))))),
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
        var step = new Values<CsExpression>([Cs.PostIncrement(position)]);
        return Cs.For(Cs.ForVar(Position, Cs.Literal(0)), more, step, Cs.Body([read, .. body]));
    }
}
