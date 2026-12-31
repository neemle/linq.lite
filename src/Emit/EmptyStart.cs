using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Append or Prepend behind a filter starts a carrier on the empty array, counted cheaply, through Select too.
internal static class EmptyStart
{
    private const string Empty = "empty";

    private const string Started = "started";

    public static bool Applies(ChainShape shape, int stage) => stage == shape.FirstWrapper
        && shape.IsItem(stage)
        && EmptyArray.OverArray(shape)
        && !shape.Layered
        && !shape.Plan.Stages.Any(one => one.ArgumentKind is ArgumentKind.Sequence or ArgumentKind.Range)
        && !EndsUnselected(shape, stage);

    private static bool EndsUnselected(ChainShape shape, int first)
    {
        var after = shape.Plan.Stages.Skip(first).ToList();
        var selected = after.FindIndex(one => one.Operator == OperatorKind.Select);
        return shape.Plan.Terminal.Kind is TerminalKind.Last or TerminalKind.LastOrDefault
            && selected >= 0 && after.FindLastIndex(one => one.ArgumentKind == ArgumentKind.Item) > selected
            && after.Any(one => one.Operator == OperatorKind.Take);
    }

    public static CsExpression[] Capacity(ChainShape shape)
    {
        var first = shape.FirstWrapper;
        if (shape.Compact || shape.Upstream is not null || first <= 0 || !EmptyArray.Shortens(shape)
            || !shape.Plan.Stages.Skip(first).All(Collected))
        {
            return [];
        }

        var none = Cs.Binary(CsOperator.Equal, WrappedTerminal.Length(shape), Cs.Literal(0));
        var added = WrappedTerminal.Total(shape, Cs.Literal(0), link => WrappedTerminal.OperandLength(shape, link));
        return [NodeFactory.Conditional(none, added, Cs.Literal(0))];
    }

    private static bool Collected(Stage stage) => stage.ArgumentKind == ArgumentKind.Item
        || stage is { ArgumentKind: ArgumentKind.Sequence, OperandRoot: RootKind.Array or RootKind.List }
        || CountsCheaply(stage.Operator);

    public static IEnumerable<CsStatement> Counted(ChainShape shape, TerminalExit exit)
    {
        var first = shape.FirstWrapper;
        if (shape.Plan.Terminal.Kind != TerminalKind.Any || first < 0 || !Applies(shape, first)
            || shape.StateAt(first)!.CheapCount || !Selects(shape, first))
        {
            return [];
        }

        var none = Cs.Binary(CsOperator.Equal, DeadSkip.Length(shape), Cs.Literal(0));
        return [Cs.If(none, Cs.Body([.. exit.Answer(Cs.Literal(true))]))];
    }

    private static bool Selects(ChainShape shape, int first)
    {
        var after = Enumerable.Range(first, shape.Plan.Stages.Length - first)
            .Where(stage => !shape.Dropped(stage))
            .Select(stage => shape.Plan.Stages[stage])
            .ToList();
        return after.Any(one => OperatorTraits.Maps(one.Operator))
            && after.All(one => one.ArgumentKind == ArgumentKind.Item || CountsCheaply(one.Operator));
    }

    private static bool CountsCheaply(OperatorKind op) => OperatorTraits.Maps(op) && !OperatorTraits.Indexed(op);

    public static CsStatement Statement(
        ChainShape shape,
        int stage,
        CsExpression slot,
        System.Func<CsExpression, CsExpression> shared)
    {
        var empty = Cs.Id(Empty);
        var array = TypeSpelling.Leading(TypeSpelling.ArrayOf(TypeText.ErasedType(shape.SignatureText(stage))));
        var source = Cs.Id(shape.SourceName(stage));
        var found = Cs.Binary(
            CsOperator.AndAlso,
            NodeFactory.Is(source, Cs.DeclarationPattern(array, Empty)),
            Cs.Binary(CsOperator.Equal, empty.Member("Length"), Cs.Literal(0)));
        CsStatement[] starting = [.. Starting(shape, stage, slot, EmptyArray.Result(shape, -1))];
        return Cs.If(found, Cs.Body([.. starting, Cs.Return(shared(Holder(shape, stage - 1)))]));
    }

    public static CsExpression Holder(ChainShape shape, int link) => Cs.Id(Named(shape.HolderLevel(link)));

    private static string Named(int level) => level == 1 ? Started : Started + level;

    public static IEnumerable<CsStatement> Starting(
        ChainShape shape,
        int stage,
        CsExpression slot,
        CsExpression? source)
    {
        var started = Cs.Id(Started);
        var root = shape.RootLevel.Carrier;
        var taken = SlotStripes.Exchange(root, slot);
        yield return Cs.Local(root, Started, Cs.Binary(CsOperator.Coalesce, taken, NodeFactory.New(root)));
        if (source is not null)
        {
            yield return Cs.Statement(Cs.Assign(started.Member(ChainShape.SourceFieldName), source));
        }

        for (var level = 2; level <= shape.HolderLevel(stage - 1); level++)
        {
            foreach (var statement in Linked(shape.Objects[level - 1].Carrier, level))
            {
                yield return statement;
            }
        }

        foreach (var statement in Uncut(shape, stage))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Uncut(ChainShape shape, int stage)
    {
        CsExpression Holder(int level) => Cs.Id(Named(level));
        if (!shape.AsWritten)
        {
            return CountState.Uncut(shape, stage, Holder);
        }

        return Enumerable.Range(0, stage).Where(link => shape.Counted(link) && shape.Holds(link))
            .Select(link => Cs.Statement(Cs.Assign(
                Holder(shape.HolderLevel(link)).Member(shape.Field(link)),
                Cs.Literal(shape.Plan.Stages[link].Operator == OperatorKind.Take ? 1 : 0))));
    }

    private static IEnumerable<CsStatement> Linked(CsType carrier, int level)
    {
        var up = Cs.Id(Named(level - 1));
        var next = Cs.Id(Named(level));
        yield return Cs.Local(Cs.Nullable(carrier), Named(level), up.Member(StepClass.Spare));
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, next, Cs.Literal(null)),
            Cs.Body(
                Cs.Statement(Cs.Assign(next, NodeFactory.New(carrier))),
                Cs.Statement(Cs.Assign(next.Member(StepClass.Previous), up)),
                Cs.Statement(Cs.Assign(up.Member(StepClass.Spare), next))));
    }
}
