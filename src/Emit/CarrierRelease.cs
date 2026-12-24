using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class CarrierRelease
{
    private const string Held = "held";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression chain) =>
        shape.Level > 1 && !shape.Steps
            ? Flattened(shape, chain, shape.RootPutSlot)
            : Direct(shape, chain, shape.RootPutSlot);

    public static IEnumerable<CsStatement> Whole(ChainShape shape, CsExpression chain, CsExpression slot) =>
        shape.Level > 1 && shape.Upstream is null
            ? Flattened(shape, chain, slot)
            : Direct(shape, chain, slot);

    private static IEnumerable<CsStatement> Flattened(ChainShape shape, CsExpression chain, CsExpression slot) =>
        [.. Walk(shape, chain, Held), .. Flatten(shape, level => Holder(shape, chain, level, Held), slot)];

    public static IEnumerable<CsStatement> Walk(ChainShape shape, CsExpression chain, string name)
    {
        for (var level = shape.Level - 1; level >= 1; level--)
        {
            var previous = NodeFactory.NullForgiving(Holder(shape, chain, level + 1, name).Member(StepClass.Previous));
            yield return Cs.Var(name + level, previous);
        }
    }

    public static CsExpression Holder(ChainShape shape, CsExpression chain, int level, string name) =>
        level == shape.Level ? chain : Cs.Id(name + level);

    public static IEnumerable<CsStatement> Flatten(ChainShape shape, Func<int, CsExpression> holder) =>
        Flatten(shape, holder, shape.RootPutSlot);

    public static IEnumerable<CsStatement> Flatten(
        ChainShape shape,
        Func<int, CsExpression> holder,
        CsExpression slot)
    {
        foreach (var carrier in shape.Objects.Take(shape.Level).Reverse())
        {
            foreach (var statement in Fields(carrier, holder(carrier.Level)))
            {
                yield return statement;
            }
        }

        yield return SlotStripes.Release(slot, holder(1));
    }

    private static IEnumerable<CsStatement> Direct(ChainShape shape, CsExpression chain, CsExpression slot)
    {
        if (shape is { Level: 1, Upstream: not null })
        {
            var part = chain.Member(ChainShape.SourceFieldName);
            yield return Cs.If(
                Cs.Binary(CsOperator.NotEqual, part, Cs.Literal(null)),
                Cs.Body(Cs.Statement(part.Member(StepClass.Release).Call())));
        }

        foreach (var statement in Fields(shape, chain))
        {
            yield return statement;
        }

        if (shape.Level == 1)
        {
            yield return SlotStripes.Release(slot, chain);
            yield break;
        }

        var previous = NodeFactory.NullForgiving(chain.Member(StepClass.Previous));
        yield return Cs.Statement(previous.Member(StepClass.Release).Call());
    }

    private static IEnumerable<CsStatement> Fields(ChainShape shape, CsExpression chain)
    {
        if (shape.Level == 1)
        {
            yield return Cs.Statement(Cs.Assign(chain.Member(ChainShape.SourceFieldName), Cs.Literal(null)));
        }

        foreach (var statement in shape.HoldsTheCursor ? SteppedForm.Cleared(shape, chain) : [])
        {
            yield return statement;
        }

        // A count is an int that keeps nothing alive; it is written again before it is read.
        for (var stage = shape.FirstStage; stage < shape.Stages; stage++)
        {
            if (!shape.Counted(stage) && shape.Holds(stage))
            {
                var none = shape.IsDelegate(stage) || shape.IsSequence(stage)
                    ? Cs.Literal(null)
                    : NodeFactory.NullForgiving(NodeFactory.Default());
                yield return Cs.Statement(Cs.Assign(chain.Member(shape.Field(stage)), none));
            }
        }
    }
}
