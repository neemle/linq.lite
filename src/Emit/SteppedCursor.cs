using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Where a stepped walk of the root stands: the fields of the carrier that walks, their clearing and the loop.
internal sealed record SteppedCursor(
    Func<TypeBuilder<FileBuilder>, ChainShape, TypeBuilder<FileBuilder>> Fields,
    Func<CsExpression, CsStatement[]> Cleared,
    Func<ChainShape, CsExpression?, List<CsStatement>, CsStatement[]> Loop)
{
    private const string Position = "_cursor";
    private const string Walking = "_walking";

    private static readonly Dictionary<WalkForm, SteppedCursor> Rows = new()
    {
        { WalkForm.Array, new SteppedCursor(Inherited, Rewound, ByIndex) },
        { WalkForm.Enumerator, new SteppedCursor(Enumerated, Dropped, ByEnumerator) },
    };

    private static readonly SteppedCursor Pulled = new((type, _) => type, _ => [], ByPart);

    private static readonly SteppedCursor Windowed = new((type, _) => type, _ => [], ByBounds);

    private static readonly SteppedCursor OverCollection = new(Held, Disposed, Walked);

    public static SteppedCursor Of(ChainShape leaf) => leaf.Upstream is not null ? Pulled
        : leaf.WalksWindow ? Windowed
        : !leaf.WalksCollection ? Rows[leaf.State!.Walk(leaf.Plan.Terminal.Kind)]
        : leaf.Plan.Collection!.Walk == CollectionWalk.Index ? Rows[WalkForm.Array]
        : OverCollection;

    public static IEnumerable<SteppedCursor> All(ChainShape shape) => DeadSkip.Leaves(shape).Select(Of).Distinct();

    private static CsStatement[] ByPart(ChainShape shape, CsExpression? left, List<CsStatement> body) =>
        [FusedLoop.Pulling(shape, Cs.Id(ChainShape.ItemsName), left, body)];

    private static CsStatement[] ByBounds(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var (position, last) = CountState.Held(shape, shape.WindowGroup!);
        var length = items.Member(shape.Plan.Root == RootKind.List ? "Count" : "Length");
        var inside = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.LessThanOrEqual, position, last),
            Cs.Binary(CsOperator.LessThan, position, length));
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, NodeFactory.Index(items, Arithmetic.Taken(position)));
        return [Cs.While(FusedLoop.Limited(left, inside), Cs.Body([read, .. body]))];
    }

    // Beside the end mark the position takes no slot of its own; after the references of a carrier it takes one.
    public static TypeBuilder<FileBuilder> Numbered(TypeBuilder<FileBuilder> type, ChainShape shape) =>
        All(shape).Contains(Rows[WalkForm.Array]) ? type.Field(Cs.Type("int"), Position).Internal().End() : type;

    private static TypeBuilder<FileBuilder> Inherited(TypeBuilder<FileBuilder> type, ChainShape shape) => type;

    private static CsStatement[] Rewound(CsExpression first) =>
        [Cs.Statement(Cs.Assign(first.Member(Position), Cs.Literal(0)))];

    private static CsStatement[] ByIndex(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(TerminalBuilder.Chain).Member(Position);
        var more = Cs.Binary(
            CsOperator.LessThan, NodeFactory.Unsigned(position), NodeFactory.Unsigned(items.Member("Length")));
        var element = NodeFactory.Index(items, Arithmetic.Taken(position));
        CsStatement[] read = shape.Plan.Collection is { Walk: CollectionWalk.Index }
            ? [.. CollectionLoop.Read(shape, element)]
            : [Cs.Local(shape.Element(0), FusedLoop.Item, element)];
        CsStatement[] walked = read.Length == 1 ? ReadOnce.Into(read[0], body) : [.. read, .. body];
        return [Cs.While(FusedLoop.Limited(left, more), Cs.Body(walked))];
    }

    private static TypeBuilder<FileBuilder> Enumerated(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var name = shape.OverGenerated ? RootItems.Walk : "Enumerator";
        var enumerator = new CsType(name) { Form = TypeForm.Nested, Element = shape.Root };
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

    private static CsStatement[] Walked(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var position = Cs.Id(TerminalBuilder.Chain).Member(Position);
        var walked = CollectionLoop.Walked(shape, Cs.Id(ChainShape.ItemsName));
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, position.Member("Current"));
        return
        [
            Cs.If(
                Cs.Binary(CsOperator.Equal, position, Cs.Literal(null)),
                Cs.Body(Cs.Statement(Cs.Assign(position, walked)))),
            Cs.While(FusedLoop.Limited(left, position.Member("MoveNext").Call()), Cs.Body([read, .. body])),
        ];
    }

    private static CsStatement[] ByEnumerator(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var chain = Cs.Id(TerminalBuilder.Chain);
        var position = chain.Member(Position);
        var walking = chain.Member(Walking);
        var source = Cs.Id(ChainShape.ItemsName);
        var taken = Cs.Body(
            Cs.Statement(Cs.Assign(position, source.Member("GetEnumerator").Call())),
            Cs.Statement(Cs.Assign(walking, Cs.Literal(true))));
        var read = Cs.Local(shape.Element(0), FusedLoop.Item, position.Member("Current"));
        return
        [
            Cs.If(Cs.Unary(CsOperator.Not, walking), taken),
            Cs.While(
                FusedLoop.Limited(left, position.Member("MoveNext").Call()), Cs.Body(ReadOnce.Into(read, body))),
        ];
    }
}
