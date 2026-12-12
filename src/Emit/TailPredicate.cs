using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TailPredicate
{
    private const string Accumulator = "_acc";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression value)
    {
        var self = NodeFactory.This();
        var accumulator = self.Member(Accumulator);
        var held = Cs.Id("value");
        var predicate = NodeFactory.NullForgiving(self.Member(TailBuilder.Predicate));
        yield return Cs.Var("value", value);
        var test = predicate.Call(held);
        switch (shape.Plan.Terminal.Kind)
        {
            case TerminalKind.CountPredicate:
                yield return Cs.If(test, Cs.Body(TailAccept.Add(accumulator, Cs.Literal(1))));
                break;
            case TerminalKind.AnyPredicate:
                yield return Cs.If(test, Cs.Body(Answer(accumulator, true), Cs.Return(Cs.Literal(false))));
                yield return Cs.Return(Cs.Literal(true));
                break;
            default:
                var rejected = Cs.Unary(CsOperator.Not, test);
                yield return Cs.If(rejected, Cs.Body(Answer(accumulator, false), Cs.Return(Cs.Literal(false))));
                yield return Cs.Return(Cs.Literal(true));
                break;
        }
    }

    private static CsStatement Answer(CsExpression accumulator, bool answer) =>
        Cs.Statement(Cs.Assign(accumulator, Cs.Literal(answer)));
}
