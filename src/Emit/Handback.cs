using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Back to System.Linq by calling the links again: an empty-array Concat behind a window or before a Last.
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
        if (!listed
            && (unshown || Deferred(shape, stage) || EmptyOperand.Walked(shape, stage)
                || EmptyOperand.Chooses(shape, stage)))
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
                Cs.Local(
                    Replayed(owner, stage, false),
                    Prefix,
                    Rebuilt(owner, stage, level => CarrierRelease.Holder(owner, chain, level, Level))),
                .. CarrierRelease.Statements(owner, chain),
                Cs.Return(listed ? StandDown.Called(shape, stage, prefix, second) : prefix),
            ]));
    }

    public static bool HandsAWindowBack(ChainShape shape, int stage) =>
        (shape.Plan.Stages[stage].OperandRoot == RootKind.Array || shape.IsGeneratedOperand(stage))
        && shape.Plan.Terminal.Kind is TerminalKind.ToArray or TerminalKind.ToList
        && Ending(shape.State) is { IsWrapper: true, Window: not null };

    private static UnitState? Ending(UnitState? state) =>
        state is { Kind: UnitKind.IEnumerableSkipTake } ? state.Source : state;

    private static bool Deferred(ChainShape shape, int stage) => shape.Plan.Stages[stage].OperandRoot == RootKind.Array
        && HandsAWindowBack(shape, stage) && shape.Plan.Opening is null
        && shape is { Compact: false, Stepped: false, Layered: false, SizeOptimised.Terminal: null }
        && !EmptyOperand.Walked(shape, stage) && !EmptyOperand.Chooses(shape, stage);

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
                    Cs.Local(
                        Replayed(shape, shape.TerminalIndex, true),
                        Prefix,
                        Rebuilt(shape, shape.TerminalIndex, holder, Opened(shape, opening))),
                    .. released,
                    Cs.Return(StandDown.Called(shape, Cs.Id(Prefix))),
                ]);
        }

        var tests = shape.AsksParts ? Leaving(shape) : [];
        if (tests.Count == 0)
        {
            yield break;
        }

        yield return Cs.If(
            tests.Aggregate((any, one) => Cs.Binary(CsOperator.OrElse, any, one)),
            Cs.Body(
            [
                Cs.Local(
                    Replayed(shape, shape.TerminalIndex, false),
                    Prefix,
                    Rebuilt(shape, shape.TerminalIndex, holder)),
                .. released,
                Cs.Return(StandDown.Called(shape, Cs.Id(Prefix))),
            ]));
    }

    private static List<CsExpression> Leaving(ChainShape shape)
    {
        var stages = Enumerable.Range(0, shape.TerminalIndex).ToList();
        List<CsExpression> tests =
        [
            .. stages.Where(link => shape.IsSequence(link) && Deferred(shape, link)).Select(link => Cs.Binary(
                CsOperator.Equal, Cs.Id(shape.Local(link)).Member("Length"), Cs.Literal(0))),
        ];
        if (EmptiedHead(shape, stages) is { } emptied)
        {
            tests.Add(emptied);
        }

        if (MayPassTheRange(shape))
        {
            var root = Arithmetic.Converted("long", DeadSkip.RootLength(shape));
            var parts = stages.Where(shape.IsSequence).Select(link => WrappedTerminal.OperandLength(shape, link))
                .Append(Cs.Literal(stages.Count(shape.IsItem)));
            var most = parts.Aggregate(root, Arithmetic.Sum);
            tests.Add(Cs.Binary(CsOperator.GreaterThan, most, Cs.Literal(int.MaxValue)));
        }

        return tests;
    }

    private static CsExpression? EmptiedHead(ChainShape shape, List<int> stages)
    {
        var tail = stages.FindLastIndex(stage => !shape.IsSequence(stage)) + 1;
        var head = stages.Take(tail).ToList();
        if (shape.Plan.Terminal.Kind is not (TerminalKind.LastPredicate or TerminalKind.LastOrDefaultPredicate)
            || shape is not { Plan.Root: RootKind.Array, FirstWrapper: 0 }
            || tail == 0 || tail == stages.Count || head.Exists(stage => !Keeps(shape, stage)))
        {
            return null;
        }

        return head.Where(shape.IsSequence).Aggregate(
            (CsExpression)Cs.Binary(CsOperator.Equal, DeadSkip.RootLength(shape), Cs.Literal(0)),
            (all, link) => Cs.Binary(CsOperator.AndAlso, all, Cs.Binary(
                CsOperator.Equal, Cs.Id(shape.Local(link)).Member("Length"), Cs.Literal(0))));
    }

    private static bool Keeps(ChainShape shape, int stage) => shape.IsSequence(stage)
        ? shape.Plan.Stages[stage].OperandRoot == RootKind.Array
        : !shape.IsItem(stage);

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
            (source, link) => HandedStart.Replayed(owner, link, holder(owner.HolderLevel(link)), StandDown.Called(
                owner,
                link,
                source,
                Held(owner, link, holder(owner.HolderLevel(link))),
                Rest(owner, link, holder(owner.HolderLevel(link))))));

    private static CsType Replayed(ChainShape owner, int links, bool opened)
    {
        var last = Enumerable.Range(0, links).Where(link => !owner.Narrows(link)).DefaultIfEmpty(-1).Last();
        if (last < 0)
        {
            return opened || owner.OverGenerated ? Sequence(owner.SignatureText(0)) : owner.Root;
        }

        var op = owner.Plan.Stages[last].Operator;
        return OperatorTraits.Orders(op) ? owner.Yield(last)
            : Sequence(OperatorTraits.Maps(op) ? owner.SignatureText(last + 1) : owner.ConsumedText(last));
    }

    private static CsType Sequence(string element) => Cs.Generic("IEnumerable", TypeText.Parse(element));

    private static CsExpression[] Rest(ChainShape owner, int link, CsExpression holder) =>
    [
        .. Enumerable.Range(0, owner.Plan.Stages[link].Rest.Length)
            .Select(at => NodeFactory.NullForgiving(holder.Member(owner.RestField(link, at)))),
    ];

    private static CsExpression Source(ChainShape owner, CsExpression first) => owner.OverGenerated
        ? first.Member(ChainShape.SourceFieldName).Member(RootItems.Rebuilt).Call()
        : HandedStart.Whole(
            owner, 0, owner.Plan.Root == RootKind.Array, first.Member(ChainShape.SourceFieldName));

    private static CsExpression Held(ChainShape owner, int link, CsExpression holder) =>
        owner.IsGeneratedOperand(link)
            ? holder.Member(owner.Field(link)).Member(RootItems.Rebuilt).Call()
            : owner.Holds(link)
            ? HandedStart.Whole(
                owner, link, owner.Plan.Stages[link].OperandRoot == RootKind.Array, holder.Member(owner.Field(link)))
            : NodeFactory.NullForgiving(NodeFactory.Default());
}
