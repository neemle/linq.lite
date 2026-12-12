using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class PredicateTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape)
    {
        var accumulator = Cs.Id(shape.Accumulator);
        yield return Cs.Local(TypeText.Parse(shape.Plan.Terminal.ResultType), shape.Accumulator, Cs.Literal(0));
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, false, body);
        var test = Cs.Id(shape.Plan.Terminal.Arguments[0].Name).Call(Cs.Id(current));
        var add = NodeFactory.Checked(Cs.Binary(CsOperator.Add, accumulator, Cs.Literal(1)));
        body.Add(Cs.If(test, Cs.Body(Cs.Statement(Cs.Assign(accumulator, add)))));
        yield return FusedLoop.Over(shape, body);
        yield return Cs.Return(accumulator);
    }
}
