using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class BufferedCollection
{
    private const string Scratch = "scratch";
    private const string Builder = "builder";

    public static bool Needed(ChainShape shape) => shape.Plan.Stages.Any(stage => stage.Operator == OperatorKind.Where);

    public static IEnumerable<CsStatement> Statements(ChainShape shape)
    {
        var element = shape.Element(shape.TerminalIndex);
        var builder = Cs.Id(Builder);
        yield return Cs.Local(ListBuilderNames.ScratchOf(element), Scratch, NodeFactory.Default());
        var create = NodeFactory.TypeReference(ListBuilderNames.BuilderOf(element)).Member("Create");
        yield return Cs.Var(Builder, create.Call(Cs.Id(Scratch)));
        var body = new List<CsStatement>();
        var last = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(builder.Member("Add").Call(Cs.Id(last))));
        var guarded = new List<CsStatement>(FusedLoop.Over(shape, body))
        {
            Cs.Return(builder.Member(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call()),
        };
        var disposed = Cs.Statement(builder.Member("Dispose").Call());
        yield return Cs.Try(Cs.Body([.. guarded]), null, Cs.Body(disposed));
    }
}
