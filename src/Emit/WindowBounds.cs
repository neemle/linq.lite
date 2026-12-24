using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Window bounds folded from the counts by the reference's int tests, which wrap: unchecked for any consumer setting.
internal static class WindowBounds
{
    public const string Min = CountState.Lower;
    public const string Max = CountState.Upper;

    private const string ClassName = "WindowBounds";
    private const string Count = "count";
    private const string First = "first";
    private const string Last = "last";
    private const string Length = "length";
    private const string Below = "below";
    private const string Above = "above";
    private const string Ended = "ended";

    public static IEnumerable<CsTypeDeclaration> Declarations(ChainShape shape)
    {
        if (shape.WindowGroup is not { } group)
        {
            yield break;
        }

        var type = Cs.Document(Emitter.Version).Class(ClassName).Modifier("file").Static();
        var measured = Measured(shape);
        if (group.Links.Any(link => shape.Cuts(link, OperatorKind.Skip)))
        {
            type = Skip(type, measured);
        }

        if (group.Links.Any(link => shape.Cuts(link, OperatorKind.Take)))
        {
            type = Take(type, measured);
        }

        yield return type.End().Build().Types[0];
    }

    public static bool Measured(ChainShape shape) =>
        shape.Plan.Root == RootKind.Array && shape.WindowGroup is not null && !shape.Counted(0);

    public static IEnumerable<CsStatement> Fold(
        ChainShape shape,
        IEnumerable<int> links,
        Func<int, CsExpression> held,
        CsExpression length)
    {
        yield return Cs.Var(Min, Cs.Literal(0));
        yield return Cs.Var(Max, Cs.Literal(int.MaxValue));
        foreach (var (op, count) in links.SelectMany(link => RangeBounds.Steps(shape, link, held(link))))
        {
            yield return Cs.Statement(Narrow(shape, op, (Cs.Id(Min), Cs.Id(Max), count), length));
        }
    }

    public static CsStatement EmptyTake(ChainShape shape, int stage, string argument) => Cs.If(
        Nothing(argument),
        Cs.Body(Cs.Return(EmptyArray.Result(shape, stage))));

    public static CsExpression Narrow(
        ChainShape shape,
        int stage,
        (CsExpression Lower, CsExpression Upper, CsExpression Count) held,
        CsExpression length) => Narrow(shape, shape.Plan.Stages[stage].Operator, held, length);

    public static IEnumerable<CsStatement> Collapsing(
        ChainShape shape,
        ChainShape owner,
        int stage,
        string argument,
        CsExpression chain)
    {
        CsStatement[] released =
            [.. CarrierRelease.Statements(owner, chain), Cs.Return(EmptyArray.Result(shape, stage))];
        if (shape.Plan.Stages[stage].Operator == OperatorKind.Take)
        {
            return [Cs.If(Nothing(argument), Cs.Body(released))];
        }

        CsExpression Held(int link) => link == stage
            ? Cs.Id(argument)
            : CarrierRelease.Holder(owner, chain, owner.HolderLevel(link), "level").Member(owner.Field(link));
        var source = CarrierRelease.Holder(owner, chain, 1, "level").Member(ChainShape.SourceFieldName);
        var length = NodeFactory.NullForgiving(source).Member("Length");
        if (shape.Uniform)
        {
            return Folded(shape, owner, stage, (argument, chain), released);
        }

        var tested = RangeBounds.Tested(shape, stage, 0, Held, plan => Decides(plan, stage)
            ? Folding(plan, stage, Held, length, released)
            : []);
        CsStatement[] folded = tested.Length == 0
            ? []
            : [.. CarrierRelease.Walk(owner, chain, "level"), .. tested];
        return !shape.IsRange(stage) ? folded
            : folded.Length == 0 ? [RangeBounds.EmptyAtTheLink(argument, released)]
            : [RangeBounds.EmptyAtTheLink(argument, released), RangeBounds.FromTheStart(argument, folded)];
    }

