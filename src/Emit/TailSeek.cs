using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TailSeek
{
    public static bool Owns(ChainShape shape, int stage) =>
        shape.Emission is TerminalEmission.ElementAtCounted or TerminalEmission.ElementAtOrDefaultCounted
        && shape.Cut > shape.Stages && stage == shape.Cut - 1;

    public static IEnumerable<(string Name, CsType Type)> Fields(ChainShape shape, int stage)
    {
        if (Owns(shape, stage))
        {
            yield return (ChainShape.IndexFieldName, Cs.Type("int"));
        }
    }

    public static IEnumerable<CsStatement> Count()
    {
        var index = NodeFactory.This().Member(ChainShape.IndexFieldName);
        var counting = Cs.Binary(CsOperator.GreaterThan, index, Cs.Literal(0));
        yield return Cs.If(counting, Cs.Body(Cs.Statement(Cs.PostDecrement(index)), Cs.Return(Cs.Literal(true))));
    }

    public static CsStatement Store(ChainShape shape, int stage, CsExpression index)
    {
        var self = NodeFactory.This();
        return Owns(shape, stage)
            ? Cs.Statement(Cs.Assign(self.Member(ChainShape.IndexFieldName), index))
            : Cs.Statement(NodeFactory.NullForgiving(self.Member("_up")).Member(SourceInterfaces.Seek).Call(index));
    }
}
