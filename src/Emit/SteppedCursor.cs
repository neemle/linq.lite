using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Where a stepped walk of the root stands, one row per walk of the state: the fields the level-1 carrier holds for it,
// their clearing, and the loop that goes on from them.
internal sealed record SteppedCursor(
    Func<TypeBuilder<FileBuilder>, ChainShape, TypeBuilder<FileBuilder>> Fields,
    Func<CsExpression, CsStatement[]> Cleared,
    Func<ChainShape, CsExpression, List<CsStatement>, CsStatement[]> Loop)
{
    private const string Position = "_cursor";
    private const string Walking = "_walking";

    private static readonly Dictionary<WalkForm, SteppedCursor> Rows = new()
    {
        { WalkForm.Array, new SteppedCursor(Indexed, Rewound, ByIndex) },
        { WalkForm.Enumerator, new SteppedCursor(Enumerated, Dropped, ByEnumerator) },
    };

    public static SteppedCursor Of(ChainShape shape) => Rows[shape.State!.Walk(shape.Plan.Terminal.Kind)];

    private static TypeBuilder<FileBuilder> Indexed(TypeBuilder<FileBuilder> type, ChainShape shape) =>
        type.Field(Cs.Type("int"), Position).Internal().End();

    private static CsStatement[] Rewound(CsExpression first) =>
        [Cs.Statement(Cs.Assign(first.Member(Position), Cs.Literal(0)))];

    private static CsStatement[] ByIndex(ChainShape shape, CsExpression first, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = first.Member(Position);
        var more = Cs.Binary(
            CsOperator.LessThan, NodeFactory.Unsigned(position), NodeFactory.Unsigned(items.Member("Length")));
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, NodeFactory.Index(items, Cs.PostIncrement(position)));
        var source = NodeFactory.NullForgiving(first.Member(ChainShape.SourceFieldName));
        return
        [
            Cs.Local(shape.Root, ChainShape.ItemsName, source),
            Cs.While(more, Cs.Body([read, .. body])),
        ];
    }

    // The enumerator is a mutable struct: it stays in its field, and it is taken at the first step only.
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

    private static CsStatement[] ByEnumerator(ChainShape shape, CsExpression first, List<CsStatement> body)
    {
        var position = first.Member(Position);
        var walking = first.Member(Walking);
        var source = NodeFactory.NullForgiving(first.Member(ChainShape.SourceFieldName));
        var taken = Cs.Body(
            Cs.Statement(Cs.Assign(position, source.Member("GetEnumerator").Call())),
            Cs.Statement(Cs.Assign(walking, Cs.Literal(true))));
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, position.Member("Current"));
        return
        [
            Cs.If(Cs.Unary(CsOperator.Not, walking), taken),
            Cs.While(position.Member("MoveNext").Call(), Cs.Body([read, .. body])),
        ];
    }
}
