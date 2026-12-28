using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The partition in the loop: skipped elements run the stages before it, and no element is read after the last taken.
internal static class SkipTakeLoop
{
    private const string Pending = "pending";
    private const string Remaining = "remaining";
    private const string Position = "position";

    public static IEnumerable<CsStatement> Stage(ChainShape shape, int stage) => Placed(shape)
        .Where(placed => placed.Stage == stage)
        .SelectMany(placed => shape.Stepped
            ? CountedDown(shape, placed.Group, placed.Here)
            : Counting(shape, placed.Group, placed.Suffix));

    public static IEnumerable<CsStatement> Counters(ChainShape shape) => Passing(shape)
        .Concat(Placed(shape).SelectMany(placed => Declared(shape, placed.Group, placed.Suffix, placed.Here)));

    public static IEnumerable<CsStatement> Passing(ChainShape shape)
    {
        foreach (var group in shape.SkipTakeGroups)
        {
            var places = shape.Places(group);
            for (var at = 0; at < places.Count - 1; at++)
            {
                var dead = DeadSkip.Dead(shape, places[at].Skips);
                var before = at == 0 ? null : Opened(group, places[at - 1]);
                yield return Cs.Local(Cs.Type("bool"), Open(group, places[at]), And(before, dead));
            }
        }
    }

    private static string Open(PartitionGroup group, SkipPlace place) => group.Named("open") + "At" + place.Stage;

    private static CsExpression Opened(PartitionGroup group, SkipPlace place) => Cs.Id(Open(group, place));

    public static CsExpression? Left(ChainShape shape, int behind = -1) => Placed(shape)
        .Where(placed => placed.Stage > behind && Holds(shape, placed.Group, OperatorKind.Take))
        .Where(placed => !shape.Stepped || placed.Stage == placed.Group.Position)
        .Select(placed => (CsExpression)(shape.Stepped
            ? Cs.Binary(CsOperator.GreaterThanOrEqual, CountState.Held(shape, placed.Group).Upper, Cs.Literal(0))
            : Cs.Binary(CsOperator.NotEqual, Cs.Id(placed.Group.Named(Remaining) + placed.Suffix), Cs.Literal(0))))
        .Aggregate((CsExpression?)null, And);

    private static CsExpression And(CsExpression? all, CsExpression one) =>
        all is null ? one : Cs.Binary(CsOperator.AndAlso, all, one);

    private static IEnumerable<(PartitionGroup Group, int Stage, string Suffix, CsExpression? Here)> Placed(
        ChainShape shape) =>
        from counts in shape.SkipTakeGroups
        let places = shape.Places(counts)
        from at in Enumerable.Range(0, places.Count)
        let suffix = places.Count == 1 ? string.Empty : "At" + places[at].Stage
        let place = places[at].Stage
        let stage = place == counts.Position ? SkippedWrapper.CountedFrom(shape, counts) : place
        select (counts, stage, suffix, Here(counts, places, at));

    private static CsExpression? Here(PartitionGroup group, IReadOnlyList<SkipPlace> places, int at)
    {
        var before = at == 0 ? null : Opened(group, places[at - 1]);
        return at == places.Count - 1
            ? before
            : And(before, Cs.Unary(CsOperator.Not, Opened(group, places[at])));
    }

    public static CsStatement[] Over(ChainShape shape, CsExpression left, List<CsStatement> body) =>
        shape.Plan.Root == RootKind.Array && shape.Upstream is null
            ? ByIndex(shape, left, body)
            : FusedLoop.ByEnumerator(shape, left, body);

    public static PartitionGroup? Delivering(ChainShape shape) => !shape.Stepped
        && shape.RangeLinks.Count == 0
        && Segment.Of(shape.Plan).Count == 1
        && shape.SkipTakeGroups.LastOrDefault() is { } last
        && Holds(shape, last, OperatorKind.Take)
        && shape.Places(last).Count == 1
        && last.Position < shape.Stages
        && Enumerable.Range(last.Position, shape.Stages - last.Position)
            .All(stage => OperatorTraits.KeepsTheCount(shape.Plan.Stages[stage].Operator))
            ? last
            : null;

