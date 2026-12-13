using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class CheapLengthTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape)
    {
        var length = shape.Plan.Root == RootKind.List ? "Count" : "Length";
        var size = Cs.Id(ChainShape.ItemsName).Member(length);
        yield return Cs.Return(Cs.Binary(CsOperator.NotEqual, size, Cs.Literal(0)));
    }
}
