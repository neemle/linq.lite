using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TailElementAt
{
    private const string Accumulator = "_acc";
    private const string Up = "up";

    public const string Empty = "empty";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, int stage)
    {
        var self = NodeFactory.This();
        var index = Cs.Id(ElementAtTerminal.IndexName(shape));
        if (IndexFailure.Declares(shape))
        {
            var length = Cs.Id(Up).Member(SourceInterfaces.Length).Call();
            yield return Cs.Var(Empty, Cs.Binary(CsOperator.Equal, length, Cs.Literal(0)));
        }

        var negative = Cs.Binary(CsOperator.LessThan, index, Cs.Literal(0));
        var release = Cs.Statement(Cs.Id(SourceInterfaces.Release).Call());
        yield return Cs.If(negative, Cs.Body([release, .. Missing(shape)]));
        yield return Cs.Statement(Cs.Assign(self.Member(Accumulator), Cs.Literal(false)));
        yield return TailSeek.Store(shape, stage, index);
        var run = Cs.Statement(Cs.Id(Up).Member(SourceInterfaces.Run).Call(self));
        yield return Cs.Try(
            Cs.Body([run, .. TailResult.Returned(shape)]),
            null,
            Cs.Body(Cs.Statement(Cs.Id("Free").Call())));
    }

    private static IEnumerable<CsStatement> Missing(ChainShape shape) =>
        TerminalForms.Result(shape.Plan.Terminal.Kind) == ResultForm.Element
            ? IndexFailure.Statements(shape, Cs.Id(Empty))
            : [Cs.Return(NodeFactory.NullForgiving(NodeFactory.Default()))];
}
