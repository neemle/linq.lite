using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TailResult
{
    private const string Accumulator = "_acc";

    public static IEnumerable<CsStatement> Returned(ChainShape shape)
    {
        var accumulator = NodeFactory.This().Member(Accumulator);
        if (!TerminalForms.Only(shape.Plan.Terminal.Kind))
        {
            return Answered(shape, accumulator);
        }

        var more = Cs.Binary(CsOperator.GreaterThan, accumulator, Cs.Literal(1));
        var one = Cs.Binary(CsOperator.Equal, accumulator, Cs.Literal(1));
        return [Cs.If(more, Cs.Body(Failures.Second(shape))), .. Answered(shape, one)];
    }

    private static IEnumerable<CsStatement> Answered(ChainShape shape, CsExpression found)
    {
        var self = NodeFactory.This();
        var slot = self.Member(TailBuilder.Result);
        switch (TerminalForms.Result(shape.Plan.Terminal.Kind))
        {
            case ResultForm.Element:
                yield return Cs.If(found, Cs.Body(Cs.Return(NodeFactory.NullForgiving(slot))));
                foreach (var missing in Missing(shape))
                {
                    yield return missing;
                }

                break;
            case ResultForm.ElementOrDefault:
                yield return Cs.Return(slot);
                break;
            default:
                yield return Cs.Return(self.Member(Accumulator));
                break;
        }
    }

    private static IEnumerable<CsStatement> Missing(ChainShape shape) =>
        Failures.IsIndexed(shape.Plan.Terminal.Kind)
            ? IndexFailure.Statements(shape, Cs.Id(TailElementAt.Empty))
            : [Failures.Missing(shape)];

    public static IEnumerable<CsStatement> CheapLength()
    {
        var length = Cs.Id("length");
        yield return Cs.Var("length", Cs.Id("up").Member(SourceInterfaces.Length).Call());
        yield return Cs.Statement(Cs.Id(SourceInterfaces.Release).Call());
        yield return Cs.Return(Cs.Binary(CsOperator.NotEqual, length, Cs.Literal(0)));
    }
}