    // Past the bound on bodies the test walks the group once: a range from the end starts it again in long bounds.
    private static CsStatement[] Folded(
        ChainShape shape,
        ChainShape owner,
        int stage,
        (string Argument, CsExpression Chain) link,
        CsStatement[] released)
    {
        var (argument, chain) = link;
        CsExpression Held(int at) => at == stage
            ? Cs.Id(argument)
            : CarrierRelease.Holder(owner, chain, owner.HolderLevel(at), "level").Member(owner.Field(at));
        var source = CarrierRelease.Holder(owner, chain, 1, "level").Member(ChainShape.SourceFieldName);
        var group = shape.GroupOf(stage);
        List<CsStatement> folded = [.. CarrierRelease.Walk(owner, chain, "level")];
        var long_ = (Cs.Id(Below), Cs.Id(Above));
        folded.Add(Cs.Var(Below, Cs.Literal(0L)));
        folded.Add(Cs.Var(Above, Cs.Literal(long.MaxValue)));
        if (group.Window)
        {
            folded.Add(Cs.Var(Min, Cs.Literal(0)));
            folded.Add(Cs.Var(Max, Cs.Literal(int.MaxValue)));
            folded.Add(Cs.Var(Ended, Cs.Literal(false)));
        }

        var length = NodeFactory.NullForgiving(source).Member("Length");
        CsExpression Long((OperatorKind Operator, CsExpression Count) step) =>
            SkipTakeBounds.Narrow(long_, step.Operator, step.Count);
        CsExpression Short((OperatorKind Operator, CsExpression Count) step) =>
            Narrow(shape, step.Operator, (Cs.Id(Min), Cs.Id(Max), step.Count), length);
        CsStatement Applied((OperatorKind, CsExpression) step) => group.Window
            ? Cs.If(Cs.Id(Ended), Cs.Body(Cs.Statement(Long(step))), Cs.Block(Cs.Statement(Short(step))))
            : Cs.Statement(Long(step));

        foreach (var earlier in group.Links.Where(at => at < stage))
        {
            var steps = RangeBounds.Steps(shape, earlier, Held(earlier)).Select(Applied).ToArray();
            if (!shape.IsRange(earlier))
            {
                folded.AddRange(steps);
                continue;
            }

            CsStatement[] marked = group.Window ? [Cs.Statement(Cs.Assign(Cs.Id(Ended), Cs.Literal(true)))] : [];
            CsStatement[] ended =
            [
                .. marked,
                Cs.Statement(Cs.Assign(Cs.Id(Below), Cs.Literal(0L))),
                Cs.Statement(Cs.Assign(Cs.Id(Above), Cs.Literal(long.MaxValue))),
            ];
            folded.Add(Cs.If(RangeBounds.FromEnd(Held(earlier)), Cs.Body(ended), Cs.Block(steps)));
        }

        var last = RangeBounds.Steps(shape, stage, Held(stage)).ToList();
        folded.AddRange(last.SkipLast(1).Select(Applied));
        var within = group.Window
            ? NodeFactory.Conditional(Cs.Id(Ended), Long(last[^1]), Short(last[^1]))
            : Long(last[^1]);
        folded.Add(Cs.If(Cs.Unary(CsOperator.Not, within), Cs.Body(released)));
        return !shape.IsRange(stage)
            ? [.. folded]
            : [RangeBounds.EmptyAtTheLink(argument, released), RangeBounds.FromTheStart(argument, [.. folded])];
    }

    private static bool Decides(ChainShape plan, int stage)
    {
        var group = plan.GroupOf(stage);
        return plan.MayCollapse(stage)
            && (!plan.IsRange(stage) || group.Position < stage || (group.Window && Measured(plan)));
    }

    private static IEnumerable<CsStatement> Folding(
        ChainShape shape,
        int stage,
        Func<int, CsExpression> held,
        CsExpression length,
        CsStatement[] released)
    {
        var group = shape.GroupOf(stage);
        var earlier = group.Links.Where(link => link < stage);
        var folded = group.Window
            ? Fold(shape, earlier, held, length)
            : SkipTakeBounds.Fold(shape, group, earlier, held);
        foreach (var statement in folded)
        {
            yield return statement;
        }

        CsExpression Narrowed((OperatorKind Operator, CsExpression Count) step) => group.Window
            ? Narrow(shape, step.Operator, (Cs.Id(Min), Cs.Id(Max), step.Count), length)
            : SkipTakeBounds.Narrow(group, step.Operator, step.Count);
        var steps = RangeBounds.Steps(shape, stage, held(stage)).ToList();
        foreach (var step in steps.SkipLast(1))
        {
            yield return Cs.Statement(Narrowed(step));
        }

        yield return Cs.If(Cs.Unary(CsOperator.Not, Narrowed(steps[^1])), Cs.Body(released));
    }

