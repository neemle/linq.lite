using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Neemle.LinqLite.Core.Code;

namespace Neemle.LinqLite.Emit;

public sealed partial class ComposerLowering
{
    private void Lower(Stmt statement, List<CsStatement> output)
    {
        switch (statement)
        {
            case Declare declare: output.Add(LowerDeclare(declare)); break;
            case Assign assign: output.Add(Cs.Statement(Cs.Assign(Cs.Id(LocalName(assign.Target)), Lower(assign.Value)))); break;
            case If branch: output.Add(LowerIf(branch)); break;
            case Return result: output.Add(Cs.Return(result.Value == null ? null : Lower(result.Value))); break;
            case Throw thrown: output.Add(LowerThrow(thrown)); break;
            case NullCheck check: output.Add(LowerNullCheck(check)); break;
            case WriteAt write: output.Add(Cs.Statement(Cs.Assign(Index(write.Target, write.Index), Lower(write.Value)))); break;
            case Edge edge: output.Add(LowerEdge(edge)); break;
            case EnumerateLoop loop: LowerLoop(loop, output); break;
            default: throw new InvalidOperationException("the lowering has no case for the statement " + statement.ToString());
        }
    }

    private List<CsStatement> LowerAll(IEnumerable<Stmt> statements)
    {
        var output = new List<CsStatement>();
        foreach (var statement in statements) Lower(statement, output);
        return output;
    }

    private string LocalName(LocalVar local) =>
        localNames.TryGetValue(local.Id, out var name) ? name : throw new InvalidOperationException($"the local {local.Hint}#{local.Id} is used before its declaration");
}
