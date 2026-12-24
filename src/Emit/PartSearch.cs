using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Contains of the reference: own items first, then the source; operands newest first down to the first two in order.
internal static class PartSearch
{
    public static PartTry Has(ChainShape shape, int end, TerminalExit exit)
    {
        var part = WrapperPart.Of(shape.Plan, end);
        if (end == 0)
        {
            return Held(shape, -1, exit);
        }

        if (part.HoldsItems)
        {
            var links = Enumerable.Range(part.Start, end - part.Start).Reverse().ToList();
            return links.OrderBy(link => shape.Plan.Stages[link].Operator == OperatorKind.Append ? 0 : 1)
                .Aggregate(new PartTry([]), (tried, link) => tried.Else(() => Compared(shape, link, exit)))
                .Else(() => Has(shape, part.Start, exit));
        }

        if (part.IsWrapper)
        {
            return Enumerable.Range(part.Start + 1, end - part.Start - 1).Reverse()
                .Aggregate(new PartTry([]), (tried, link) => tried.Else(() => Held(shape, link, exit)))
                .Else(() => Has(shape, part.Start, exit))
                .Else(() => Held(shape, part.Start, exit));
        }

        return part.Start == 0
            ? PartWalk.Asked(shape.Before(end, TerminalKind.Contains), exit.Answer)
            : PartWalk.Enumerated(shape, end, walked => SegmentWalk.Over(
                walked, end, false, current => [Tested(shape, Cs.Id(current), exit)]));
    }

    private static PartTry Compared(ChainShape shape, int link, TerminalExit exit) =>
        new([Tested(shape, Cs.Id(shape.Local(link)), exit)]);

    private static CsStatement Tested(ChainShape shape, CsExpression element, TerminalExit exit)
    {
        var value = shape.Plan.Terminal.Arguments[0];
        var equal = TerminalTest.Comparison(value, element, Cs.Id(value.Name));
        return Cs.If(equal, Cs.Body([.. exit.Answer(Cs.Literal(true))]));
    }

    private static PartTry Held(ChainShape shape, int link, TerminalExit exit)
    {
        var value = Cs.Id(shape.Plan.Terminal.Arguments[0].Name);
        var (held, _) = PartWalk.Collection(shape, link);
        var source = link < 0 ? shape.Plan.Root : shape.Plan.Stages[link].OperandRoot!.Value;
        var array = NodeFactory.TypeReference(Cs.Type("global::System.Array"));
        var found = source switch
        {
            RootKind.List or RootKind.Range => held.Member("Contains").Call(value),
            RootKind.Repeat => TerminalTest.Comparison(
                shape.Plan.Terminal.Arguments[0], NodeFactory.Index(held, Cs.Literal(0)), value),
            _ => Cs.Binary(CsOperator.GreaterThanOrEqual, array.Member("IndexOf").Call(held, value), Cs.Literal(0)),
        };
        return new PartTry([Cs.If(found, Cs.Body([.. exit.Answer(Cs.Literal(true))]))]);
    }
}
