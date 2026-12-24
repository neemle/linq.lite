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
    private const string Enumerator = "enumerator";

    public static IEnumerable<CsStatement> Stage(ChainShape shape)
    {
        var pending = Cs.Id(Pending);
        if (Skips(shape))
        {
            yield return Cs.If(
                Cs.Binary(CsOperator.NotEqual, pending, Cs.Literal(0)),
                Cs.Body(Cs.Statement(Cs.PostDecrement(pending)), Cs.Continue()));
        }

        if (Bounded(shape))
        {
            yield return Cs.Statement(Cs.PostDecrement(Cs.Id(Remaining)));
        }
    }

    public static IEnumerable<CsStatement> Over(ChainShape shape, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var lower = Cs.Id(SkipTakeBounds.Lower);
        if (Skips(shape))
        {
            yield return Cs.Var(Pending, Clamped(lower));
        }

        if (!Bounded(shape))
        {
            yield return Cs.ForEach(shape.Element(0), FusedLoop.Item, items, Cs.Body([.. body]));
            yield break;
        }

        var width = Cs.Binary(CsOperator.Subtract, Cs.Id(SkipTakeBounds.Upper), lower);
        yield return Cs.Var(Remaining, Clamped(Cs.Binary(CsOperator.Add, width, Cs.Literal(1))));
        var left = Cs.Binary(CsOperator.NotEqual, Cs.Id(Remaining), Cs.Literal(0));
        foreach (var statement in shape.Plan.Root == RootKind.Array
            ? ByIndex(shape, left, body)
            : ByEnumerator(shape, left, body))
        {
            yield return statement;
        }
    }

    private static bool Skips(ChainShape shape) =>
        shape.Plan.Stages.Any(stage => stage.Operator == OperatorKind.Skip);

    private static bool Bounded(ChainShape shape) => SkipTakeRule.Bounded(shape.State!.SkipTake!);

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

    private static CsStatement[] ByEnumerator(ChainShape shape, CsExpression left, List<CsStatement> body)
    {
        var enumerator = Cs.Id(Enumerator);
        var read = Read(shape, enumerator.Member("Current"));
        var more = Cs.Binary(CsOperator.AndAlso, left, enumerator.Member("MoveNext").Call());
        return
        [
            Cs.Var(Enumerator, Cs.Id(ChainShape.ItemsName).Member("GetEnumerator").Call()),
            Cs.While(more, Cs.Body([read, .. body])),
        ];
    }

    private static CsStatement Read(ChainShape shape, CsExpression element) =>
        Cs.Local(shape.Element(0), FusedLoop.Item, element);

    private static CsExpression Clamped(CsExpression value)
    {
        var smaller = NodeFactory.TypeReference(Cs.Type("global::System.Math")).Member("Min");
        return NodeFactory.Cast(Cs.Type("int"), smaller.Call(value, Cs.Literal(int.MaxValue)));
    }
}
