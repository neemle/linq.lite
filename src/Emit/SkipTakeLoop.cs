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

    public static IEnumerable<CsStatement> Counters(ChainShape shape) =>
        Placed(shape).SelectMany(placed => Declared(shape, placed.Group, placed.Suffix, placed.Here));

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
        select (counts, places[at].Stage, suffix, Here(shape, places, at));

    private static CsExpression? Here(ChainShape shape, IReadOnlyList<SkipPlace> places, int at)
    {
        var dead = places.Take(at).Select(place => CountState.Dead(shape, place.Skips))
            .Aggregate((CsExpression?)null, And);
        return at == places.Count - 1
            ? dead
            : And(dead, Cs.Unary(CsOperator.Not, CountState.Dead(shape, places[at].Skips)));
    }

    public static CsStatement[] Over(ChainShape shape, CsExpression left, List<CsStatement> body) =>
        shape.Plan.Root == RootKind.Array && shape.Upstream is null
            ? ByIndex(shape, left, body)
            : FusedLoop.ByEnumerator(shape, left, body);

    private static IEnumerable<CsStatement> CountedDown(ChainShape shape, PartitionGroup group, CsExpression? here)
    {
        var (lower, upper) = CountState.Held(shape, group);
        var taken = Cs.Statement(Cs.PostDecrement(upper));
        if (Holds(shape, group, OperatorKind.Skip))
        {
            yield return Cs.If(
                And(here, Cs.Binary(CsOperator.NotEqual, lower, Cs.Literal(0))),
                Cs.Body(Cs.Statement(Cs.PostDecrement(lower)), taken, Cs.Continue()));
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
                Cs.Body(Cs.Statement(Cs.PostDecrement(pending)), Cs.Continue()));
        }

        if (Holds(shape, group, OperatorKind.Take))
        {
            yield return Cs.Statement(Cs.PostDecrement(Cs.Id(group.Named(Remaining) + suffix)));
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
            yield return Cs.Var(group.Named(Pending) + suffix, Chosen(Clamped(lower), 0));
        }

        if (Holds(shape, group, OperatorKind.Take))
        {
            var width = Cs.Binary(CsOperator.Subtract, Cs.Id(group.Named(SkipTakeBounds.Upper)), lower);
            var held = Clamped(Cs.Binary(CsOperator.Add, width, Cs.Literal(1)));
            yield return Cs.Var(group.Named(Remaining) + suffix, Chosen(held, int.MaxValue));
        }
    }

    private static bool Holds(ChainShape shape, PartitionGroup group, OperatorKind op) =>
        group.Links.Any(link => shape.Plan.Stages[link].Operator == op);

    private static CsStatement[] ByIndex(ChainShape shape, CsExpression left, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(Position);
        var read = Read(shape, NodeFactory.Index(items, position));
        var inside = Cs.Binary(CsOperator.LessThan, position, items.Member("Length"));
        var step = new Values<CsExpression>([Cs.PostIncrement(position)]);
        var more = Cs.Binary(CsOperator.AndAlso, left, inside);
        return [Cs.For(Cs.ForVar(Position, Cs.Literal(0)), more, step, Cs.Body([read, .. body]))];
    }

    private static CsStatement Read(ChainShape shape, CsExpression element) =>
        Cs.Local(shape.Element(0), FusedLoop.Item, element);

    private static CsExpression Clamped(CsExpression value)
    {
        var smaller = NodeFactory.TypeReference(Cs.Type("global::System.Math")).Member("Min");
        return NodeFactory.Cast(Cs.Type("int"), smaller.Call(value, Cs.Literal(int.MaxValue)));
    }
}
