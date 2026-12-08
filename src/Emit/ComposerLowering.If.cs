using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

public sealed partial class ComposerLowering
{
    private CsStatement LowerIf(If branch)
    {
        var then = new CsBody(LowerAll(branch.Then).ToArray());
        CsStatement? otherwise = branch.Else.IsEmpty ? null : Cs.Block(LowerAll(branch.Else).ToArray());
        return Cs.If(Lower(branch.Condition), then, otherwise);
    }
}
