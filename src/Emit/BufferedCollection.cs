using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A list that its first link reads as a wider element has no length System.Linq sees.
internal static class BufferedCollection
{
    private const string Scratch = "scratch";
    private const string Builder = "builder";
    private const string Read = "read";

    public static bool Needed(ChainShape shape) => shape.Compact || shape.SkipsAWrapper || WalksToArray(shape)
        || (shape.AsksParts
        ? shape.Emission is TerminalEmission.WrappedToListBuffered or TerminalEmission.WrappedToArrayBuffered
            && !GrownList.Applies(shape)
        : shape.Cut > 0 || shape.LeavesIndexedLists || (!shape.WalksItsRoot && !shape.SizedByCells));

    // An opened wrapper has no length of its own: its array is gathered as System.Linq gathers it.
    private static bool WalksToArray(ChainShape shape) =>
        shape is { Opened: true, State: { IsWrapper: true, CheapCount: false } }
        && shape.Plan.Terminal.Kind == TerminalKind.ToArray;

    public static bool CopiesItsOperand(ChainShape shape) =>
        WalksToArray(shape) && shape.State!.Kind == UnitKind.Concat2;

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit) =>
        CopiesItsOperand(shape) ? WrappedToArray.OperandLast(shape, exit, builder => Gathered(shape, builder))
        : Set(shape) is { } set
            ? Walked(shape, _ => []).Concat(exit.Answer(Copied(shape, set)))
            : Over(
                shape,
                builder => Walked(shape, current => Stored(shape, builder, current)),
                builder => exit.Answer(Collected(shape, builder)));

    // Every part but the operand, which is copied behind them.
    private static IEnumerable<CsStatement> Gathered(ChainShape shape, CsExpression builder)
    {
        var body = new List<CsStatement>();
        var last = FusedLoop.Stages(shape, false, body);
        body.AddRange(Stored(shape, builder, last));
        return FusedLoop.Over(shape, body, _ => Cs.Block([]));
    }

    private static string? Set(ChainShape shape)
    {
        var last = shape.Plan.Stages.Length - 1;
        if (last < 0 || shape.AsksParts || shape.SkipsAWrapper || ReadsWider(shape.Plan))
        {
            return null;
        }

        return shape.Plan.Stages[last].Operator switch
        {
            OperatorKind.Distinct or OperatorKind.DistinctComparer => DistinctForm.Name(last),
            OperatorKind.Union => UnionForm.Name(last),
            _ => null,
        };
    }

    private static CsExpression Copied(ChainShape shape, string set) =>
        shape.Plan.Terminal.Kind == TerminalKind.ToList
            ? NodeFactory.New(TypeText.Parse(shape.Plan.Terminal.ResultType), Cs.Id(set))
            : ForeignList.Linq(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call(Cs.Id(set));

    private static CsExpression Collected(ChainShape shape, CsExpression builder) =>
        builder.Member(TerminalForms.Method(shape.Plan.Terminal.Kind)).Call();

    private static IEnumerable<CsStatement> Walked(ChainShape shape, Func<string, IEnumerable<CsStatement>> stored)
    {
        if (shape.SkipsAWrapper || (shape.Compact && shape.Wraps))
        {
            return SegmentWalk.Over(shape, shape.Stages, false, stored);
        }

        var body = new List<CsStatement>();
        var last = FusedLoop.Stages(shape, false, body);
        body.AddRange(stored(last));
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
