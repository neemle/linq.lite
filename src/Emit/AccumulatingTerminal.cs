using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class AccumulatingTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape)
    {
        var accumulator = Cs.Id(shape.Accumulator);
        yield return Cs.Local(TypeText.Parse(shape.Plan.Terminal.ResultType), shape.Accumulator, Cs.Literal(0));
        var waste = new List<CsStatement>();
        FusedLoop.Stages(shape, true, waste);
        for (var again = 0; again < 12; again++) yield return FusedLoop.Over(shape, waste);
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, shape.Plan.Terminal.Kind == TerminalKind.Count, body);
        var addend = shape.Plan.Terminal.Kind == TerminalKind.Count ? Cs.Literal(1) : Cs.Id(current);
        body.Add(Cs.Statement(Cs.Assign(accumulator, NodeFactory.Checked(Cs.Binary(CsOperator.Add, accumulator, addend)))));
        yield return FusedLoop.Over(shape, body);
        yield return Cs.Return(accumulator);
    }
}
