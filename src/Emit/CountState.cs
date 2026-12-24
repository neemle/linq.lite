using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The counts of a chain are no objects: each link folds its count into two bounds kept by the carrier before it.
internal static class CountState
{
    public const string Lower = "lower";
    public const string Upper = "upper";

    private const string Live = "live";

    public static IEnumerable<(CsType Type, string Name)> Fields(ChainShape owner) =>
        Values(owner).Where(value => Owns(owner, value.Stage)).Select(value => (value.Type, "_" + value.Name));

    public static IEnumerable<CsStatement> Copied(
        ChainShape prefix,
        Func<int, CsExpression> holder,
        CsExpression chain) => Values(prefix)
        .Where(value => value.Stage < prefix.Stages)
        .Select(value => Cs.Statement(Cs.Assign(
            chain.Member("_" + value.Name),
            holder(prefix.HolderLevel(value.Stage)).Member("_" + value.Name))));

    public static IEnumerable<CsStatement> Loaded(ChainShape shape, Func<int, CsExpression> holder) =>
        Values(shape).Where(value => !shape.Stepped || value.Name == Live).Select(value => Cs.Local(
            value.Type, value.Name, holder(shape.HolderLevel(value.Stage)).Member("_" + value.Name)));

    public static CsExpression Dead(ChainShape shape, IReadOnlyList<int> run)
    {
        if (Whole(shape, run) is { } group)
        {
            return Cs.Binary(CsOperator.Equal, Cs.Id(group.Named(Lower)), Cs.Literal(0));
        }

        var live = Cs.Binary(CsOperator.BitwiseAnd, Cs.Id(Live), Cs.Literal(1 << Runs(shape).IndexOf(Text(run))));
        return Cs.Binary(CsOperator.Equal, live, Cs.Literal(0));
    }

    public static IEnumerable<CsStatement> Narrowed(
        ChainShape shape,
        ChainShape owner,
        int stage,
        string argument,
        CsExpression chain)
    {
        var group = shape.GroupOf(stage);
        var held = Reached(owner, chain, owner.HolderLevel(group.Position));
        var (lower, upper) = (held.Member("_" + group.Named(Lower)), held.Member("_" + group.Named(Upper)));
        if (stage == group.Position)
        {
            yield return Cs.Statement(Cs.Assign(lower, group.Window ? Cs.Literal(0) : Cs.Literal(0L)));
            yield return Cs.Statement(
                Cs.Assign(upper, group.Window ? Cs.Literal(int.MaxValue) : Cs.Literal(long.MaxValue)));
        }

        var count = Cs.Id(argument);
        foreach (var statement in Counted(shape, owner, stage, count, chain))
        {
            yield return statement;
        }

        var source = NodeFactory.NullForgiving(Reached(owner, chain, 1).Member(ChainShape.SourceFieldName));
        var kept = group.Window
            ? WindowBounds.Narrow(shape, stage, (lower, upper, count), source.Member("Length"))
            : SkipTakeBounds.Narrow(shape, stage, (lower, upper, count));
        yield return stage > 0 && shape.MayCollapse(stage) && shape.Plan.Stages[stage].Operator == OperatorKind.Skip
            ? Cs.If(Cs.Unary(CsOperator.Not, kept), Collapsed(shape, owner, stage, chain))
            : Cs.Statement(kept);
    }

    public static (CsExpression Lower, CsExpression Upper) Held(ChainShape shape, PartitionGroup group)
    {
        var first = PartitionGroup.Of(shape.Plan).Single(whole => whole.Number == group.Number).Position;
        var holder = TerminalBuilder.Holder(shape, shape.HolderLevel(first));
        return (holder.Member("_" + group.Named(Lower)), holder.Member("_" + group.Named(Upper)));
    }

    public static CsBody Collapsed(ChainShape shape, ChainShape owner, int stage, CsExpression chain) =>
        Cs.Body([.. CarrierRelease.Statements(owner, chain), Cs.Return(EmptyArray.Result(shape, stage))]);

    private static IEnumerable<CsStatement> Counted(
        ChainShape shape,
        ChainShape owner,
        int stage,
        CsExpression count,
        CsExpression chain)
    {
        var runs = Runs(shape);
        var bits = Enumerable.Range(0, runs.Count)
            .Where(run => runs[run].Split(',').Contains(stage.ToString()))
            .Sum(run => 1 << run);
        if (bits == 0)
        {
            yield break;
        }

        var first = Tracked(shape).First();
        var live = Reached(owner, chain, owner.HolderLevel(first)).Member("_" + Live);
        var passed = NodeFactory.Conditional(
            Cs.Binary(CsOperator.GreaterThan, count, Cs.Literal(0)), Cs.Literal(bits), Cs.Literal(0));
        yield return Cs.Statement(Cs.Assign(
            live, stage == first ? passed : Cs.Binary(CsOperator.BitwiseOr, live, passed)));
    }

    private static CsExpression Reached(ChainShape owner, CsExpression chain, int level) =>
        Enumerable.Range(level, owner.Level - level).Aggregate(
            chain, (reached, _) => NodeFactory.NullForgiving(reached.Member(StepClass.Previous)));

    private static IEnumerable<(int Stage, CsType Type, string Name)> Values(ChainShape shape)
    {
        foreach (var group in shape.Groups)
        {
            var type = Cs.Type(group.Window ? "int" : "long");
            yield return (group.Position, type, group.Named(Lower));
            yield return (group.Position, type, group.Named(Upper));
        }

        foreach (var first in Tracked(shape).Take(1))
        {
            yield return (first, Cs.Type("int"), Live);
        }
    }

    private static bool Owns(ChainShape owner, int stage) => stage >= owner.FirstStage && stage < owner.Stages;

    private static PartitionGroup? Whole(ChainShape shape, IReadOnlyList<int> run) => shape.Stepped
        ? null
        : shape.Groups.FirstOrDefault(group => group.Links.SequenceEqual(run));

    private static List<string> Runs(ChainShape shape) =>
        [.. shape.DeadSkips.Runs().Where(run => Whole(shape, run) is null).Select(Text).Distinct()];

    private static IEnumerable<int> Tracked(ChainShape shape) =>
        Runs(shape).SelectMany(run => run.Split(',')).Select(int.Parse).Distinct().Order();

    private static string Text(IReadOnlyList<int> run) => string.Join(",", run);
}
