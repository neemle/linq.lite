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
    public const string Below = "below";
    public const string Above = "above";
    public const string Ended = "ended";

    private const string Live = "live";
    private const int Word = 30;

    private static readonly HashSet<TerminalEmission> LowerAlone =
    [
        TerminalEmission.AnyCheapLength,
        TerminalEmission.FirstFound,
        TerminalEmission.FirstOrDefaultFound,
        TerminalEmission.SkipTakeCount,
        TerminalEmission.SkipTakeAny,
        TerminalEmission.SkipTakeFirst,
        TerminalEmission.SkipTakeFirstOrDefault,
        TerminalEmission.IteratorSelectAny,
        TerminalEmission.IteratorSelectFirst,
        TerminalEmission.IteratorSelectFirstOrDefault,
    ];

    public static IEnumerable<(CsType Type, string Name)> Fields(ChainShape owner) =>
        Values(owner).Where(value => Owns(owner, value.Stage)).Select(value => (value.Type, "_" + value.Name));

    public static bool Narrows(ChainShape shape, int stage) =>
        Skips(shape, stage)
        || shape.GroupOf(stage) is var group && (ReadsUpper(shape, group)
            || group.Links.Any(link => link > stage && Skips(shape, link)));

    private static bool KeepsUpper(ChainShape shape, PartitionGroup group) => ReadsUpper(shape, group)
        || group.Links.Any(link => !Skips(shape, link) && Narrows(shape, link));

    // The terminal has the upper bound of a group only here; without it nothing but the lower bound can be tested.
    public static bool DeclaresUpper(ChainShape shape, PartitionGroup group) =>
        shape.AsWritten || ReadsUpper(shape, group);

    private static bool ReadsUpper(ChainShape shape, PartitionGroup group) =>
        shape.Stepped || shape.UppersRead.Contains(group.Number);

    public static HashSet<int> UppersRead(ChainShape shape) =>
        [.. DeadSkip.Leaves(shape).SelectMany(leaf => leaf.Groups.Where(group => LoopsTo(leaf, group)))
            .Select(group => group.Number)];

    private static bool LoopsTo(ChainShape leaf, PartitionGroup group) => leaf.Groups[^1].Number != group.Number
        || !(leaf.IsWindow || leaf.IsSkipTake || leaf.IsIteratorSelect)
        || !LowerAlone.Contains(leaf.Emission!.Value);

    public static IEnumerable<CsStatement> Copied(
        ChainShape prefix,
        Func<int, CsExpression> holder,
        CsExpression chain) => Values(prefix)
        .Where(value => value.Stage < prefix.Stages)
        .Select(value => Cs.Statement(Cs.Assign(
            chain.Member("_" + value.Name),
            holder(prefix.HolderLevel(value.Stage)).Member("_" + value.Name))));

    public static IEnumerable<CsStatement> Loaded(ChainShape shape, Func<int, CsExpression> holder) =>
        Values(shape).Where(value => !shape.AsWritten && (shape.Stepped
                ? value.Name.StartsWith(Live, StringComparison.Ordinal)
                : !Unread(shape, value.Name)))
            .Select(value => Cs.Local(
                value.Type, value.Name, holder(shape.HolderLevel(value.Stage)).Member("_" + value.Name)));

    public static IEnumerable<CsStatement> Uncut(ChainShape shape, int end, Func<int, CsExpression> holder) =>
        Values(shape).Where(value => value.Stage < end)
            .Select(value => Cs.Statement(Cs.Assign(
                holder(shape.HolderLevel(value.Stage)).Member("_" + value.Name), Uncutting(shape, value.Name))));

    private static CsExpression Uncutting(ChainShape shape, string name)
    {
        if (shape.Groups.FirstOrDefault(group => group.Named(Upper) == name) is { } bounded)
        {
            return Unbounded(bounded);
        }

        return shape.Groups.Any(group => !group.Window && group.Named(Lower) == name)
            ? Cs.Literal(0L)
            : Cs.Literal(0);
    }

    public static CsExpression Dead(ChainShape shape, IReadOnlyList<int> run)
    {
        if (Whole(shape, run) is { } group)
        {
            return Cs.Binary(CsOperator.Equal, Cs.Id(group.Named(Lower)), Cs.Literal(0));
        }

        var at = Runs(shape).IndexOf(Text(run));
        var live = Cs.Binary(CsOperator.BitwiseAnd, Cs.Id(Named(at / Word)), Cs.Literal(1 << (at % Word)));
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
        var keepsUpper = KeepsUpper(shape, group);
        var count = Cs.Id(argument);
        IEnumerable<CsStatement> started = stage == group.Position
            ? Started(group, lower, keepsUpper ? upper : null)
            : [];
        CsStatement[] before = [.. started, .. Counted(shape, owner, stage, count, chain)];
        if (!Narrows(shape, stage))
        {
            return before;
        }

        var source = NodeFactory.NullForgiving(Reached(owner, chain, 1).Member(ChainShape.SourceFieldName));
        var bounds = (lower, keepsUpper ? upper : Unbounded(group), count);
        var kept = group.Window
            ? WindowBounds.Narrow(shape, stage, bounds, source.Member("Length"))
            : SkipTakeBounds.Narrow(shape, stage, bounds);
        var narrowed = stage > 0 && shape.MayCollapse(stage) && Skips(shape, stage)
            ? Cs.If(Cs.Unary(CsOperator.Not, kept), Collapsed(shape, owner, stage, chain))
            : Cs.Statement(kept);
        return [.. before, narrowed];
    }

    private static IEnumerable<CsStatement> Started(PartitionGroup group, CsExpression lower, CsExpression? upper)
    {
        yield return Cs.Statement(Cs.Assign(lower, group.Window ? Cs.Literal(0) : Cs.Literal(0L)));
        if (upper is not null)
        {
            yield return Cs.Statement(Cs.Assign(upper, Unbounded(group)));
        }
    }

    private static CsExpression Unbounded(PartitionGroup group) =>
        group.Window ? Cs.Literal(int.MaxValue) : Cs.Literal(long.MaxValue);

    private static bool Skips(ChainShape shape, int stage) =>
        shape.Plan.Stages[stage].Operator == OperatorKind.Skip;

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
        foreach (var (name, first, runs) in Words(shape))
        {
            var bits = Enumerable.Range(0, runs.Count).Where(run => runs[run].Contains(stage)).Sum(run => 1 << run);
            if (bits == 0)
            {
                continue;
            }

            var live = Reached(owner, chain, owner.HolderLevel(first)).Member("_" + name);
            var passed = NodeFactory.Conditional(
                Cs.Binary(CsOperator.GreaterThan, count, Cs.Literal(0)), Cs.Literal(bits), Cs.Literal(0));
            yield return Cs.Statement(Cs.Assign(
                live, stage == first ? passed : Cs.Binary(CsOperator.BitwiseOr, live, passed)));
        }
    }

    public static CsExpression Reached(ChainShape owner, CsExpression chain, int level) =>
        Enumerable.Range(level, owner.Level - level).Aggregate(
            chain, (reached, _) => NodeFactory.NullForgiving(reached.Member(StepClass.Previous)));

    private static IEnumerable<(int Stage, CsType Type, string Name)> Values(ChainShape shape)
    {
        if (shape.AsWritten)
        {
            return shape.Uniform ? shape.Groups.SelectMany(Ranged) : [];
        }

        return shape.Groups.SelectMany(group => Bounds(group, KeepsUpper(shape, group)))
            .Concat(Words(shape).Select(word => (word.First, Cs.Type("int"), word.Name)));
    }

    private static IEnumerable<(int Stage, CsType Type, string Name)> Bounds(PartitionGroup group, bool upper)
    {
        var type = Cs.Type(group.Window ? "int" : "long");
        yield return (group.Position, type, group.Named(Lower));
        if (upper)
        {
            yield return (group.Position, type, group.Named(Upper));
        }
    }

    private static IEnumerable<(int Stage, CsType Type, string Name)> Ranged(PartitionGroup group) => group.Window
        ? Bounds(group, true)
            .Append((group.Position, Cs.Type("long"), Below))
            .Append((group.Position, Cs.Type("long"), Above))
            .Append((group.Position, Cs.Type("bool"), Ended))
        : Bounds(group, true);

    private static bool Unread(ChainShape shape, string name) =>
        shape.Groups.Any(group => group.Named(Upper) == name && !ReadsUpper(shape, group));

    private static bool Owns(ChainShape owner, int stage) => stage >= owner.FirstStage && stage < owner.Stages;

    private static PartitionGroup? Whole(ChainShape shape, IReadOnlyList<int> run) =>
        shape.Stepped || shape.DeadSkips is null
            ? null
            : shape.Groups.FirstOrDefault(group => group.Links.SequenceEqual(run));

    private static List<string> Runs(ChainShape shape) => shape.DeadSkips is { } tree
        ? [.. tree.Runs().Where(run => Whole(shape, run) is null).Select(Text).Distinct()]
        :
        [
            .. PartitionGroup.Of(shape.Plan).SelectMany(group => SkipPlace.Of(shape.Plan, group))
                .Where(place => place.Skips.Count > 0)
                .Select(place => Text(place.Skips)),
        ];

    private static IEnumerable<(string Name, int First, IReadOnlyList<int[]> Runs)> Words(ChainShape shape) =>
        Runs(shape).Select(run => run.Split(',').Select(int.Parse).ToArray())
            .Select((run, at) => (Run: run, Word: at / Word))
            .GroupBy(pair => pair.Word, pair => pair.Run)
            .Select(word => (Named(word.Key), word.Min(run => run[0]), (IReadOnlyList<int[]>)[.. word]));

    private static string Named(int word) => word == 0 ? Live : Live + word;

    private static string Text(IReadOnlyList<int> run) => string.Join(",", run);
}
