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
        .Where(group => SkippedWrapper.CountedFrom(shape, group) == stage)
        .SelectMany(group => Counting(shape, group));

    public static IEnumerable<CsStatement> Counters(ChainShape shape) =>
        shape.SkipTakeGroups.SelectMany(group => Declared(shape, group));

    // Whether every Take an element entering behind this link still passes has elements left.
    public static CsExpression? Left(ChainShape shape, int entry = -1) => shape.SkipTakeGroups
        .Where(group => Holds(shape, group, OperatorKind.Take) && SkippedWrapper.CountedFrom(shape, group) > entry)
        .Select(group => (CsExpression)Cs.Binary(
            CsOperator.NotEqual, Cs.Id(group.Named(Remaining)), Cs.Literal(0)))
        .Aggregate((CsExpression?)null, (all, one) =>
            all is null ? one : Cs.Binary(CsOperator.AndAlso, all, one));

    public static CsStatement[] Over(ChainShape shape, CsExpression left, List<CsStatement> body) =>
        shape.Plan.Root == RootKind.Array
            ? ByIndex(shape, left, body)
            : FusedLoop.ByEnumerator(shape, left, body);

    private static IEnumerable<CsStatement> Counting(ChainShape shape, PartitionGroup group)
    {
        if (Holds(shape, group, OperatorKind.Skip))
        {
            var pending = Cs.Id(group.Named(Pending));
            yield return Cs.If(
                Cs.Binary(CsOperator.NotEqual, pending, Cs.Literal(0)),
                Cs.Body(Cs.Statement(Arithmetic.Previous(pending)), Cs.Continue()));
        }

        if (Holds(shape, group, OperatorKind.Take))
        {
            yield return Cs.Statement(Arithmetic.Previous(Cs.Id(group.Named(Remaining))));
        }
    }

    private static IEnumerable<CsStatement> Declared(ChainShape shape, PartitionGroup group)
    {
        var lower = Cs.Id(group.Named(SkipTakeBounds.Lower));
        if (Holds(shape, group, OperatorKind.Skip))
        {
            yield return shape.Plan.Root is RootKind.Array or RootKind.List
                ? NodeFactory.Int(group.Named(Pending), Clamped(lower))
                : Cs.Var(group.Named(Pending), lower);
        }

        if (Holds(shape, group, OperatorKind.Take))
        {
            var width = Arithmetic.Difference(Cs.Id(group.Named(SkipTakeBounds.Upper)), lower);
            yield return Cs.Var(group.Named(Remaining), Clamped(Arithmetic.Sum(width, Cs.Literal(1))));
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
        var walked = Cs.Body(ReadOnce.Into(read, body));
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
