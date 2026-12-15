using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TailContains
{
    private const string Accumulator = "_acc";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression value)
    {
        var self = NodeFactory.This();
        var held = Cs.Id("value");
        var wanted = NodeFactory.NullForgiving(self.Member(TailBuilder.Value));
        var same = TerminalTest.Comparison(shape.Plan.Terminal.Arguments[0], held, wanted);
        yield return Cs.Var("value", value);
        yield return Cs.If(Cs.Unary(CsOperator.Not, same), Cs.Body(TailAccept.Continue(shape)));
        yield return Cs.Statement(Cs.Assign(self.Member(Accumulator), Cs.Literal(true)));
        yield return Cs.Return(Cs.Literal(false));
    }
}
