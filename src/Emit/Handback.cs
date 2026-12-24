using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A chain that has a carrier goes back to System.Linq: its links are called again over what the carrier holds.
internal static class Handback
{
    private const string Prefix = "prefix";

    private const string Level = "level";

    private static readonly TerminalKind[] Counting = [TerminalKind.Count, TerminalKind.ToList];

    public static IEnumerable<CsStatement> Link(
        ChainShape shape,
        ChainShape owner,
        int stage,
        string argument,
        CsExpression chain)
    {
        var second = Cs.Id(argument);
        var listed = shape.Plan.Stages[stage].OperandRoot == RootKind.List;
        if (!listed && !shape.ShowsParts)
        {
            yield break;
        }

        var type = shape.Delegate(stage);
        var leaves = shape.IsGeneratedOperand(stage) ? OperandBuilder.Absent(shape, stage, second)
            : listed
            ? Cs.Binary(CsOperator.NotEqual, second.Member("GetType").Call(), NodeFactory.TypeOf(type))
            : Cs.Binary(CsOperator.Equal, NodeFactory.Cast(type, second).Member("Length"), Cs.Literal(0));
        var prefix = Cs.Id(Prefix);
        yield return Cs.If(
            leaves,
            Cs.Body(
            [
                .. CarrierRelease.Walk(owner, chain, Level),
                Cs.Var(Prefix, Rebuilt(owner, stage, level => CarrierRelease.Holder(owner, chain, level, Level))),
                .. CarrierRelease.Statements(owner, chain),
                Cs.Return(listed ? StandDown.Called(shape, stage, prefix, second) : prefix),
            ]));
    }

    public static IEnumerable<CsStatement> Terminal(
        ChainShape shape,
        Func<int, CsExpression> holder,
        IEnumerable<CsStatement> released)
    {
        if (!MayPassTheRange(shape))
        {
            yield break;
        }

        var root = NodeFactory.Cast(Cs.Type("long"), DeadSkip.RootLength(shape));
        var stages = Enumerable.Range(0, shape.TerminalIndex).ToList();
        var parts = stages.Where(shape.IsSequence).Select(link => WrappedTerminal.OperandLength(shape, link))
            .Append(Cs.Literal(stages.Count(shape.IsItem)));
        var most = NodeFactory.Unchecked(
            parts.Aggregate(root, (sum, part) => Cs.Binary(CsOperator.Add, sum, part)));
        yield return Cs.If(
            Cs.Binary(CsOperator.GreaterThan, most, Cs.Literal(int.MaxValue)),
            Cs.Body(
            [
                Cs.Var(Prefix, Rebuilt(shape, shape.TerminalIndex, holder)),
                .. released,
                Cs.Return(StandDown.Called(shape, Cs.Id(Prefix))),
            ]));
    }

    private static bool MayPassTheRange(ChainShape shape)
    {
        var stages = Enumerable.Range(0, shape.TerminalIndex).ToList();
        var concat = stages.FindIndex(shape.IsSequence);
        var items = stages.Count(shape.IsItem);
        var counts = Counting.Contains(shape.Plan.Terminal.Kind)
            || shape.Emission == TerminalEmission.WrappedAnyCounted;
        if (PlacesOverItems(shape, stages))
        {
            return true;
        }

        return counts && concat >= 0
            && (stages.FindLastIndex(shape.IsItem) > concat
                || items > WrappedTerminal.ItemsThatAlwaysFit);
    }

    private static bool PlacesOverItems(ChainShape shape, List<int> stages)
    {
        if (!Failures.IsIndexed(shape.Plan.Terminal.Kind))
        {
            return false;
        }

        var item = stages.FindIndex(Math.Max(0, stages.FindIndex(shape.IsSequence)), shape.IsItem);
        return stages.Exists(shape.IsSequence) && item >= 0 && stages.FindLastIndex(shape.IsSequence) > item;
    }

    private static CsExpression Rebuilt(ChainShape owner, int links, Func<int, CsExpression> holder) =>
        Enumerable.Range(0, links).Where(link => !owner.Narrows(link)).Aggregate(
            Source(owner, holder(1)),
            (source, link) => StandDown.Called(
                owner,
                link,
                source,
                Held(owner, link, holder(owner.HolderLevel(link)))));

    private static CsExpression Source(ChainShape owner, CsExpression first) => owner.OverGenerated
        ? first.Member(ChainShape.SourceFieldName).Member(RootItems.Rebuilt).Call()
        : NodeFactory.NullForgiving(first.Member(ChainShape.SourceFieldName));

    private static CsExpression Held(ChainShape owner, int link, CsExpression holder) =>
        owner.IsGeneratedOperand(link)
            ? holder.Member(owner.Field(link)).Member(RootItems.Rebuilt).Call()
            : NodeFactory.NullForgiving(
                owner.Holds(link) ? holder.Member(owner.Field(link)) : NodeFactory.Default());
}
