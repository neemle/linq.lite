using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Concat2Iterator.ToArray: two collections are copied, the rest of each is buffered and the array filled in order.
internal static class ConcatArray
{
    private const string First = "first";
    private const string Second = "second";
    private const string Other = "other";
    private const string Size = "size";
    private const string Scratch = "scratch";
    private const string Builder = "builder";

    public static bool Buffers(ChainPlan plan) => !Wrapping.Collected(plan) || !Wrapping.OperandCollected(plan);

    public static IEnumerable<CsStatement> Statements(ChainShape shape)
    {
        if (Wrapping.Collected(shape.Plan))
        {
            var type = Wrapping.Of("ICollection", shape);
            var held = Cs.Local(type, First, NodeFactory.Cast(type, Cs.Id(ChainShape.ItemsName)));
            return [held, .. WithFirst(shape)];
        }

        return
        [
            Cs.If(Test(shape, Wrapping.Root(shape), First), Cs.Body([.. WithFirst(shape)])),
            Cs.If(Test(shape, Wrapping.Operand(shape), Other), Cs.Body([.. OnlySecond(shape)])),
            Cs.Block([.. Neither(shape)]),
        ];
    }

    private static CsExpression Test(ChainShape shape, CsExpression source, string name) =>
        NodeFactory.Is(source, Cs.DeclarationPattern(Wrapping.Of("ICollection", shape), name));

    private static IEnumerable<CsStatement> WithFirst(ChainShape shape)
    {
        if (Wrapping.OperandCollected(shape.Plan))
        {
            var type = Wrapping.Of("ICollection", shape);
            var held = NodeFactory.Cast(type, Wrapping.Other(shape));
            return [Cs.Local(type, Second, held), .. Both(shape)];
        }

        return
        [
            Cs.If(Test(shape, Wrapping.Operand(shape), Second), Cs.Body([.. Both(shape)])),
            Cs.Block([.. OnlyFirst(shape)]),
        ];
    }

    private static IEnumerable<CsStatement> Both(ChainShape shape)
    {
        var first = Cs.Id(First);
        var second = Cs.Id(Second);
        var size = Cs.Id(Size);
        var array = Cs.Id(shape.Accumulator);
        yield return NodeFactory.Int(Size, first.Member("Count"));
        yield return Array(shape, Sum(size, second.Member("Count")));
        yield return Cs.Statement(first.Member("CopyTo").Call(array, Cs.Literal(0)));
        yield return Cs.Statement(second.Member("CopyTo").Call(array, size));
        yield return Cs.Return(array);
    }

    private static IEnumerable<CsStatement> OnlyFirst(ChainShape shape)
    {
        var first = Cs.Id(First);
        var size = Cs.Id(Size);
        var builder = Cs.Id(Builder);
        var array = Cs.Id(shape.Accumulator);
        yield return NodeFactory.Int(Size, first.Member("Count"));
        foreach (var statement in Created(shape))
        {
            yield return statement;
        }

        yield return BuilderCalls.Added(shape, builder, Wrapping.Operand(shape));
        yield return Array(shape, Sum(size, builder.Member("Size").Call()));
        yield return Cs.Statement(first.Member("CopyTo").Call(array, Cs.Literal(0)));
        var tail = NodeFactory.Generic("global::System.MemoryExtensions", "AsSpan", Wrapping.Element(shape))
            .Call(array, size);
        yield return Cs.Statement(builder.Member("CopyTo").Call(tail));
        yield return Cs.Statement(builder.Member("Dispose").Call());
        yield return Cs.Return(array);
    }

    private static IEnumerable<CsStatement> OnlySecond(ChainShape shape)
    {
        var second = Cs.Id(Other);
        var size = Cs.Id(Size);
        var builder = Cs.Id(Builder);
        var array = Cs.Id(shape.Accumulator);
        yield return NodeFactory.Int(Size, second.Member("Count"));
        foreach (var statement in Created(shape))
        {
            yield return statement;
        }

        yield return BuilderCalls.Added(shape, builder, Wrapping.Root(shape));
        yield return Array(shape, Sum(builder.Member("Size").Call(), size));
        yield return Cs.Statement(builder.Member("CopyTo").Call(array));
        var at = NodeFactory.Unchecked(Cs.Binary(CsOperator.Subtract, array.Member("Length"), size));
        yield return Cs.Statement(second.Member("CopyTo").Call(array, at));
        yield return Cs.Statement(builder.Member("Dispose").Call());
        yield return Cs.Return(array);
    }

    private static IEnumerable<CsStatement> Neither(ChainShape shape)
    {
        var builder = Cs.Id(Builder);
        foreach (var statement in Created(shape))
        {
            yield return statement;
        }

        yield return BuilderCalls.Added(shape, builder, Wrapping.Root(shape));
        yield return BuilderCalls.Added(shape, builder, Wrapping.Operand(shape));
        var type = TypeSpelling.ArrayOf(Wrapping.Element(shape));
        yield return Cs.Local(type, shape.Accumulator, builder.Member("ToArray").Call());
        yield return Cs.Statement(builder.Member("Dispose").Call());
        yield return Cs.Return(Cs.Id(shape.Accumulator));
    }

    private static IEnumerable<CsStatement> Created(ChainShape shape) =>
        BuilderCalls.Created(Wrapping.Element(shape), Scratch, Builder);

    private static CsStatement Array(ChainShape shape, CsExpression length) => Cs.Local(
        TypeText.Parse(shape.Plan.Terminal.ResultType),
        shape.Accumulator,
        NodeFactory.NewArray(Wrapping.Element(shape), length));

    private static CsExpression Sum(CsExpression first, CsExpression second) =>
        NodeFactory.Checked(Cs.Binary(CsOperator.Add, first, second));
}