    public static CsExpression Delivered(PartitionGroup group) =>
        Arithmetic.Difference(Whole(group), Cs.Id(group.Named(Remaining)));

    public static CsExpression Any(PartitionGroup group) =>
        Cs.Binary(CsOperator.NotEqual, Cs.Id(group.Named(Remaining)), Whole(group));

    private static CsExpression Whole(PartitionGroup group)
    {
        var upper = Cs.Id(group.Named(SkipTakeBounds.Upper));
        var width = Arithmetic.Difference(upper, Cs.Id(group.Named(SkipTakeBounds.Lower)));
        return Clamped(Arithmetic.Sum(width, Cs.Literal(1)));
    }

    private static IEnumerable<CsStatement> CountedDown(ChainShape shape, PartitionGroup group, CsExpression? here)
    {
        var (lower, upper) = CountState.Held(shape, group);
        var taken = Cs.Statement(Arithmetic.Previous(upper));
        if (Holds(shape, group, OperatorKind.Skip))
        {
            yield return Cs.If(
                And(here, Cs.Binary(CsOperator.NotEqual, lower, Cs.Literal(0))),
                Cs.Body(Cs.Statement(Arithmetic.Previous(lower)), taken, Cs.Continue()));
        }

        if (Holds(shape, group, OperatorKind.Take))
        {
            yield return here is null ? taken : Cs.If(here, Cs.Body(taken));
        }
    }

    private static IEnumerable<CsStatement> Counting(ChainShape shape, PartitionGroup group, string suffix)
    {
        if (Holds(shape, group, OperatorKind.Skip))
        {
            var pending = Cs.Id(group.Named(Pending) + suffix);
            yield return Cs.If(
                Cs.Binary(CsOperator.NotEqual, pending, Cs.Literal(0)),
                Cs.Body(Cs.Statement(Arithmetic.Previous(pending)), Cs.Continue()));
        }

        if (Holds(shape, group, OperatorKind.Take))
        {
            yield return Cs.Statement(Arithmetic.Previous(Cs.Id(group.Named(Remaining) + suffix)));
        }
    }

    private static IEnumerable<CsStatement> Declared(
        ChainShape shape,
        PartitionGroup group,
        string suffix,
        CsExpression? here)
    {
        CsExpression Chosen(CsExpression value, int otherwise) =>
            here is null ? value : NodeFactory.Conditional(here, value, Cs.Literal(otherwise));

        var lower = Cs.Id(group.Named(SkipTakeBounds.Lower));
        if (Holds(shape, group, OperatorKind.Skip))
        {
            yield return shape.Plan.Root is RootKind.Array or RootKind.List
                ? NodeFactory.Int(group.Named(Pending) + suffix, Chosen(Clamped(lower), 0))
                : Cs.Local(Cs.Type("long"), group.Named(Pending) + suffix, Chosen(lower, 0));
        }

        if (Holds(shape, group, OperatorKind.Take))
        {
            yield return NodeFactory.Int(group.Named(Remaining) + suffix, Chosen(Whole(group), int.MaxValue));
        }
    }

    private static bool Holds(ChainShape shape, PartitionGroup group, OperatorKind op) =>
        group.Links.Any(link => shape.Cuts(link, op));

    private static CsStatement[] ByIndex(ChainShape shape, CsExpression left, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(Position);
        var read = Read(shape, NodeFactory.Index(items, position));
        var inside = Cs.Binary(CsOperator.LessThan, position, items.Member("Length"));
        var step = new Values<CsExpression>([Arithmetic.Next(position)]);
        var more = Cs.Binary(CsOperator.AndAlso, left, inside);
        var walked = Cs.Body(ZipForm.Read(read, body));
        return [Cs.For(NodeFactory.Counter(Position, Cs.Literal(0)), more, step, walked)];
    }

    private static CsStatement Read(ChainShape shape, CsExpression element) =>
        Cs.Local(shape.Element(0), FusedLoop.Item, element);

    private static CsExpression Clamped(CsExpression value)
    {
        var smaller = NodeFactory.TypeReference(Cs.Type("global::System.Math")).Member("Min");
        return Arithmetic.Narrowed(smaller.Call(value, Cs.Literal(int.MaxValue)));
    }
}
