using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TailMatch
{
    private const string Accumulator = "_acc";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression value)
    {
        var self = NodeFactory.This();
        var accumulator = self.Member(Accumulator);
        var held = Cs.Id("value");
        var only = TerminalForms.Only(shape.Plan.Terminal.Kind);
        yield return Cs.Var("value", value);
        foreach (var _ in shape.Plan.Terminal.Arguments)
        {
            var accepted = NodeFactory.NullForgiving(self.Member(TailBuilder.Predicate)).Call(held);
            yield return Cs.If(Cs.Unary(CsOperator.Not, accepted), Cs.Body(TailAccept.Continue(shape)));
        }

        if (only)
        {
            yield return Second(accumulator);
        }

        yield return Cs.Statement(Cs.Assign(self.Member(TailBuilder.Result), held));
        yield return Cs.Statement(Cs.Assign(accumulator, only ? Cs.Literal(1) : Cs.Literal(true)));
        if (shape.Stops)
        {
            yield return Cs.Return(Cs.Literal(only));
        }
    }

    private static CsStatement Second(CsExpression accumulator) =>
        Cs.If(
            Cs.Binary(CsOperator.NotEqual, accumulator, Cs.Literal(0)),
            Cs.Body(Cs.Statement(Cs.Assign(accumulator, Cs.Literal(2))), Cs.Return(Cs.Literal(false))));
}
