using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Count over maps alone: System.Linq calls the selectors and answers the length it read before the first one.
internal static class AccumulatingTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        if (Counts(shape) && shape.OnlyMaps && ReadsTheLengthFirst(shape))
        {
            return Mapped(shape, exit);
        }

        var taken = Counts(shape) && shape.Plan.Terminal.Arguments.Length == 0 ? SkipTakeLoop.Delivering(shape) : null;
        var parts = taken is null ? Parts(shape, exit) : Counted(shape, Parts(shape, exit), taken);
        return parts.Fused(shape, Counts(shape), link => Whole(shape, link));
    }

    // The compact Select over an IList<T> counts what it enumerates, not what the list holds after its selectors.
    private static bool ReadsTheLengthFirst(ChainShape shape) => shape.Plan.Root != RootKind.Collection
        && !(shape.Compact && shape.Plan.Root == RootKind.Listed);

    private static TerminalParts Counted(ChainShape shape, TerminalParts parts, PartitionGroup taken) => parts with
    {
        Element = _ => [],
        After =
        [
            Cs.Statement(Cs.Assign(Cs.Id(shape.Accumulator), SkipTakeLoop.Delivered(taken))),
            .. parts.After,
        ],
    };

    private static IEnumerable<CsStatement> Mapped(ChainShape shape, TerminalExit exit)
    {
        var body = new List<CsStatement>();
        FusedLoop.Stages(shape, true, body);
        var length = shape.ReadsByIndex
            ? Cs.Id(FusedLoop.Size)
            : Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
        return [.. FusedLoop.Over(shape, body), .. exit.Answer(length)];
    }

    public static TerminalParts Parts(ChainShape shape, TerminalExit exit) => new(
        [Cs.Local(TypeText.Parse(shape.Plan.Terminal.ResultType), shape.Accumulator, Cs.Literal(0))],
        current => [Added(shape, Counts(shape) ? Cs.Literal(1) : Cs.Id(current))],
        [.. exit.Answer(Cs.Id(shape.Accumulator))]);

    private static CsStatement? Whole(ChainShape shape, int link) =>
        Counts(shape) ? Added(shape, WrappedLoop.Length(shape, link)) : null;

    private static CsStatement Added(ChainShape shape, CsExpression addend)
    {
        var accumulator = Cs.Id(shape.Accumulator);
        return Cs.Statement(Cs.Assign(accumulator,
            NodeFactory.Checked(Cs.Binary(CsOperator.Add, accumulator, addend))));
    }

    private static bool Counts(ChainShape shape) => shape.Plan.Terminal.Kind == TerminalKind.Count;
}
