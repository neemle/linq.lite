using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// ToList of an Append or Prepend: the list sized from a cheap count, the item and then or first one AddRange.
internal static class ItemList
{
    private const string Held = "held";
    private const string Size = "size";
    private const string Single = "single";

    public static IEnumerable<CsStatement> Statements(ChainShape shape)
    {
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        if (Wrapping.Sized(shape.Plan))
        {
            yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type));
            foreach (var statement in Filled(shape, list))
            {
                yield return statement;
            }

            yield break;
        }

        var size = Cs.Id(Size);
        foreach (var statement in Counted(shape, size))
        {
            yield return statement;
        }

        var single = Cs.Id(Single);
        var one = Cs.Body(
            Cs.Local(type, Single, NodeFactory.New(type, Cs.Literal(1))),
            Cs.Statement(single.Member("Add").Call(Wrapping.Other(shape))),
            Cs.Return(single));
        yield return Cs.If(Cs.Binary(CsOperator.Equal, size, Cs.Literal(1)), one);
        yield return Cs.Local(type, shape.Accumulator, Created(shape, type, size));
        foreach (var statement in Filled(shape, list))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Counted(ChainShape shape, CsExpression size)
    {
        var held = Cs.Id(Held);
        var count = Cs.Statement(Cs.Assign(size, Wrapping.One(shape, held.Member("Count"))));
        yield return Cs.Local(Cs.Type("int"), Size, Cs.Literal(-1));
        var test = NodeFactory.Is(
            Wrapping.Root(shape), Cs.DeclarationPattern(Wrapping.Of("ICollection", shape), Held));
        yield return Cs.If(test, Cs.Body(count));
    }

    private static CsExpression Created(ChainShape shape, CsType type, CsExpression size) =>
        Wrapping.Collected(shape.Plan)
            ? NodeFactory.New(type, size)
            : NodeFactory.Conditional(
                Cs.Binary(CsOperator.Equal, size, Cs.Literal(-1)),
                NodeFactory.New(type),
                NodeFactory.New(type, size));

    private static IEnumerable<CsStatement> Filled(ChainShape shape, CsExpression list)
    {
        var item = Cs.Statement(list.Member("Add").Call(Wrapping.Other(shape)));
        var rest = Wrapping.Sized(shape.Plan)
            ? TypeSpelling.ForEach(
                Wrapping.Element(shape),
                FusedLoop.Item,
                Cs.Id(ChainShape.ItemsName),
                Cs.Body(Cs.Statement(list.Member("Add").Call(Cs.Id(FusedLoop.Item)))))
            : Cs.Statement(list.Member("AddRange").Call(Wrapping.Root(shape)));
        yield return Wrapping.Appends(shape) ? rest : item;
        yield return Wrapping.Appends(shape) ? item : rest;
        yield return Cs.Return(list);
    }
}
