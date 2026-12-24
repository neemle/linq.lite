using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// ElementAt over a System.Index: the int form's body behind a known count, else the last elements wait in a queue.
internal static class IndexValueTerminal
{
    public const string Wanted = "wanted";

    private const string Queue = "queue";

    public static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        TerminalExit exit,
        Func<ChainShape, TerminalExit, IEnumerable<CsStatement>> positioned)
    {
        var index = Cs.Id(shape.Plan.Terminal.Arguments[0].Name);
        var declared = Cs.Var(Wanted, index.Member("Value"));
        var fromEnd = index.Member("IsFromEnd");
        return shape.State!.CheapCount
            ? [declared, Cs.If(fromEnd, Cs.Body([.. Counted(shape)])), Cs.Block([.. positioned(shape, exit)])]
            :
            [
                Cs.If(
                    fromEnd,
                    Cs.Body([declared, .. Held(shape, exit)]),
                    Cs.Block([declared, .. positioned(shape, exit)])),
            ];
    }

    // The count System.Linq reads without enumerating, less the distance from the end.
    private static IEnumerable<CsStatement> Counted(ChainShape shape)
    {
        var (counting, whole) = Count(shape);
        var wanted = Cs.Id(Wanted);
        var position = NodeFactory.Unchecked(Cs.Binary(CsOperator.Subtract, whole, wanted));
        return counting.Append(Cs.Statement(Cs.Assign(wanted, position)));
    }

    private static (IEnumerable<CsStatement> Counting, CsExpression Whole) Count(ChainShape shape)
    {
        if (shape.IsWindow)
        {
            return (WindowTerminal.Counting(shape), Cs.Id(WindowTerminal.Count));
        }

        return shape.State!.HasWrapper
            ? WrappedTerminal.Cheap(shape.Before(shape.TerminalIndex, TerminalKind.Count))
            : ([], WrappedTerminal.Length(shape));
    }

    private static IEnumerable<CsStatement> Held(ChainShape shape, TerminalExit exit)
    {
        var queue = Cs.Id(Queue);
        var type = Cs.Generic("global::System.Collections.Generic.Queue", shape.Element(shape.TerminalIndex));
        var any = Cs.Binary(CsOperator.NotEqual, queue, Cs.Literal(null));
        var full = Cs.Binary(CsOperator.Equal, queue.Member("Count"), Cs.Id(Wanted));
        CsStatement[] scan =
        [
            Cs.Local(Cs.Nullable(type), Queue, Cs.Literal(null)),
            .. Scanned(shape, current => Kept(type, current)),
            Cs.If(
                Cs.Binary(CsOperator.AndAlso, any, full),
                Cs.Body([.. exit.Answer(queue.Member("Dequeue").Call())])),
        ];
        var positive = Cs.Binary(CsOperator.GreaterThan, Cs.Id(Wanted), Cs.Literal(0));
        return exit.Missing.Prepend(Cs.If(positive, Cs.Body(scan)));
    }

    // The queue is made for the first element, and holds no more than the distance from the end.
    private static CsStatement[] Kept(CsType type, string current)
    {
        var queue = Cs.Id(Queue);
        var none = Cs.Binary(CsOperator.Equal, queue, Cs.Literal(null));
        var full = Cs.Binary(CsOperator.Equal, queue.Member("Count"), Cs.Id(Wanted));
        var dropped = Cs.If(full, Cs.Body(Cs.Statement(queue.Member("Dequeue").Call())));
        return
        [
            Cs.If(none, Cs.Body(Cs.Statement(Cs.Assign(queue, NodeFactory.New(type)))), Cs.Block([dropped])),
            Cs.Statement(queue.Member("Enqueue").Call(Cs.Id(current))),
        ];
    }

    private static IEnumerable<CsStatement> Scanned(ChainShape shape, Func<string, IEnumerable<CsStatement>> use)
    {
        IEnumerable<CsStatement> Over(ChainShape walked) =>
            SegmentWalk.Over(walked, shape.TerminalIndex, false, use);
        return shape.Emission is TerminalEmission.WrappedElementAt or TerminalEmission.WrappedElementAtOrDefault
            ? PartWalk.Enumerated(shape, shape.TerminalIndex, Over).Statements
            : Over(shape);
    }
}
