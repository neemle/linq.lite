using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// ToArray of an Append or Prepend: one array where the count is cheap or the root exact, else the segmented builder.
internal static class ItemArray
{
    private const string Held = "held";
    private const string Size = "size";
    private const string Scratch = "scratch";
    private const string Builder = "builder";

    public static bool Buffers(ChainPlan plan) => !Wrapping.Collected(plan) && !Wrapping.Sized(plan);

    public static IEnumerable<CsStatement> Statements(ChainShape shape)
    {
        if (Wrapping.Sized(shape.Plan))
        {
            return Exact(shape);
        }

        if (Wrapping.Collected(shape.Plan))
        {
            var type = Wrapping.Of("ICollection", shape);
            var held = NodeFactory.Cast(type, Cs.Id(ChainShape.ItemsName));
            return [Cs.Local(type, Held, held), .. Copied(shape)];
        }

        var test = NodeFactory.Is(
            Wrapping.Root(shape), Cs.DeclarationPattern(Wrapping.Of("ICollection", shape), Held));
        return [Cs.If(test, Cs.Body([.. Copied(shape)])), Cs.Block([.. Buffered(shape)])];
    }

    private static IEnumerable<CsStatement> Copied(ChainShape shape)
    {
        var held = Cs.Id(Held);
        var size = Cs.Id(Size);
        yield return NodeFactory.Int(Size, Wrapping.One(shape, held.Member("Count")));
        foreach (var statement in Filled(shape, size, at => held.Member("CopyTo").Call(Cs.Id(shape.Accumulator), at)))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Exact(ChainShape shape)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var root = shape.Plan.Collection!;
        var size = Cs.Id(Size);
        yield return NodeFactory.Int(Size, NodeFactory.Checked(
            Cs.Binary(CsOperator.Add, items.Member(root.Size), Cs.Literal(1))));
        var array = Cs.Id(shape.Accumulator);
        CsExpression Copy(CsExpression at) => root.Walk == CollectionWalk.Index
            ? items.Member("CopyTo").Call(Cs.Literal(0), array, at, items.Member(root.Size))
            : items.Member("CopyTo").Call(array, at);
        foreach (var statement in Filled(shape, size, Copy))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Filled(
        ChainShape shape,
        CsExpression size,
        System.Func<CsExpression, CsExpression> copy)
    {
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var array = Cs.Id(shape.Accumulator);
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.NewArray(Wrapping.Element(shape), size));
        var other = Wrapping.Other(shape);
        if (Wrapping.Appends(shape))
        {
            var last = Arithmetic.Difference(array.Member("Length"), Cs.Literal(1));
            yield return Cs.Statement(copy(Cs.Literal(0)));
            yield return Cs.Statement(Cs.Assign(NodeFactory.Index(array, last), other));
        }
        else
        {
            yield return Cs.Statement(Cs.Assign(NodeFactory.Index(array, Cs.Literal(0)), other));
            yield return Cs.Statement(copy(Cs.Literal(1)));
        }

        yield return Cs.Return(array);
    }

    private static IEnumerable<CsStatement> Buffered(ChainShape shape)
    {
        var builder = Cs.Id(Builder);
        foreach (var statement in BuilderCalls.Created(Wrapping.Element(shape), Scratch, Builder))
        {
            yield return statement;
        }

        var item = BuilderCalls.Add(builder, Wrapping.Other(shape));
        var rest = BuilderCalls.Added(shape, builder, Wrapping.Root(shape));
        yield return Wrapping.Appends(shape) ? rest : item;
        yield return Wrapping.Appends(shape) ? item : rest;
        var type = TypeSpelling.ArrayOf(Wrapping.Element(shape));
        yield return Cs.Local(type, shape.Accumulator, builder.Member("ToArray").Call());
        yield return Cs.Statement(builder.Member("Dispose").Call());
        yield return Cs.Return(Cs.Id(shape.Accumulator));
    }
}
