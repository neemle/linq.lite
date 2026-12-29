using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A string by its index, else the struct enumerator of exactly that collection; an IList<T> or other as IEnumerable<T>.
internal static class CollectionLoop
{
    private const string Position = "position";
    private const string View = "view";
    private const string Unit = "unit";

    public static CsStatement[] Over(
        ChainShape shape,
        CsExpression? left,
        List<CsStatement> body,
        CsStatement? ending)
    {
        var root = shape.Plan.Collection!;
        return root.Walk switch
        {
            CollectionWalk.Index => [ByIndex(shape, left, body)],
            CollectionWalk.OwnList => ByListEnumerator(shape, left, body),
            CollectionWalk.Grid => GridLoop.Over(shape, left, body),
            CollectionWalk.Interface => [ThroughInterface(shape, left, body, ending)],
            CollectionWalk.Enumerator when root.IsExact => [Direct(shape, left, body)],
            CollectionWalk.Enumerator => [ByType(shape, left, body, ending)],
            CollectionWalk.Disposed => Disposing(shape, left, body),
            _ => BoxedLoop.Over(shape, left, body),
        };
    }

    private static CsStatement ByType(
        ChainShape shape,
        CsExpression? left,
        List<CsStatement> body,
        CsStatement? ending) => shape.Plan.Root == RootKind.Listed
        ? ThroughInterface(shape, left, body, ending)
        : Cs.If(
            Exactly(shape),
            Cs.Body(Direct(shape, left, body)),
            Cs.Block(ThroughInterface(shape, left, body, ending)));

    public static CsExpression Count(ChainShape shape)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var root = shape.Plan.Collection!;
        if (root.HoldsCount)
        {
            return NodeFactory.Cast(Of("ICollection", shape), items).Member("Count");
        }

        if (root.Walk == CollectionWalk.Interface)
        {
            return ForeignList.Linq("Count").Call(items);
        }

        var size = items.Member(root.Size);
        return root.IsExact
            ? size
            : NodeFactory.Conditional(Exactly(shape), size, ForeignList.Linq("Count").Call(items));
    }

    public static CsExpression Walked(ChainShape shape, CsExpression source) =>
        NodeFactory.Cast(Of("IEnumerable", shape), source).Member("GetEnumerator").Call();

    public static CsType EnumeratorOf(ChainShape shape) => Of("IEnumerator", shape);

    private static CsStatement Direct(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var size = Cs.Id(ChainShape.ItemsName).Member(shape.Plan.Collection!.Size);
        return Cs.If(
            Cs.Binary(CsOperator.NotEqual, size, Cs.Literal(0)),
            Cs.Body(FusedLoop.ByEnumerator(shape, left, body)));
    }

    private static CsStatement[] ByListEnumerator(ChainShape shape, CsExpression? left, List<CsStatement> body) =>
    [
        Cs.Local(
            NodeFactory.Enumerator(Of("List", shape)),
            FusedLoop.Enumerator,
            AsList(shape).Member("GetEnumerator").Call()),
        FusedLoop.Enumerated(shape, left, body),
    ];

    public static CsExpression AsList(ChainShape shape) =>
        NodeFactory.Cast(Of("List", shape), Cs.Id(ChainShape.ItemsName));

    private static CsStatement[] Disposing(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var type = shape.Plan.Collection!.Type(shape.ElementText(0));
        var view = Cs.Id(View);
        var walked = left is null
            ? TypeSpelling.ForEach(shape.Element(0), FusedLoop.Item, view, Cs.Body([.. body]))
            : Bounded(shape, type, left, body);
        var held = Cs.Unary(CsOperator.Not, view.Member(shape.Plan.Collection.Size));
        return
        [
            Cs.Local(type, View, NodeFactory
                .Generic("global::System.Runtime.CompilerServices.Unsafe", "As", type)
                .Call(Cs.Id(ChainShape.ItemsName))),
            Cs.If(held, Cs.Body(walked)),
        ];
    }

    private static CsStatement Bounded(ChainShape shape, CsType view, CsExpression left, List<CsStatement> body)
    {
        var enumerator = new CsType("Enumerator") { Form = TypeForm.Nested, Element = view };
        var taken = Cs.Id(View).Member("GetEnumerator").Call();
        return Cs.Using(
            Cs.Local(enumerator, FusedLoop.Enumerator, taken),
            Cs.Body(FusedLoop.Enumerated(shape, left, body)));
    }

    private static CsStatement ByIndex(ChainShape shape, CsExpression? left, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(Position);
        var inside = Cs.Binary(CsOperator.LessThan, position, items.Member(shape.Plan.Collection!.Size));
        var more = left is null ? inside : Cs.Binary(CsOperator.AndAlso, left, inside);
        var taken = NodeFactory.Index(items, Arithmetic.Taken(position));
        if (FirstElement.Loops(more, body, walk => [.. Read(shape, taken), .. walk]) is { } phases)
        {
            return Cs.Block([NodeFactory.Int(Position, Cs.Literal(0)), .. phases]);
        }

        var step = new Values<CsExpression>([Arithmetic.Next(position)]);
        CsStatement[] read = [.. Read(shape, NodeFactory.Index(items, position))];
        return Cs.For(NodeFactory.Counter(Position, Cs.Literal(0)), more, step, Cs.Body([.. read, .. body]));
    }

    public static IEnumerable<CsStatement> Read(ChainShape shape, CsExpression element)
    {
        if (shape.ElementText(0) == "char")
        {
            yield return Cs.Local(shape.Element(0), FusedLoop.Item, element);
            yield break;
        }

        yield return Cs.Local(Cs.Type("char"), Unit, element);
        var unsafely = NodeFactory.TypeReference(Cs.Type("global::System.Runtime.CompilerServices.Unsafe"));
        var typed = unsafely.Member("As") with
        {
            TypeArguments = new Values<CsType>([Cs.Type("char"), shape.Element(0)]),
        };
        yield return Cs.Local(shape.Element(0), FusedLoop.Item, typed.Call(NodeFactory.Ref(Cs.Id(Unit))));
    }

    private static CsStatement ThroughInterface(
        ChainShape shape,
        CsExpression? left,
        List<CsStatement> body,
        CsStatement? ending)
    {
        var walked = Walked(shape, Cs.Id(ChainShape.ItemsName));
        var loop = FusedLoop.Enumerated(shape, left, body);
        CsStatement[] walk = ending is null ? [loop] : [loop, ending];
        var taken = Cs.Local(EnumeratorOf(shape), FusedLoop.Enumerator, walked);
        return HeldWalk.Releases(shape)
            ? Cs.Block([taken, .. HeldWalk.Walked(Cs.Id(FusedLoop.Enumerator), walk)])
            : Cs.Using(taken, Cs.Body(walk));
    }

    private static CsExpression Exactly(ChainShape shape) => Cs.Binary(
        CsOperator.Equal,
        Cs.Id(ChainShape.ItemsName).Member("GetType").Call(),
        NodeFactory.TypeOf(shape.Root));

    private static CsType Of(string name, ChainShape shape) =>
        Cs.Generic("global::System.Collections.Generic." + name, shape.Element(0));
}
