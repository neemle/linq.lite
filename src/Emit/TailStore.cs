using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TailStore
{
    public static IEnumerable<CsStatement> Statements(CsExpression value)
    {
        var self = NodeFactory.This();
        yield return Cs.Statement(Cs.Assign(self.Member(TailBuilder.Result), value));
        yield return Cs.Statement(Cs.Assign(self.Member("_acc"), Cs.Literal(true)));
    }
}
