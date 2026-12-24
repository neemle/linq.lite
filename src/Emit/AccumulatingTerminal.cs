using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class AccumulatingTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
        shape.Plan.Terminal.Kind == TerminalKind.Count && shape.OnlyMaps && shape.Plan.Root != RootKind.Collection
            ? Mapped(shape, exit)
            : Parts(shape, exit).Fused(shape, Counts(shape), link => Whole(shape, link));

    // System.Linq calls the selectors and answers the length it read before the first one; over a sequence it counts.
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
        shape.Plan.Terminal.Kind == TerminalKind.Count ? Added(shape, WrappedLoop.Length(shape, link)) : null;

    private static CsStatement Added(ChainShape shape, CsExpression addend)
    {
        var accumulator = Cs.Id(shape.Accumulator);
        return Cs.Statement(Cs.Assign(accumulator,
            NodeFactory.Checked(Cs.Binary(CsOperator.Add, accumulator, addend))));
    }

    private static bool Counts(ChainShape shape) =>
        shape.Plan.Terminal.Kind is TerminalKind.Count or TerminalKind.LongCount;
}
