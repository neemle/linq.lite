using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class BufferedCollection
{
    private const string Scratch = "scratch";
    private const string Builder = "builder";

    public static bool Needed(ChainShape shape) => shape.SkipsAWrapper || (shape.Wraps
        ? shape.Emission is TerminalEmission.WrappedToListBuffered or TerminalEmission.WrappedToArrayBuffered
        : shape.Compact || shape.Cut > 0);

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
        Over(shape, builder => Walked(shape, builder), builder => exit.Answer(Collected(shape, builder)));

    private static CsExpression Collected(ChainShape shape, CsExpression builder) =>
        builder.Member(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call();

    private static IEnumerable<CsStatement> Walked(ChainShape shape, CsExpression builder)
    {
        if (shape.SkipsAWrapper)
        {
            return SegmentWalk.Over(
                shape, shape.Stages, false, current => [Cs.Statement(builder.Member("Add").Call(Cs.Id(current)))]);
        }

        var body = new List<CsStatement>();
        var last = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(builder.Member("Add").Call(Cs.Id(last))));
        return FusedLoop.Over(shape, body);
    }

    public static IEnumerable<CsStatement> Over(
        ChainShape shape,
        Func<CsExpression, IEnumerable<CsStatement>> filled,
        Func<CsExpression, IEnumerable<CsStatement>> finished)
    {
        var element = shape.Element(shape.TerminalIndex);
        var builder = Cs.Id(Builder);
        yield return Cs.Local(ListBuilderNames.ScratchOf(element), Scratch, NodeFactory.Default());
        var create = NodeFactory.TypeReference(ListBuilderNames.BuilderOf(element)).Member("Create");
        yield return Cs.Var(Builder, create.Call(ListBuilderNames.ScratchSpan(element, Cs.Id(Scratch))));
        CsStatement[] guarded = [.. filled(builder), .. finished(builder)];
        var disposed = Cs.Statement(builder.Member("Dispose").Call());
        yield return Cs.Try(Cs.Body(guarded), null, Cs.Body(disposed));
    }
}
