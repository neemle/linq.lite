using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Where a stepped walk of the root stands: the fields of the level-1 carrier, their clearing and the loop.
internal sealed record SteppedCursor(
    Func<TypeBuilder<FileBuilder>, ChainShape, TypeBuilder<FileBuilder>> Fields,
    Func<CsExpression, CsStatement[]> Cleared,
    Func<ChainShape, CsExpression, List<CsStatement>, CsStatement[]> Loop,
    Func<TypeBuilder<FileBuilder>, TypeBuilder<FileBuilder>> Shared)
{
    private const string Position = "_cursor";
    private const string Walking = "_walking";

    private static readonly Dictionary<WalkForm, SteppedCursor> Rows = new()
    {
        { WalkForm.Array, new SteppedCursor(Inherited, Rewound, ByIndex, Numbered) },
        { WalkForm.Enumerator, new SteppedCursor(Enumerated, Dropped, ByEnumerator, Unshared) },
    };

    private static readonly SteppedCursor OverCollection = new(Held, Disposed, Walked, Unshared);

    public static SteppedCursor Of(ChainShape shape) =>
        !shape.WalksCollection ? Rows[shape.State!.Walk(shape.Plan.Terminal.Kind)]
        : shape.Plan.Collection!.Walk == CollectionWalk.Index ? Rows[WalkForm.Array]
        : OverCollection;

    // Beside the end mark the position takes no slot of its own; after the references of a carrier it takes one.
    private static TypeBuilder<FileBuilder> Numbered(TypeBuilder<FileBuilder> type) =>
        type.Field(Cs.Type("int"), Position).Internal().End();

    private static TypeBuilder<FileBuilder> Unshared(TypeBuilder<FileBuilder> type) => type;

    private static TypeBuilder<FileBuilder> Inherited(TypeBuilder<FileBuilder> type, ChainShape shape) => type;

    private static CsStatement[] Rewound(CsExpression first) =>
        [Cs.Statement(Cs.Assign(first.Member(Position), Cs.Literal(0)))];

    private static CsStatement[] ByIndex(ChainShape shape, CsExpression first, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(TerminalBuilder.Chain).Member(Position);
        var more = Cs.Binary(
            CsOperator.LessThan, NodeFactory.Unsigned(position), NodeFactory.Unsigned(items.Member("Length")));
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, NodeFactory.Index(items, Arithmetic.Taken(position)));
        var source = NodeFactory.NullForgiving(first.Member(ChainShape.SourceFieldName));
        return
        [
            Cs.Local(shape.Root, ChainShape.ItemsName, source),
            Cs.While(more, Cs.Body(ReadOnce.Into(read, body))),
        ];
    }

    private static TypeBuilder<FileBuilder> Enumerated(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var list = Cs.Generic("global::System.Collections.Generic.List", shape.Element(0));
        var enumerator = new CsType("Enumerator") { Form = TypeForm.Nested, Element = list };
        return type.Field(enumerator, Position).Internal().End()
            .Field(Cs.Type("bool"), Walking).Internal().End();
    }

    private static CsStatement[] Dropped(CsExpression first) =>
    [
        Cs.Statement(Cs.Assign(first.Member(Position), NodeFactory.Default())),
        Cs.Statement(Cs.Assign(first.Member(Walking), Cs.Literal(false))),
    ];

    private static TypeBuilder<FileBuilder> Held(TypeBuilder<FileBuilder> type, ChainShape shape) =>
        type.Field(Cs.Nullable(CollectionLoop.EnumeratorOf(shape)), Position).Internal().End();

    private static CsStatement[] Disposed(CsExpression first)
    {
        var position = first.Member(Position);
        return
        [
            Cs.If(
                Cs.Binary(CsOperator.NotEqual, position, Cs.Literal(null)),
                Cs.Body(Cs.Statement(position.Member("Dispose").Call()))),
            Cs.Statement(Cs.Assign(position, Cs.Literal(null))),
        ];
    }

    private static CsStatement[] Walked(ChainShape shape, CsExpression first, List<CsStatement> body)
    {
        var position = Cs.Id(TerminalBuilder.Chain).Member(Position);
        var source = NodeFactory.NullForgiving(first.Member(ChainShape.SourceFieldName));
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, position.Member("Current"));
        return
        [
            Cs.If(
                Cs.Binary(CsOperator.Equal, position, Cs.Literal(null)),
                Cs.Body(Cs.Statement(Cs.Assign(position, CollectionLoop.Walked(shape, source))))),
            Cs.While(position.Member("MoveNext").Call(), Cs.Body([read, .. body])),
        ];
    }

    private static CsStatement[] ByEnumerator(ChainShape shape, CsExpression first, List<CsStatement> body)
    {
        var chain = Cs.Id(TerminalBuilder.Chain);
        var position = chain.Member(Position);
        var walking = chain.Member(Walking);
        var source = NodeFactory.NullForgiving(first.Member(ChainShape.SourceFieldName));
        var taken = Cs.Body(
            Cs.Statement(Cs.Assign(position, source.Member("GetEnumerator").Call())),
            Cs.Statement(Cs.Assign(walking, Cs.Literal(true))));
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, position.Member("Current"));
        return
        [
            Cs.If(Cs.Unary(CsOperator.Not, walking), taken),
            Cs.While(position.Member("MoveNext").Call(), Cs.Body(ReadOnce.Into(read, body))),
        ];
    }
}
