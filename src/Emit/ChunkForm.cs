using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Chunk fills an array as the iterator of System.Linq does; over a bare array or list the walk makes each chunk whole.
internal sealed class ChunkForm : IStageForm
{
    private const string MathType = "global::System.Math";

    private const int FirstCapacity = 4;

    public static readonly ChunkForm Instance = new();

    public StageKind Kind => StageKind.Inline;

    public static bool Drives(ChainShape shape) => shape.Stages > 0
        && shape.Plan.Stages[0].Operator == OperatorKind.Chunk
        && shape is { Upstream: null, Plan: { Opening: null, Root: RootKind.Array or RootKind.List } };

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage)
    {
        if (stage == 0 && Drives(shape))
        {
            yield break;
        }

        yield return Cs.Local(
            Cs.Nullable(TypeSpelling.ArrayOf(shape.Element(stage))), Part(stage), Cs.Literal(null));
        yield return Cs.Local(Cs.Type("int"), Filled(stage), Cs.Literal(0));
        yield return Cs.Local(Cs.Type("int"), Capacity(stage), Least(Size(shape, stage), Cs.Literal(FirstCapacity)));
    }

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var value = "value" + stage;
        if (stage == 0 && Drives(shape))
        {
            return value;
        }

        var part = Cs.Id(Part(stage));
        var filled = Cs.Id(Filled(stage));
        var capacity = Cs.Id(Capacity(stage));
        var size = Size(shape, stage);
        var element = shape.Element(stage);
        var array = TypeSpelling.ArrayOf(element);
        var doubled = Cs.Binary(CsOperator.Multiply, Cs.Literal(2), Unsigned(part.Member("Length")));
        body.Add(Cs.If(
            Cs.Binary(CsOperator.Equal, part, Cs.Literal(null)),
            Cs.Body(Cs.Statement(Cs.Assign(part, NodeFactory.NewArray(element, capacity))))));
        body.Add(Cs.If(
            Cs.Binary(CsOperator.Equal, filled, part.Member("Length")),
            Cs.Body(
                Cs.Statement(Cs.Assign(capacity,
                    NodeFactory.Cast(Cs.Type("int"), Least(Unsigned(size), doubled)))),
                Resized(part, capacity))));
        body.Add(Cs.Statement(Cs.Assign(NodeFactory.Index(part, filled), Cs.Id(current))));
        body.Add(Cs.Statement(Arithmetic.Next(filled)));
        body.Add(Cs.If(Cs.Binary(CsOperator.NotEqual, filled, size), Cs.Body(Cs.Continue())));
        body.Add(Cs.Local(array, value, part));
        body.Add(Cs.Statement(Cs.Assign(part, Cs.Literal(null))));
        body.Add(Cs.Statement(Cs.Assign(filled, Cs.Literal(0))));
        LoopScopes.Open(body, rest =>
        {
            var held = NodeFactory.NullForgiving(part);
            CsStatement[] flushed =
            [
                Cs.If(
                    Cs.Binary(CsOperator.NotEqual, filled, held.Member("Length")),
                    Cs.Body(Resized(part, filled))),
                Cs.Local(array, value, NodeFactory.NullForgiving(part)),
                Cs.Statement(Cs.Assign(filled, Cs.Literal(0))),
                .. rest,
            ];
            var tail = Cs.While(Cs.Binary(CsOperator.NotEqual, filled, Cs.Literal(0)), Cs.Body(flushed));
            return (rest, [tail]);
        });
        return value;
    }

    public IEnumerable<CsStatement> Finally(ChainShape shape, int stage) => [];

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    // As the array iterator: one block copy of the live array per chunk, made when the walk reaches it.
    public static CsStatement[] OverArray(ChainShape shape, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var start = Cs.Id("start0");
        var value = Cs.Id("value0");
        var element = shape.Element(0);
        var span = NodeFactory.New(
            Cs.Generic("global::System.ReadOnlySpan", element),
            items,
            start,
            Least(Size(shape, 0), Arithmetic.Difference(items.Member("Length"), start)));
        CsStatement[] walked =
        [
            Cs.Local(TypeSpelling.ArrayOf(element), "value0", span.Member("ToArray").Call()),
            Cs.Statement(Cs.Assign(start,
                Cs.Binary(CsOperator.Add, start, value.Member("Length")))),
            .. body,
        ];
        return
        [
            Cs.Var("start0", Cs.Literal(0)),
            Cs.While(Cs.Binary(CsOperator.LessThan, start, items.Member("Length")), Cs.Body(walked)),
        ];
    }

    // The list's own cursor, and each chunk at its final length; after a short chunk the cursor is not moved again.
    public static CsStatement[] OverList(ChainShape shape, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var enumerator = Cs.Id(FusedLoop.Enumerator);
        var value = Cs.Id("value0");
        var taken = Cs.Id("taken0");
        var more = Cs.Id("more0");
        var at = Cs.Id("at0");
        var element = shape.Element(0);
        var size = Size(shape, 0);
        var left = Arithmetic.Difference(items.Member("Count"), taken);
        var moved = enumerator.Member("MoveNext").Call();
        var filling = Cs.For(
            NodeFactory.Counter("at0", Cs.Literal(1)),
            Cs.Binary(CsOperator.LessThan, at, value.Member("Length")),
            new Values<CsExpression>([Arithmetic.Next(at)]),
            Cs.Body(
                Cs.Statement(moved),
                Cs.Statement(Cs.Assign(NodeFactory.Index(value, at), enumerator.Member("Current")))));
        CsStatement[] walked =
        [
            Cs.Local(TypeSpelling.ArrayOf(element), "value0", NodeFactory.NewArray(element, Least(size, left))),
            Cs.Statement(Cs.Assign(NodeFactory.Index(value, Cs.Literal(0)), enumerator.Member("Current"))),
            filling,
            Cs.Statement(Cs.Assign(taken, Cs.Binary(CsOperator.Add, taken, value.Member("Length")))),
            Cs.Statement(Cs.Assign(more, Cs.Binary(CsOperator.Equal, value.Member("Length"), size))),
            .. body,
        ];
        return
        [
            Cs.Var(FusedLoop.Enumerator, items.Member("GetEnumerator").Call()),
            Cs.Var("taken0", Cs.Literal(0)),
            Cs.Var("more0", Cs.Literal(true)),
            Cs.While(Cs.Binary(CsOperator.AndAlso, more, moved), Cs.Body(walked)),
        ];
    }

    private static CsExpression Size(ChainShape shape, int stage) => Cs.Id(shape.Local(stage));

    private static CsExpression Least(CsExpression first, CsExpression second) =>
        NodeFactory.TypeReference(Cs.Type(MathType)).Member("Min").Call(first, second);

    private static CsExpression Unsigned(CsExpression value) => NodeFactory.Unsigned(value);

    private static CsStatement Resized(CsExpression part, CsExpression length) => Cs.Statement(
        NodeFactory.TypeReference(Cs.Type("global::System.Array")).Member("Resize")
            .Call(NodeFactory.Ref(part), length));

    private static string Part(int stage) => "part" + stage;

    private static string Filled(int stage) => "filled" + stage;

    private static string Capacity(int stage) => "capacity" + stage;
}
