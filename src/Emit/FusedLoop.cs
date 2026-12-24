using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class FusedLoop
{
    public const string Item = "item";

    private const string Enumerator = "enumerator";
    private const string Size = "size";
    private const string Position = "position";

    public static string Stages(ChainShape shape, bool discardLast, List<CsStatement> body) =>
        Between(shape, 0..shape.Stages, Item, discardLast, body);

    public static string Between(
        ChainShape shape,
        Range stages,
        string start,
        bool discardLast,
        List<CsStatement> body)
    {
        var current = start;
        var end = stages.End.Value;
        for (var stage = stages.Start.Value; stage < end; stage++)
        {
            if (!shape.IsDelegate(stage))
            {
                continue;
            }

            var call = Cs.Id(shape.Local(stage)).Call(Cs.Id(current));
            if (OperatorTraits.Filters(shape.Plan.Stages[stage].Operator))
            {
                body.Add(Cs.If(Cs.Unary(CsOperator.Not, call), Cs.Body(Cs.Continue())));
            }
            else if (discardLast && stage == end - 1)
            {
                body.Add(Cs.Statement(call));
            }
            else
            {
                current = "value" + stage;
                body.Add(Cs.Local(shape.Element(stage + 1), current, call));
            }
        }

        return current;
    }

    public static IEnumerable<CsStatement> Over(ChainShape shape, List<CsStatement> body) =>
        shape.WalksWindow ? WindowLoop.Over(shape, body)
        : shape.ReadsByIndex ? ByIndex(shape, body)
        : EndsInTheSelector(shape) ? ByEnumerator(shape, body)
        : [Cs.ForEach(shape.Element(0), Item, Cs.Id(ChainShape.ItemsName), Cs.Body([.. body]))];

    // A body that is its site's interceptor, walks a List<T> by its enumerator and returns the call of the caller's
    // selector. The try and finally that foreach puts around that enumerator keep the runtime from turning the last
    // call into a jump, and its Dispose does nothing, so the walk is written out.
    private static bool EndsInTheSelector(ChainShape shape) =>
        shape.OwnFrame
        && TerminalForms.Result(shape.Plan.Terminal.Kind) == ResultForm.Selected
        && shape.Plan.Root == RootKind.List
        && !shape.IteratesSpan;

    private static CsStatement[] ByEnumerator(ChainShape shape, List<CsStatement> body)
    {
        var enumerator = Cs.Id(Enumerator);
        var read = Cs.Local(shape.Element(0), Item, enumerator.Member("Current"));
        return
        [
            Cs.Var(Enumerator, Cs.Id(ChainShape.ItemsName).Member("GetEnumerator").Call()),
            Cs.While(enumerator.Member("MoveNext").Call(), Cs.Body([read, .. body])),
        ];
    }

    private static CsStatement[] ByIndex(ChainShape shape, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(Position);
        var read = Cs.Local(shape.Element(0), Item, NodeFactory.Index(items, position));
        var more = Cs.Binary(CsOperator.LessThan, position, Cs.Id(Size));
        var step = new Values<CsExpression>([Cs.PostIncrement(position)]);
        return
        [
            Cs.Var(Size, items.Member(shape.LengthMember)),
            Cs.For(Cs.ForVar(Position, Cs.Literal(0)), more, step, Cs.Body([read, .. body])),
        ];
    }
}
