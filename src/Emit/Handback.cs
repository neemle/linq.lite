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
        var unshown = !shape.ShowsParts && !HandsAWindowBack(shape, stage);
        if (!listed && (unshown || EmptyOperand.Walked(shape, stage) || EmptyOperand.Chooses(shape, stage)))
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

    // Concat of an empty array hands a window back as it is: its ToArray and ToList are not those of two sources.
    private static bool HandsAWindowBack(ChainShape shape, int stage) =>
        shape.Plan.Stages[stage].OperandRoot == RootKind.Array
        && shape.Plan.Terminal.Kind is TerminalKind.ToArray or TerminalKind.ToList
        && shape.State is { IsWrapper: true, Window: not null };

    public static IEnumerable<CsStatement> Terminal(
        ChainShape shape,
        Func<int, CsExpression> holder,
        IEnumerable<CsStatement> released)
    {
        if (shape.Plan.Opening is { } opening)
        {
            yield return Unwalked(
                shape,
                opening,
                [
                    Cs.Var(Prefix, Rebuilt(shape, shape.TerminalIndex, holder, Opened(shape, opening))),
                    .. released,
                    Cs.Return(StandDown.Called(shape, Cs.Id(Prefix))),
                ]);
        }

        if (!shape.AsksParts || !MayPassTheRange(shape))
        {
            yield break;
        }

        var root = Arithmetic.Converted("long", DeadSkip.RootLength(shape));
        var stages = Enumerable.Range(0, shape.TerminalIndex).ToList();
        var parts = stages.Where(shape.IsSequence).Select(link => WrappedTerminal.OperandLength(shape, link))
            .Append(Cs.Literal(stages.Count(shape.IsItem)));
        var most = parts.Aggregate(root, Arithmetic.Sum);
        yield return Cs.If(
            Cs.Binary(CsOperator.GreaterThan, most, Cs.Literal(int.MaxValue)),
            Cs.Body(
            [
                Cs.Var(Prefix, Rebuilt(shape, shape.TerminalIndex, holder)),
                .. released,
                Cs.Return(StandDown.Called(shape, Cs.Id(Prefix))),
            ]));
    }

    public static IEnumerable<CsStatement> Bare(ChainShape shape) => shape.Plan.Opening is { } opening
        ? [Unwalked(shape, opening, [Cs.Return(StandDown.Called(shape, Opened(shape, opening)))])]
        : [];

    private static CsStatement Unwalked(ChainShape shape, SourceCall opening, CsStatement[] handed)
    {
        var grid = DeadSkip.Held(shape);
        var large = Cs.Binary(CsOperator.GreaterThan, grid.Member("LongLength"), Cs.Literal(int.MaxValue));
        if (!opening.Shared)
        {
            return Cs.If(large, Cs.Body(handed));
        }

        var type = grid.Member("GetType").Call();
        var other = Cs.Binary(CsOperator.NotEqual, type, NodeFactory.TypeOf(shape.Root));
        return Cs.If(Cs.Binary(CsOperator.OrElse, other, large), Cs.Body(handed));
    }

    private static CsExpression Opened(ChainShape shape, SourceCall opening) =>
        StandDown.Opened(opening.Method, shape.SignatureText(0), DeadSkip.Held(shape));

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

    private static CsExpression Rebuilt(
        ChainShape owner,
        int links,
        Func<int, CsExpression> holder,
        CsExpression? root = null) =>
        Enumerable.Range(0, links).Where(link => !owner.Narrows(link)).Aggregate(
            root ?? Source(owner, holder(1)),
            (source, link) => StandDown.Called(
                owner,
                link,
                source,
                Held(owner, link, holder(owner.HolderLevel(link))),
                Rest(owner, link, holder(owner.HolderLevel(link)))));

    private static CsExpression[] Rest(ChainShape owner, int link, CsExpression holder) =>
    [
        .. Enumerable.Range(0, owner.Plan.Stages[link].Rest.Length)
            .Select(at => NodeFactory.NullForgiving(holder.Member(owner.RestField(link, at)))),
    ];

    private static CsExpression Source(ChainShape owner, CsExpression first) => owner.OverGenerated
        ? first.Member(ChainShape.SourceFieldName).Member(RootItems.Rebuilt).Call()
        : NodeFactory.NullForgiving(first.Member(ChainShape.SourceFieldName));

    private static CsExpression Held(ChainShape owner, int link, CsExpression holder) =>
        owner.IsGeneratedOperand(link)
            ? holder.Member(owner.Field(link)).Member(RootItems.Rebuilt).Call()
            : NodeFactory.NullForgiving(
                owner.Holds(link) ? holder.Member(owner.Field(link)) : NodeFactory.Default());
}
