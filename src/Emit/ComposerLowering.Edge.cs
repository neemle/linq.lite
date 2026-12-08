using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

public sealed partial class ComposerLowering
{
    private CsStatement LowerEdge(Edge edge)
    {
        var jump = labels.JumpFor(edge);
        return jump.Kind switch
        {
            JumpKind.Continue => Cs.Continue(),
            JumpKind.Break => Cs.Break(),
            _ => new CsStatement(StatementKind.Goto, Text: jump.Label!),
        };
    }
}
