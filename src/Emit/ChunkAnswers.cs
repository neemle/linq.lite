using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Chunk as the only link over a bare array or list: an answer makes only the chunks it returns.
internal static class ChunkAnswers
{
    private const string Length = "length";
    private const string Chunks = "chunks";
    private const string Produced = "produced";
    private const string At = "at";

    private static readonly Dictionary<TerminalKind, Func<ChainShape, TerminalExit, IEnumerable<CsStatement>>>
        Bodies = new()
    {
        { TerminalKind.Count, Counted },
        { TerminalKind.Any, Held },
        { TerminalKind.First, Leading },
        { TerminalKind.FirstOrDefault, Leading },
        { TerminalKind.Last, Final },
        { TerminalKind.LastOrDefault, Final },
        { TerminalKind.ElementAt, Positioned },
        { TerminalKind.ElementAtOrDefault, Positioned },
        { TerminalKind.ToArray, Arrayed },
    };

    public static bool Applies(ChainShape shape) =>
        ChunkForm.Drives(shape) && shape.Stages == 1 && Bodies.ContainsKey(shape.Plan.Terminal.Kind);

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
    [
        NodeFactory.Int(Length, Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember)),
        .. Bodies[shape.Plan.Terminal.Kind](shape, exit),
    ];

    private static CsExpression Size(ChainShape shape) => Cs.Id(shape.Local(0));

    private static CsExpression Any() => Cs.Binary(CsOperator.NotEqual, Cs.Id(Length), Cs.Literal(0));

    private static CsExpression Last() => Arithmetic.Difference(Cs.Id(Length), Cs.Literal(1));

    private static CsExpression Total(ChainShape shape) => NodeFactory.Conditional(
        Any(),
        Arithmetic.Sum(Cs.Binary(CsOperator.Divide, Last(), Size(shape)), Cs.Literal(1)),
        Cs.Literal(0));

    private static CsExpression Chunk(ChainShape shape, CsExpression start)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var element = shape.Element(0);
        var taken = NodeFactory.TypeReference(Cs.Type("global::System.Math")).Member("Min")
            .Call(Size(shape), Arithmetic.Difference(Cs.Id(Length), start));
        var span = shape.Plan.Root == RootKind.Array
            ? NodeFactory.New(Cs.Generic("global::System.ReadOnlySpan", element), items, start, taken)
            : ToListNames.Marshal("AsSpan").Call(items).Member("Slice").Call(start, taken);
        return span.Member("ToArray").Call();
    }

    private static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit) => exit.Answer(Total(shape));

    private static IEnumerable<CsStatement> Held(ChainShape shape, TerminalExit exit) => exit.Answer(Any());

    private static IEnumerable<CsStatement> Read(
        ChainShape shape,
        CsExpression found,
        CsExpression start,
        TerminalExit exit) =>
        [Cs.If(found, Cs.Body([.. exit.Answer(Chunk(shape, start))])), .. exit.Missing];

    private static IEnumerable<CsStatement> Leading(ChainShape shape, TerminalExit exit) =>
        Read(shape, Any(), Cs.Literal(0), exit);

    private static IEnumerable<CsStatement> Final(ChainShape shape, TerminalExit exit) => Read(
        shape,
        Any(),
        Arithmetic.Product(Cs.Binary(CsOperator.Divide, Last(), Size(shape)), Size(shape)),
        exit);

    private static IEnumerable<CsStatement> Positioned(ChainShape shape, TerminalExit exit)
    {
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        var within = Cs.Binary(
            CsOperator.LessThan, NodeFactory.Unsigned(index), NodeFactory.Unsigned(Cs.Id(Chunks)));
        return
        [
            NodeFactory.Int(Chunks, Total(shape)),
            .. Read(shape, within, Arithmetic.Product(index, Size(shape)), exit),
        ];
    }

    private static IEnumerable<CsStatement> Arrayed(ChainShape shape, TerminalExit exit)
    {
        var chunks = Cs.Id(Chunks);
        var produced = Cs.Id(Produced);
        var at = Cs.Id(At);
        var chunk = TypeSpelling.ArrayOf(shape.Element(0));
        var empty = NodeFactory.Generic("global::System.Array", "Empty", chunk).Call();
        var made = NodeFactory.Conditional(
            Cs.Binary(CsOperator.Equal, chunks, Cs.Literal(0)), empty, NodeFactory.NewArray(chunk, chunks));
        var filled = Cs.Statement(Cs.Assign(
            NodeFactory.Index(produced, at), Chunk(shape, Arithmetic.Product(at, Size(shape)))));
        return
        [
            NodeFactory.Int(Chunks, Total(shape)),
            Cs.Local(TypeSpelling.ArrayOf(chunk), Produced, made),
            Cs.For(
                NodeFactory.Counter(At, Cs.Literal(0)),
                Cs.Binary(CsOperator.LessThan, at, chunks),
                new Values<CsExpression>([Arithmetic.Next(at)]),
                Cs.Body(filled)),
            .. exit.Answer(produced),
        ];
    }
}
