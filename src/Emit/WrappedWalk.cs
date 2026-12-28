using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The reference's enumeration of its wrapper without the wrapper: each part's enumerator gone before the next starts.
internal static class WrappedWalk
{
    public static IEnumerable<CsStatement> Over(ChainShape shape, List<CsStatement> body)
    {
        if (Wrapping.Concatenates(shape))
        {
            return Replaces(shape) ? [.. Replacing(shape, body)] : [Root(shape, body), Operand(shape, body)];
        }

        var root = Root(shape, body);
        var item = Item(shape, body);
        return Wrapping.Appends(shape) ? [root, item] : [item, root];
    }

    private static CsStatement Item(ChainShape shape, List<CsStatement> body)
    {
        var read = Cs.Local(Wrapping.Element(shape), FusedLoop.Item, Wrapping.Other(shape));
        return Cs.DoWhile(Cs.Body([read, .. body]), Cs.Literal(false));
    }

    private static CsStatement Root(ChainShape shape, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var plan = shape.Plan;
        if (plan.Root == RootKind.Array)
        {
            return Each(shape, items, body);
        }

        if (plan.Collection is { Walk: CollectionWalk.OwnList })
        {
            return Each(shape, CollectionLoop.AsList(shape), body);
        }

        if (!Direct(plan))
        {
            return Walked(shape, Wrapping.Root(shape), body);
        }

        var walked = Each(shape, items, body);
        if (plan.Collection!.Walk == CollectionWalk.Index)
        {
            return walked;
        }

        var holds = Cs.Binary(CsOperator.NotEqual, items.Member(plan.Collection.Size), Cs.Literal(0));
        return Cs.If(holds, Cs.Body(walked));
    }

    private static bool Direct(ChainPlan plan) =>
        plan.Root == RootKind.Collection
        && plan.Collection is { IsExact: true, Walk: CollectionWalk.Enumerator or CollectionWalk.Index };

    private static CsStatement Operand(ChainShape shape, List<CsStatement> body)
    {
        var source = Wrapping.OperandCollected(shape.Plan) ? Wrapping.Other(shape)
            : Wrapping.IsText(shape.Plan) ? Wrapping.Text(shape)
            : Wrapping.Operand(shape);
        return Wrapping.OperandCollected(shape.Plan) || Wrapping.IsText(shape.Plan)
            ? Each(shape, source, body)
            : Walked(shape, source, body);
    }

    private static CsStatement Walked(ChainShape shape, CsExpression source, List<CsStatement> body)
    {
        if (!HeldWalk.Releases(shape))
        {
            return Each(shape, source, body);
        }

        var enumerator = Cs.Id(FusedLoop.Enumerator);
        return Cs.Block(
        [
            Cs.Local(Wrapping.Of("IEnumerator", shape), FusedLoop.Enumerator, source.Member("GetEnumerator").Call()),
            .. HeldWalk.Walked(enumerator, [Read(shape, enumerator, body)]),
        ]);
    }

    private static CsStatement Each(ChainShape shape, CsExpression source, List<CsStatement> body) =>
        TypeSpelling.ForEach(Wrapping.Element(shape), FusedLoop.Item, source, Cs.Body([.. body]));

    private static bool Replaces(ChainShape shape) =>
        shape.Plan.Root != RootKind.Array
        && !Direct(shape.Plan)
        && shape.Plan.Collection is not { Walk: CollectionWalk.OwnList }
        && !Wrapping.OperandCollected(shape.Plan)
        && !Wrapping.IsText(shape.Plan);

    private static IEnumerable<CsStatement> Replacing(ChainShape shape, List<CsStatement> body)
    {
        var enumerator = Cs.Id(FusedLoop.Enumerator);
        var dispose = Cs.Statement(enumerator.Member("Dispose").Call());
        var first = Wrapping.Root(shape).Member("GetEnumerator").Call();
        var second = Wrapping.Operand(shape).Member("GetEnumerator").Call();
        yield return Cs.Local(Wrapping.Of("IEnumerator", shape), FusedLoop.Enumerator, first);
        CsStatement[] walk =
        [
            Read(shape, enumerator, body),
            dispose,
            Cs.Statement(Cs.Assign(enumerator, second)),
        ];
        if (HeldWalk.Releases(shape))
        {
            yield return HeldWalk.Kept(enumerator);
            foreach (var statement in walk.Concat(HeldWalk.Walked(enumerator, [Read(shape, enumerator, body)])))
            {
                yield return statement;
            }

            yield break;
        }

        var held = Cs.Binary(CsOperator.NotEqual, enumerator, Cs.Literal(null));
        var walked = Cs.Body([.. walk, Read(shape, enumerator, body)]);
        yield return Cs.Try(walked, null, Cs.Body(Cs.If(held, Cs.Body(dispose))));
    }

    private static CsStatement Read(ChainShape shape, CsExpression enumerator, List<CsStatement> body)
    {
        var read = Cs.Local(Wrapping.Element(shape), FusedLoop.Item, enumerator.Member("Current"));
        return Cs.While(enumerator.Member("MoveNext").Call(), Cs.Body([read, .. body]));
    }
}
