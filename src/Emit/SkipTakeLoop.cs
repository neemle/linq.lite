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

    private static readonly (OperatorKind Operator, string Name)[] Kept =
        [(OperatorKind.Skip, Pending), (OperatorKind.Take, Remaining)];

    public static IEnumerable<CsStatement> Stage(ChainShape shape, int stage) => shape.SkipTakeGroups
        .Where(group => group.Position == stage)
        .SelectMany(group => Counting(shape, group));

    public static IEnumerable<CsStatement> Counters(ChainShape shape) =>
        shape.SkipTakeGroups.SelectMany(group => Declared(shape, group));

    public static CsExpression? Left(ChainShape shape, int behind = -1) => shape.SkipTakeGroups
        .Where(group => group.Position > behind && Holds(shape, group, OperatorKind.Take))
        .Select(group => (CsExpression)Cs.Binary(
            CsOperator.NotEqual, Counter(shape, group, Remaining), Cs.Literal(0)))
        .Aggregate((CsExpression?)null, (all, one) =>
            all is null ? one : Cs.Binary(CsOperator.AndAlso, all, one));

    public static CsStatement[] Over(ChainShape shape, CsExpression left, List<CsStatement> body) =>
        shape.Plan.Root == RootKind.Array && shape.Upstream is null
            ? ByIndex(shape, left, body)
            : FusedLoop.ByEnumerator(shape, left, body);

    private static IEnumerable<CsStatement> Counting(ChainShape shape, PartitionGroup group)
    {
        if (Holds(shape, group, OperatorKind.Skip))
        {
            var pending = Counter(shape, group, Pending);
            yield return Cs.If(
                Cs.Binary(CsOperator.NotEqual, pending, Cs.Literal(0)),
                Cs.Body(Cs.Statement(Cs.PostDecrement(pending)), Cs.Continue()));
        }

        if (Holds(shape, group, OperatorKind.Take))
        {
            yield return Cs.Statement(Cs.PostDecrement(Counter(shape, group, Remaining)));
        }
    }

    public static IEnumerable<string> Fields(ChainShape shape) => shape.SkipTakeGroups.SelectMany(group => Kept
        .Where(counter => Holds(shape, group, counter.Operator))
        .Select(counter => "_" + group.Named(counter.Name)));

    private static CsExpression Counter(ChainShape shape, PartitionGroup group, string name) => shape.Stepped
        ? Cs.Id(TerminalBuilder.Chain).Member("_" + group.Named(name))
        : Cs.Id(group.Named(name));

    private static CsStatement Set(ChainShape shape, PartitionGroup group, string name, CsExpression value) =>
        shape.Stepped
            ? Cs.Statement(Cs.Assign(Counter(shape, group, name), value))
            : Cs.Var(group.Named(name), value);

    private static IEnumerable<CsStatement> Declared(ChainShape shape, PartitionGroup group)
    {
        var lower = Cs.Id(group.Named(SkipTakeBounds.Lower));
        if (Holds(shape, group, OperatorKind.Skip))
        {
            yield return Set(shape, group, Pending, Clamped(lower));
        }

        if (Holds(shape, group, OperatorKind.Take))
        {
            var width = Cs.Binary(CsOperator.Subtract, Cs.Id(group.Named(SkipTakeBounds.Upper)), lower);
            yield return Set(
                shape, group, Remaining, Clamped(Cs.Binary(CsOperator.Add, width, Cs.Literal(1))));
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
