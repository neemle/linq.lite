using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Append or Prepend behind a filter or a cut gets the empty array System.Linq passed on: the carrier starts there.
internal static class EmptyStart
{
    private const string Empty = "empty";

    private const string Started = "started";

    // A chain with a Concat is left out: going back to System.Linq calls the links before the start again.
    public static bool Applies(ChainShape shape, int stage) => stage == shape.FirstWrapper
        && shape.IsItem(stage)
        && EmptyArray.OverArray(shape)
        && !shape.Layered
        && !shape.Plan.Stages.Any(one => one.ArgumentKind is ArgumentKind.Sequence or ArgumentKind.Range);

    // Any of selected items: over the empty array System.Linq counts the items and calls no selector, behind a
    // filter with elements it selects the first one. The carrier holds the empty array only when it started here.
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

    // Items and Selects only from the start on, so that the count of the items is the count of the whole; a Skip of
    // nothing hands on its source, so the arm of a dead-skip tree that dropped it is such a chain too.
    private static bool Selects(ChainShape shape, int first)
    {
        var after = Enumerable.Range(first, shape.Plan.Stages.Length - first)
            .Where(stage => !shape.Dropped(stage))
            .Select(stage => shape.Plan.Stages[stage])
            .ToList();
        return after.Any(one => OperatorTraits.Maps(one.Operator))
            && after.All(one => one.ArgumentKind == ArgumentKind.Item || OperatorTraits.Maps(one.Operator));
    }

    public static CsStatement Statement(
        ChainShape shape,
        int stage,
        CsExpression slot,
        System.Func<CsExpression, CsExpression> shared)
    {
        var empty = Cs.Id(Empty);
        var array = TypeSpelling.Leading(TypeSpelling.ArrayOf(TypeText.Parse(shape.SignatureText(stage))));
        var source = Cs.Id(shape.SourceName(stage));
        var found = Cs.Binary(
            CsOperator.AndAlso,
            NodeFactory.Is(source, Cs.DeclarationPattern(array, Empty)),
            Cs.Binary(CsOperator.Equal, empty.Member("Length"), Cs.Literal(0)));
        var input = Cs.Id(Named(shape.HolderLevel(stage - 1)));
        return Cs.If(found, Cs.Body([.. Starting(shape, stage, slot), Cs.Return(shared(input))]));
    }

    private static string Named(int level) => level == 1 ? Started : Started + level;

    // A long chain is one object per level: the levels up to the one the link is handed are linked as a link does.
    private static IEnumerable<CsStatement> Starting(ChainShape shape, int stage, CsExpression slot)
    {
        var started = Cs.Id(Started);
        var root = shape.RootLevel.Carrier;
        var taken = SlotStripes.Exchange(slot);
        yield return Cs.Local(root, Started, Cs.Binary(CsOperator.Coalesce, taken, NodeFactory.New(root)));
        yield return Cs.Statement(Cs.Assign(
            started.Member(ChainShape.SourceFieldName), EmptyArray.Result(shape, -1)));
        for (var level = 2; level <= shape.HolderLevel(stage - 1); level++)
        {
            foreach (var statement in Linked(shape.Objects[level - 1].Carrier, level))
            {
                yield return statement;
            }
        }

        // A count stays in the carrier after a release, and no earlier link writes it on this way.
        foreach (var link in Enumerable.Range(0, stage).Where(shape.Counted))
        {
            var holder = Cs.Id(Named(shape.HolderLevel(link)));
            var held = shape.Plan.Stages[link].Operator == OperatorKind.Take ? 1 : 0;
            yield return Cs.Statement(Cs.Assign(holder.Member(shape.Field(link)), Cs.Literal(held)));
        }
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