    public static CsExpression Narrow(
        ChainShape shape,
        OperatorKind op,
        (CsExpression Lower, CsExpression Upper, CsExpression Count) held,
        CsExpression length)
    {
        CsExpression[] bounds = op == OperatorKind.Skip
            ? [NodeFactory.Ref(held.Lower), held.Upper, held.Count]
            : [held.Lower, NodeFactory.Ref(held.Upper), held.Count];
        CsExpression[] arguments = Measured(shape) ? [length, .. bounds] : bounds;
        return Cs.Id(ClassName).Member(op.ToString()).Call(arguments);
    }

    private static TypeBuilder<FileBuilder> Skip(TypeBuilder<FileBuilder> type, bool measured)
    {
        var first = Cs.Id(First);
        var sum = Cs.Binary(CsOperator.Add, Cs.Id(Min), Cs.Id(Count));
        var past = Cs.Binary(CsOperator.GreaterThan, NodeFactory.Unsigned(first), NodeFactory.Unsigned(Cs.Id(Max)));
        return Declared(type, nameof(OperatorKind.Skip), measured)
            .Parameter(Cs.Type("int"), Min, "ref")
            .Parameter(Cs.Type("int"), Max)
            .Parameter(Cs.Type("int"), Count)
            .Body(
            [
                Cs.If(Nothing(Count), Cs.Body(Cs.Return(Cs.Literal(true)))),
                .. Cutting(measured, false),
                Cs.Var(First, NodeFactory.Unchecked(sum)),
                Cs.If(past, Cs.Body(Cs.Return(Cs.Literal(false)))),
                Cs.Statement(Cs.Assign(Cs.Id(Min), first)),
                Cs.Return(Cs.Literal(true)),
            ])
            .End();
    }

    private static MethodBuilder<TypeBuilder<FileBuilder>> Declared(
        TypeBuilder<FileBuilder> type,
        string name,
        bool measured)
    {
        var method = type.Method(Cs.Type("bool"), name).Public().Static().Attribute(SiteBuilder.Inlined());
        return measured
            ? method.Parameter(Cs.Type("int"), Length)
            : method;
    }

    private static CsStatement[] Cutting(bool measured, bool keeps)
    {
        if (!measured)
        {
            return [];
        }

        var past = Cs.Binary(CsOperator.GreaterThanOrEqual, Cs.Id(Count), Cs.Id(Length));
        var bare = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.Equal, Cs.Id(Min), Cs.Literal(0)),
            Cs.Binary(CsOperator.Equal, Cs.Id(Max), Cs.Literal(int.MaxValue)));
        return [Cs.If(Cs.Binary(CsOperator.AndAlso, bare, past), Cs.Body(Cs.Return(Cs.Literal(keeps))))];
    }

    private static TypeBuilder<FileBuilder> Take(TypeBuilder<FileBuilder> type, bool measured)
    {
        var last = Cs.Id(Last);
        var sum = Cs.Binary(
            CsOperator.Subtract,
            Cs.Binary(CsOperator.Add, Cs.Id(Min), Cs.Id(Count)),
            Cs.Literal(1));
        var inside = Cs.Binary(CsOperator.LessThan, NodeFactory.Unsigned(last), NodeFactory.Unsigned(Cs.Id(Max)));
        return Declared(type, nameof(OperatorKind.Take), measured)
            .Parameter(Cs.Type("int"), Min)
            .Parameter(Cs.Type("int"), Max, "ref")
            .Parameter(Cs.Type("int"), Count)
            .Body(
            [
                Cs.If(Nothing(Count), Cs.Body(Cs.Return(Cs.Literal(false)))),
                .. Cutting(measured, true),
                Cs.Var(Last, NodeFactory.Unchecked(sum)),
                Cs.If(inside, Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Max), last)))),
                Cs.Return(Cs.Literal(true)),
            ])
            .End();
    }

    public static CsExpression Nothing(string count) =>
        Cs.Binary(CsOperator.LessThanOrEqual, Cs.Id(count), Cs.Literal(0));
}
