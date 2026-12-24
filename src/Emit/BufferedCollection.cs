using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class BufferedCollection
{
    private const string Scratch = "scratch";
    private const string Builder = "builder";

    public static bool Needed(ChainShape shape) => shape.Cut > 0;

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var element = shape.Element(shape.TerminalIndex);
        var builder = Cs.Id(Builder);
        yield return Cs.Local(ListBuilderNames.ScratchOf(element), Scratch, NodeFactory.Default());
        yield return Cs.Var(Builder, NodeFactory.New(ListBuilderNames.BuilderOf(element), Cs.Id(Scratch)));
        var body = new List<CsStatement>();
        var last = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(builder.Member("Add").Call(NodeFactory.Ref(Cs.Id(last)))));
        var collected = builder.Member(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call();
        CsStatement[] guarded = [.. FusedLoop.Over(shape, body), .. exit.Answer(collected)];
        var disposed = Cs.Statement(builder.Member("Dispose").Call());
        yield return Cs.Try(Cs.Body(guarded), null, Cs.Body(disposed));
    }
}
