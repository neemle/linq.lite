using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Past the bound on bodies the bounds are kept at the links: a range from the end starts them again in long.
internal static class RangeState
{
    public static IEnumerable<CsStatement> Narrowed(
        ChainShape shape,
        ChainShape owner,
        int stage,
        string argument,
        CsExpression chain)
    {
        var group = shape.GroupOf(stage);
        var fields = Fields.Of(group, CountState.Reached(owner, chain, owner.HolderLevel(group.Position)));
        if (stage == group.Position)
        {
            foreach (var statement in Begun(group, fields))
            {
                yield return statement;
            }
        }

        var steps = RangeBounds.Steps(shape, stage, Cs.Id(argument)).ToList();
        CsStatement[] applied =
        [
            .. steps.Select((step, at) => Applied(
                shape,
                owner,
                (stage, chain),
                step,
                stage > 0 && at == steps.Count - 1 && step.Operator == OperatorKind.Skip)),
        ];
        if (!shape.IsRange(stage))
        {
            foreach (var statement in applied)
            {
                yield return statement;
            }

            yield break;
        }

        CsStatement[] again =
        [
            .. group.Window ? [Set(fields.Ended, Cs.Literal(true))] : (CsStatement[])[],
            Set(fields.Below, Cs.Literal(0L)),
            Set(fields.Above, Cs.Literal(long.MaxValue)),
        ];
        yield return Cs.If(RangeBounds.FromEnd(Cs.Id(argument)), Cs.Body(again), Cs.Block(applied));
    }

    private static IEnumerable<CsStatement> Begun(PartitionGroup group, Fields fields)
    {
        yield return Set(fields.Lower, group.Window ? Cs.Literal(0) : Cs.Literal(0L));
        yield return Set(fields.Upper, group.Window ? Cs.Literal(int.MaxValue) : Cs.Literal(long.MaxValue));
        if (!group.Window)
        {
            yield break;
        }

        yield return Set(fields.Below, Cs.Literal(0L));
        yield return Set(fields.Above, Cs.Literal(long.MaxValue));
        yield return Set(fields.Ended, Cs.Literal(false));
    }

    // One Take or Skip of a link: a Skip that is past what a Take left ends the chain where System.Linq ends it.
    private static CsStatement Applied(
        ChainShape shape,
        ChainShape owner,
        (int Stage, CsExpression Chain) link,
        (OperatorKind Operator, CsExpression Count) step,
        bool tested)
    {
        var (stage, chain) = link;
        var group = shape.GroupOf(stage);
        var fields = Fields.Of(group, CountState.Reached(owner, chain, owner.HolderLevel(group.Position)));
        CsStatement Done(CsExpression call) => tested
            ? Cs.If(Cs.Unary(CsOperator.Not, call), CountState.Collapsed(shape, owner, stage, chain))
            : Cs.Statement(call);
        var narrowed = Done(SkipTakeBounds.Narrow((fields.Below, fields.Above), step.Operator, step.Count));
        if (!group.Window)
        {
            return narrowed;
        }

        var source = NodeFactory.NullForgiving(
            CountState.Reached(owner, chain, 1).Member(ChainShape.SourceFieldName));
        var windowed = Done(WindowBounds.Narrow(
            shape, step.Operator, (fields.Lower, fields.Upper, step.Count), source.Member("Length")));
        return Cs.If(fields.Ended, Cs.Body(narrowed), Cs.Block(windowed));
    }

    private static CsStatement Set(CsExpression field, CsExpression value) =>
        Cs.Statement(Cs.Assign(field, value));

    // Lower and Upper are the window's int bounds; a group behind a filter has long bounds alone.
    private sealed record Fields(
        CsExpression Lower,
        CsExpression Upper,
        CsExpression Below,
        CsExpression Above,
        CsExpression Ended)
    {
        public static Fields Of(PartitionGroup group, CsExpression holder)
        {
            CsExpression Held(string name) => holder.Member("_" + name);
            var lower = Held(group.Named(CountState.Lower));
            var upper = Held(group.Named(CountState.Upper));
            return new Fields(
                lower,
                upper,
                group.Window ? Held(CountState.Below) : lower,
                group.Window ? Held(CountState.Above) : upper,
                Held(CountState.Ended));
        }
    }
}
