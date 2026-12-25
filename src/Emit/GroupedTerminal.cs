using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// GroupBy as the last link: the answers GroupByIterator and GroupByResultIterator take from the finished lookup.
internal static class GroupedTerminal
{
    private const string Array = "global::System.Array";

    public static bool Applies(ChainShape shape) => shape is { IsStaged: false, Upstream: null, Stages: > 0 }
        && shape.Plan.Stages[shape.Stages - 1].Operator is var op && GroupForm.Is(op)
        && (shape.Plan.Terminal.Kind is TerminalKind.Count or TerminalKind.ToArray or TerminalKind.ToList
            || (shape.Plan.Terminal.Kind == TerminalKind.Any && !GroupForm.SelectsResults(op)));

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var last = shape.Stages - 1;
        var kind = shape.Plan.Terminal.Kind;
        var body = new List<CsStatement>();
        var current = FusedLoop.Between(shape, 0..last, FusedLoop.Item, false, body);
        GroupForm.Collect(shape, last, current, kind is TerminalKind.ToArray or TerminalKind.ToList, body);
        foreach (var statement in FusedLoop.Over(shape, body))
        {
            yield return statement;
        }

        var count = Cs.Id(GroupForm.Table(last)).Member(GroupingType.Count);
        var answered = kind switch
        {
            TerminalKind.Count => exit.Answer(count),
            TerminalKind.Any => exit.Answer(Cs.Binary(CsOperator.NotEqual, count, Cs.Literal(0))),
            TerminalKind.ToArray => Arrayed(shape, last, count, exit),
            _ => Listed(shape, last, count, exit),
        };
        foreach (var statement in answered)
        {
            yield return statement;
        }
    }

    // The lookup is a collection: its groups fill an array of their count, the empty one where there is none.
    private static IEnumerable<CsStatement> Arrayed(
        ChainShape shape,
        int last,
        CsExpression count,
        TerminalExit exit)
    {
        var element = shape.Element(shape.TerminalIndex);
        var array = Cs.Id(shape.Accumulator);
        CsExpression made = NodeFactory.NewArray(element, count);
        if (!GroupForm.SelectsResults(shape.Plan.Stages[last].Operator))
        {
            var none = Cs.Binary(CsOperator.Equal, count, Cs.Literal(0));
            made = NodeFactory.Conditional(none, NodeFactory.Generic(Array, "Empty", element).Call(), made);
        }

        var at = NodeFactory.Index(array, Cs.Id("at" + last));
        CsStatement[] filled =
        [
            GroupForm.Taken(shape, last, "value" + last),
            Cs.Statement(Cs.Assign(at, Cs.Id("value" + last))),
        ];
        return
        [
            Cs.Local(TypeText.Parse(shape.Plan.Terminal.ResultType), shape.Accumulator, made),
            .. GroupForm.Walked(shape, last, filled),
            .. exit.Answer(array),
        ];
    }

    private static IEnumerable<CsStatement> Listed(
        ChainShape shape,
        int last,
        CsExpression count,
        TerminalExit exit)
    {
        var list = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        CsStatement[] filled =
        [
            GroupForm.Taken(shape, last, "value" + last),
            Cs.Statement(list.Member("Add").Call(Cs.Id("value" + last))),
        ];
        return
        [
            Cs.Local(type, shape.Accumulator, NodeFactory.New(type, count)),
            .. GroupForm.Walked(shape, last, filled),
            .. exit.Answer(list),
        ];
    }
}
