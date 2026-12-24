using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// ToList of a source that runs lambdas, with items around it: sized by the reference's cheap count, or buffered.
internal static class WrappedToList
{
    public static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit)
    {
        var list = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var (counting, held) = Cheap(shape);
        var whole = WrappedTerminal.Total(shape, held, link => WrappedTerminal.OperandLength(shape, link));
        CsStatement[] sized = [.. counting, Cs.Local(type, shape.Accumulator, NodeFactory.New(type, whole))];
        return sized
            .Concat(SegmentWalk.Over(shape, false, current => [Added(list, Cs.Id(current))]))
            .Concat(exit.Answer(list));
    }

    public static IEnumerable<CsStatement> Buffered(ChainShape shape, TerminalExit exit) =>
        BufferedCollection.Over(
            shape,
            builder => SegmentWalk.Over(shape, false, current => [Added(builder, Cs.Id(current))]),
            exit);

    // The length the source class gives without a lambda: its root's, or its window's.
    private static (IEnumerable<CsStatement> Counting, CsExpression Held) Cheap(ChainShape shape) => shape.WalksWindow
        ? (WindowTerminal.Counting(shape), Cs.Id(WindowTerminal.Count))
        : ([], WrappedTerminal.Length(shape));

    private static CsStatement Added(CsExpression target, CsExpression value) =>
        Cs.Statement(target.Member("Add").Call(value));
}
