using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TailResult
{
    private const string Accumulator = "_acc";

    public static IEnumerable<CsStatement> Returned(ChainShape shape)
    {
        var self = NodeFactory.This();
        var slot = self.Member(TailBuilder.Result);
        switch (shape.Plan.Terminal.Kind)
        {
            case TerminalKind.First:
                yield return Cs.If(self.Member(Accumulator), Cs.Body(Cs.Return(NodeFactory.NullForgiving(slot))));
                yield return NoElements.Raise(shape);
                break;
            case TerminalKind.FirstOrDefault:
                yield return Cs.Return(slot);
                break;
            default:
                yield return Cs.Return(self.Member(Accumulator));
                break;
        }
    }

    public static IEnumerable<CsStatement> CheapLength()
    {
        var length = Cs.Id("length");
        yield return Cs.Var("length", Cs.Id("up").Member(SourceInterfaces.Length).Call());
        yield return Cs.Statement(Cs.Id(SourceInterfaces.Release).Call());
        yield return Cs.Return(Cs.Binary(CsOperator.NotEqual, length, Cs.Literal(0)));
    }
}
