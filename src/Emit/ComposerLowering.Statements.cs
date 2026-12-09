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
            case NullCheck check: if (!IsInlinedSlot(check.Value)) output.Add(LowerNullCheck(check)); break;
            case WriteAt write: output.Add(Cs.Statement(Cs.Assign(Index(write.Target, write.Index), Lower(write.Value)))); break;
            case Edge edge: output.Add(LowerEdge(edge)); break;
            case EnumerateLoop loop: LowerLoop(loop, output); break;
            case WhileLoop loop: LowerWhile(loop, output); break;
            case TryFinally guarded: output.Add(LowerTryFinally(guarded)); break;
            case SinkFunction sink: output.Add(LowerSink(sink)); break;
            case SinkReturn done: output.Add(Cs.Return(Cs.Literal(done.Continue))); break;
            case SetAdd add: output.Add(Cs.Statement(Cs.Id(LocalName(add.Set)).Member("Add").Call(Lower(add.Value)))); break;
            case DictionaryAdd add: output.Add(Cs.Statement(Cs.Id(LocalName(add.Dictionary)).Member("Add").Call(Lower(add.Key), Lower(add.Value)))); break;
            case SetTrim trim: output.Add(Cs.Statement(Cs.Id(LocalName(trim.Set)).Member("TrimExcess").Call())); break;
            case DisposeEnumerator dispose: output.Add(Cs.Statement(Cs.Id(LocalName(dispose.Enumerator)).Member("Dispose").Call())); break;
            case ListAdd add: output.Add(Cs.Statement(Cs.Id(LocalName(add.List)).Member("Add").Call(Lower(add.Value)))); break;
            case CopyToArray copy: output.Add(Cs.Statement(Lower(copy.Collection).Member("CopyTo").Call(Lower(copy.Array), Lower(copy.Index)))); break;
            case ListAddRange range: output.Add(Cs.Statement(Cs.Id(LocalName(range.List)).Member("AddRange").Call(new CsExpression(ExpressionKind.Cast, "", new[] { Lower(range.Source) }) { Type = Cs.RawType($"global::System.Collections.Generic.IEnumerable<{range.Element.Display}>") }))); break;
            case ListSetCount set: output.Add(Cs.Statement(Cs.RawExpression("global::System.Runtime.InteropServices.CollectionsMarshal.SetCount").Call(Cs.Id(LocalName(set.List)), Lower(set.Count)))); break;
            case ListWriteAt write: output.Add(Cs.Statement(Cs.Assign(Index(Cs.RawExpression("global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan").Call(Cs.Id(LocalName(write.List))), Lower(write.Index)), Lower(write.Value)))); break;
            case BuilderAdd add: output.Add(Cs.Statement(Cs.Id(LocalName(add.Builder)).Member("Add").Call(Lower(add.Value)))); break;
            case BuilderDispose dispose: output.Add(Cs.Statement(Cs.Id(LocalName(dispose.Builder)).Member("Dispose").Call())); break;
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
