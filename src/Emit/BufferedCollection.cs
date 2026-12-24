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
    private const string Read = "read";

    // A list that its first link reads as a wider element has no length System.Linq sees.
    public static bool Needed(ChainShape shape) => shape.Compact || shape.SkipsAWrapper || (shape.AsksParts
        ? shape.Emission is TerminalEmission.WrappedToListBuffered or TerminalEmission.WrappedToArrayBuffered
            && !GrownList.Applies(shape)
        : shape.Cut > 0 || shape.LeavesIndexedLists || !shape.WalksItsRoot);

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
        Over(shape, builder => Walked(shape, builder), builder => exit.Answer(Collected(shape, builder)));

    private static CsExpression Collected(ChainShape shape, CsExpression builder) =>
        builder.Member(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call();

    private static IEnumerable<CsStatement> Walked(ChainShape shape, CsExpression builder)
    {
        if (shape.SkipsAWrapper)
        {
            return SegmentWalk.Over(shape, shape.Stages, false, current => Stored(shape, builder, current));
        }

        // The second body of a wrapped chain reads its parts in order, the first one a source already joined.
        if (shape.Compact && shape.Wraps)
        {
            return SegmentWalk.Over(shape, shape.Stages, false, last => Stored(shape, builder, last));
        }

        var body = new List<CsStatement>();
        var last = FusedLoop.Stages(shape, false, body);
        body.AddRange(Stored(shape, builder, last));
        return FusedLoop.Over(shape, body);
    }

    public static IEnumerable<CsStatement> Stored(ChainShape shape, CsExpression builder, string current)
    {
        if (ReadsWider(shape.Plan))
        {
            yield return Cs.Local(shape.ReadElement, Read, Cs.Id(current));
            current = Read;
        }

        yield return Cs.Statement(builder.Member("Add").Call(NodeFactory.Ref(Cs.Id(current))));
    }

    private static bool ReadsWider(ChainPlan plan)
    {
        var stages = plan.Stages.ToArray();
        var view = Array.FindLastIndex(stages, stage => stage.Viewed);
        return plan.Terminal.Viewed || view > Array.FindLastIndex(stages, stage => OperatorTraits.Maps(stage.Operator));
    }

    public static IEnumerable<CsStatement> Over(
        ChainShape shape,
        Func<CsExpression, IEnumerable<CsStatement>> filled,
        Func<CsExpression, IEnumerable<CsStatement>> finished)
    {
        var element = shape.ReadElement;
        var builder = Cs.Id(Builder);
        yield return Cs.Local(ListBuilderNames.ScratchOf(element), Scratch, NodeFactory.Default());
        var span = ListBuilderNames.ScratchSpan(element, Cs.Id(Scratch));
        yield return Cs.Var(Builder, NodeFactory.New(ListBuilderNames.BuilderOf(element), span));
        CsStatement[] guarded = [.. filled(builder), .. finished(builder)];
        var disposed = Cs.Statement(builder.Member("Dispose").Call());
        yield return Cs.Try(Cs.Body(guarded), null, Cs.Body(disposed));
    }
}
