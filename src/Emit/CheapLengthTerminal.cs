using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class CheapLengthTerminal
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var size = Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
        return exit.Answer(Cs.Binary(CsOperator.NotEqual, size, Cs.Literal(0)));
    }
}
