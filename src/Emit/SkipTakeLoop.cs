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

    public static IEnumerable<CsStatement> Stage(ChainShape shape, int stage) => shape.SkipTakeGroups
        .Where(group => group.Position == stage)
        .SelectMany(group => Counting(shape, group));

    public static IEnumerable<CsStatement> Counters(ChainShape shape) =>
        shape.SkipTakeGroups.SelectMany(group => Declared(shape, group));

    public static CsExpression? Left(ChainShape shape) => shape.SkipTakeGroups
        .Where(group => Holds(shape, group, OperatorKind.Take))
        .Select(group => (CsExpression)Cs.Binary(
            CsOperator.NotEqual, Cs.Id(group.Named(Remaining)), Cs.Literal(0)))
        .Aggregate((CsExpression?)null, (all, one) =>
            all is null ? one : Cs.Binary(CsOperator.AndAlso, all, one));

    public static CsStatement[] Over(ChainShape shape, CsExpression left, List<CsStatement> body) =>
        shape.Plan.Root == RootKind.Array
            ? ByIndex(shape, left, body)
            : FusedLoop.ByEnumerator(shape, left, body);

    public static PartitionGroup? Delivering(ChainShape shape) => shape.RangeLinks.Count == 0
        && Segment.Of(shape.Plan).Count == 1
        && shape.SkipTakeGroups.LastOrDefault() is { } last
        && Holds(shape, last, OperatorKind.Take)
        && last.Position < shape.Stages
        && !Enumerable.Range(last.Position, shape.Stages - last.Position)
            .Any(stage => OperatorTraits.Filters(shape.Plan.Stages[stage].Operator))
            ? last
            : null;

    public static CsExpression Delivered(PartitionGroup group) =>
        Cs.Binary(CsOperator.Subtract, Whole(group), Cs.Id(group.Named(Remaining)));

    public static CsExpression Any(PartitionGroup group) =>
        Cs.Binary(CsOperator.NotEqual, Cs.Id(group.Named(Remaining)), Whole(group));

    private static CsExpression Whole(PartitionGroup group)
    {
        var upper = Cs.Id(group.Named(SkipTakeBounds.Upper));
        var width = Cs.Binary(CsOperator.Subtract, upper, Cs.Id(group.Named(SkipTakeBounds.Lower)));
        return Clamped(Cs.Binary(CsOperator.Add, width, Cs.Literal(1)));
    }

    private static IEnumerable<CsStatement> Counting(ChainShape shape, PartitionGroup group)
    {
        if (Holds(shape, group, OperatorKind.Skip))
        {
            var pending = Cs.Id(group.Named(Pending));
            yield return Cs.If(
                Cs.Binary(CsOperator.NotEqual, pending, Cs.Literal(0)),
                Cs.Body(Cs.Statement(Cs.PostDecrement(pending)), Cs.Continue()));
        }

        if (Holds(shape, group, OperatorKind.Take))
        {
            yield return Cs.Statement(Cs.PostDecrement(Cs.Id(group.Named(Remaining))));
        }
    }

    private static IEnumerable<CsStatement> Declared(ChainShape shape, PartitionGroup group)
    {
        var lower = Cs.Id(group.Named(SkipTakeBounds.Lower));
        if (Holds(shape, group, OperatorKind.Skip))
        {
            yield return Cs.Var(group.Named(Pending), Clamped(lower));
        }

        if (Holds(shape, group, OperatorKind.Take))
        {
            yield return Cs.Var(group.Named(Remaining), Whole(group));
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
