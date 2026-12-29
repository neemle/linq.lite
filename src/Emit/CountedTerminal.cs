using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A bare root whose static type is an ICollection<T>: the reference's own calls on it, without the tests before them.
internal static class CountedTerminal
{
    private const string Held = "held";
    private const string Size = "size";

    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> Answers = new()
    {
        { TerminalKind.Count, _ => [Cs.Return(Cs.Id(Held).Member("Count"))] },
        { TerminalKind.Any, _ => [Cs.Return(Compared(CsOperator.NotEqual, Cs.Id(Held).Member("Count")))] },
        { TerminalKind.Contains, shape => [Cs.Return(Cs.Id(Held).Member("Contains").Call(Sought(shape)))] },
        { TerminalKind.ToArray, Copied },
    };

    public static bool Answered(ChainPlan plan) => plan is { Stages.Length: 0, Collection.HoldsCount: true }
        && (plan.Terminal.Kind == TerminalKind.ToList || Answers.ContainsKey(plan.Terminal.Kind))
        && !(plan.Collection.IsOpen && plan.Terminal.Kind is TerminalKind.ToList or TerminalKind.ToArray);

    public static IEnumerable<CsStatement> Statements(ChainShape shape)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        if (shape.Plan.Terminal.Kind == TerminalKind.ToList)
        {
            return [Cs.Return(NodeFactory.New(TypeText.Parse(shape.Plan.Terminal.ResultType), items))];
        }

        var type = Cs.Generic("global::System.Collections.Generic.ICollection", shape.Element(0));
        var held = NodeFactory.Generic("global::System.Runtime.CompilerServices.Unsafe", "As", type).Call(items);
        return [Cs.Local(type, Held, held), .. Answers[shape.Plan.Terminal.Kind](shape)];
    }

    private static IEnumerable<CsStatement> Copied(ChainShape shape)
    {
        var held = Cs.Id(Held);
        var size = Cs.Id(Size);
        var array = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        return
        [
            NodeFactory.Int(Size, held.Member("Count")),
            Cs.If(Compared(CsOperator.Equal, size), Cs.Body(Cs.Return(EmptyArray.Result(shape, -1)))),
            Cs.Local(type, shape.Accumulator, NodeFactory.NewArray(shape.Element(0), size)),
            Cs.Statement(held.Member("CopyTo").Call(array, Cs.Literal(0))),
            Cs.Return(array),
        ];
    }

    private static CsExpression Sought(ChainShape shape) =>
        NodeFactory.NullForgiving(Cs.Id(shape.Plan.Terminal.Arguments[0].Name));

    private static CsExpression Compared(CsOperator comparison, CsExpression size) =>
        Cs.Binary(comparison, size, Cs.Literal(0));
}
