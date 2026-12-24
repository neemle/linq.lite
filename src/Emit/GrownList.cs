using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// ToList of a wrapper that cannot size its list: it grows as the reference's Add, AddRange and SetCount grow it.
internal static class GrownList
{
    public static bool Applies(ChainShape shape) =>
        shape.Emission == TerminalEmission.WrappedToListBuffered
        && WrapperPart.Of(shape.Plan, shape.TerminalIndex).IsWrapper;

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var part = WrapperPart.Of(shape.Plan, shape.TerminalIndex);
        var list = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var links = Enumerable.Range(part.Start, part.End - part.Start).ToList();
        var source = Segment.Of(shape.Plan, part.Start)
            .SelectMany(segment => WrappedToList.Walked(shape, segment, list));
        var filled = !part.HoldsItems ? source.Concat(links.Select(link => Ranged(shape, link, list)))
            : links.Count == 1 ? One(shape, links[0], list, source)
            : Several(shape, links, list, source);
        return filled.Prepend(Cs.Local(type, shape.Accumulator, NodeFactory.New(type))).Concat(exit.Answer(list));
    }

    private static CsStatement Ranged(ChainShape shape, int link, CsExpression list) =>
        Cs.Statement(list.Member("AddRange").Call(Cs.Id(shape.Local(link))));

    private static IEnumerable<CsStatement> One(
        ChainShape shape,
        int link,
        CsExpression list,
        IEnumerable<CsStatement> source)
    {
        var added = Cs.Statement(list.Member("Add").Call(Cs.Id(shape.Local(link))));
        return shape.Plan.Stages[link].Operator == OperatorKind.Prepend ? source.Prepend(added) : source.Append(added);
    }

    private static IEnumerable<CsStatement> Several(
        ChainShape shape,
        List<int> links,
        CsExpression list,
        IEnumerable<CsStatement> source)
    {
        var before = links.Where(link => shape.Plan.Stages[link].Operator == OperatorKind.Prepend).Reverse().ToList();
        var after = links.Where(link => shape.Plan.Stages[link].Operator == OperatorKind.Append).ToList();
        var count = list.Member("Count");
        var longer = NodeFactory.Unchecked(Cs.Binary(CsOperator.Add, count, Cs.Literal(after.Count)));
        return Stored(shape, before, list, Cs.Literal(before.Count), order => Cs.Literal(order))
            .Concat(source)
            .Concat(Stored(shape, after, list, longer, order =>
                Cs.Binary(CsOperator.Subtract, count, Cs.Literal(after.Count - order))));
    }

    private static IEnumerable<CsStatement> Stored(
        ChainShape shape,
        List<int> links,
        CsExpression list,
        CsExpression size,
        Func<int, CsExpression> place)
    {
        if (links.Count == 0)
        {
            return [];
        }

        var stored = links.Select((link, order) => Cs.Statement(
            Cs.Assign(NodeFactory.Index(list, place(order)), Cs.Id(shape.Local(link)))));
        return stored.Prepend(Cs.Statement(ToListNames.Marshal("SetCount").Call(list, size)));
    }
}
