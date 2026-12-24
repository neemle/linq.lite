using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Where a stepped walk of the root stands: the fields of the last carrier, their clearing and the loop.
internal sealed record SteppedCursor(
    Func<TypeBuilder<FileBuilder>, ChainShape, TypeBuilder<FileBuilder>> Fields,
    Func<CsExpression, CsStatement[]> Cleared,
    Func<ChainShape, CsExpression?, List<CsStatement>, CsStatement[]> Loop)
{
    private const string Position = "_cursor";
    private const string Walking = "_walking";
    private const string Offset = "_offset";

    private static readonly Dictionary<WalkForm, SteppedCursor> Rows = new()
    {
        { WalkForm.Array, new SteppedCursor(Indexed, Rewound, ByIndex) },
        { WalkForm.Enumerator, new SteppedCursor(Enumerated, Dropped, ByEnumerator) },
    };

    private static readonly SteppedCursor Window = new(Placed, Replaced, ByWindow);

    private static readonly SteppedCursor Pulled = new((type, _) => type, _ => [], ByPart);

    public static SteppedCursor Of(ChainShape shape) => shape.Upstream is not null ? Pulled
        : shape.WalksWindow ? Window
        : Rows[shape.State!.Walk(shape.Plan.Terminal.Kind)];

    public static IEnumerable<SteppedCursor> All(ChainShape shape) => DeadSkip.Leaves(shape).Select(Of).Distinct();

    private static CsStatement[] ByPart(ChainShape shape, CsExpression? left, List<CsStatement> body) =>
        [FusedLoop.Pulling(shape, Cs.Id(ChainShape.ItemsName), left, body)];

    private static TypeBuilder<FileBuilder> Placed(TypeBuilder<FileBuilder> type, ChainShape shape) =>
        type.Field(Cs.Type("int"), Offset).Internal().End();

    private static CsStatement[] Replaced(CsExpression chain) =>
        [Cs.Statement(Cs.Assign(chain.Member(Offset), Cs.Literal(0)))];

    private static CsStatement[] ByWindow(ChainShape shape, CsExpression? left, List<CsStatement> body) =>
        WindowLoop.Stepped(shape, left, Cs.Id(TerminalBuilder.Chain).Member(Offset), body);

    private static TypeBuilder<FileBuilder> Indexed(TypeBuilder<FileBuilder> type, ChainShape shape) =>
        type.Field(Cs.Type("int"), Position).Internal().End();

    private static CsStatement[] Rewound(CsExpression chain) =>
        [Cs.Statement(Cs.Assign(chain.Member(Position), Cs.Literal(0)))];

    private static CsStatement[] ByIndex(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(TerminalBuilder.Chain).Member(Position);
        var more = Cs.Binary(
            CsOperator.LessThan, NodeFactory.Unsigned(position), NodeFactory.Unsigned(items.Member("Length")));
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, NodeFactory.Index(items, Cs.PostIncrement(position)));
        return [Cs.While(FusedLoop.Limited(left, more), Cs.Body([read, .. body]))];
    }

    private static TypeBuilder<FileBuilder> Enumerated(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var list = Cs.Generic("global::System.Collections.Generic.List", shape.Element(0));
        var enumerator = new CsType("Enumerator") { Form = TypeForm.Nested, Element = list };
        return type.Field(enumerator, Position).Internal().End()
            .Field(Cs.Type("bool"), Walking).Internal().End();
    }

    private static CsStatement[] Dropped(CsExpression chain) =>
    [
        Cs.Statement(Cs.Assign(chain.Member(Position), NodeFactory.Default())),
        Cs.Statement(Cs.Assign(chain.Member(Walking), Cs.Literal(false))),
    ];

    private static CsStatement[] ByEnumerator(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var chain = Cs.Id(TerminalBuilder.Chain);
        var position = chain.Member(Position);
        var walking = chain.Member(Walking);
        var taken = Cs.Body(
            Cs.Statement(Cs.Assign(position, Cs.Id(ChainShape.ItemsName).Member("GetEnumerator").Call())),
            Cs.Statement(Cs.Assign(walking, Cs.Literal(true))));
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, position.Member("Current"));
        var more = FusedLoop.Limited(left, position.Member("MoveNext").Call());
        return
        [
            Cs.If(Cs.Unary(CsOperator.Not, walking), taken),
            Cs.While(more, Cs.Body([read, .. body])),
        ];
    }
}
