using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TailStop
{
    private const string Accumulator = "_acc";

    public static IEnumerable<CsStatement> Statements(
        ChainShape shape, bool filtering, CsExpression call, CsExpression value)
    {
        var self = NodeFactory.This();
        if (shape.Plan.Terminal.Kind == TerminalKind.Any)
        {
            if (!filtering)
            {
                yield return Cs.Statement(call);
            }
        }
        else
        {
            yield return Cs.Statement(Cs.Assign(self.Member(TailBuilder.Result), value));
        }

        yield return Cs.Statement(Cs.Assign(self.Member(Accumulator), Cs.Literal(true)));
        yield return Cs.Return(Cs.Literal(false));
    }
}
