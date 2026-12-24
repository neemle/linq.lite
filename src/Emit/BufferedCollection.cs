using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class BufferedCollection
{
    private const string Scratch = "scratch";
    private const string Builder = "builder";

    // A list that its first link reads as a wider element has no length System.Linq sees.
    public static bool Needed(ChainShape shape) => shape.Cut > 0 || shape.LeavesIndexedLists;

    private static CsExpression Whole(CsType element) => ListBuilderNames.Viewed(
        ListBuilderNames.ScratchOf(element),
        element,
        Cs.Id(Scratch),
        ListBuilderNames.ScratchLength);

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var element = shape.ReadElement;
        var builder = Cs.Id(Builder);
        yield return Cs.Local(ListBuilderNames.ScratchOf(element), Scratch, NodeFactory.Default());
        var create = NodeFactory.TypeReference(ListBuilderNames.BuilderOf(element)).Member("Create");
        yield return Cs.Local(ListBuilderNames.BuilderOf(element), Builder, create.Call(Whole(element)));
        var body = new List<CsStatement>();
        var last = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(builder.Member("Add").Call(Cs.Id(last))));
        var collected = builder.Member(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call();
        CsStatement[] guarded = [.. FusedLoop.Over(shape, body), .. exit.Answer(collected)];
        var disposed = Cs.Statement(builder.Member("Dispose").Call());
        yield return Cs.Try(Cs.Body(guarded), null, Cs.Body(disposed));
    }
}
