using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A terminal behind Reverse that walks: the elements from the last stored to the first, as the iterator gives them.
internal static class BackwardWalk
{
    private const string At = "back";
    private const string Each = "each";
    private const string Total = "total";
    private const string Matched = "matched";
    private const string Kept = "kept";

    private delegate CsStatement Loop(Func<CsExpression, CsStatement> use);

    private static readonly
        Dictionary<TerminalKind, Func<ChainShape, Loop, TerminalExit, IEnumerable<CsStatement>>> Bodies = new()
    {
        { TerminalKind.Sum, Summed },
        { TerminalKind.CountPredicate, Counted },
        { TerminalKind.AnyPredicate, Tested },
        { TerminalKind.AllPredicate, Tested },
        { TerminalKind.FirstPredicate, First },
        { TerminalKind.FirstOrDefaultPredicate, First },
        { TerminalKind.LastPredicate, Last },
        { TerminalKind.LastOrDefaultPredicate, Last },
    };

    public static bool Walks(TerminalKind kind) => Bodies.ContainsKey(kind) || IsExtreme(kind);

    public static bool Calls(TerminalKind kind) => TerminalForms.TakesPredicate(kind);

    public static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        CsExpression items,
        CsExpression length,
        TerminalExit exit)
    {
        var kind = shape.Plan.Terminal.Kind;
        if (IsExtreme(kind))
        {
            // The smallest and the largest of integers are the same in either order.
            return exit.Answer(ForeignList.Linq(TerminalForms.Method(kind)).Call(items));
        }

        CsStatement Walked(Func<CsExpression, CsStatement> use)
        {
            var at = Cs.Id(At);
            var element = shape.Element(shape.TerminalIndex);
            return Cs.For(
                Cs.ForVar(At, Arithmetic.Difference(length, Cs.Literal(1))),
                Cs.Binary(CsOperator.GreaterThanOrEqual, at, Cs.Literal(0)),
                new Values<CsExpression>([Arithmetic.Previous(at)]),
                Cs.Body(Cs.Local(element, Each, NodeFactory.Index(items, at)), use(Cs.Id(Each))));
        }

        return Bodies[kind](shape, Walked, exit);
    }

    private static bool IsExtreme(TerminalKind kind) => kind is TerminalKind.Min or TerminalKind.Max;

    private static CsExpression Matches(ChainShape shape, CsExpression value) =>
        Cs.Id(shape.Plan.Terminal.Arguments[0].Name).Call(value);

    private static CsStatement Added(CsExpression addend)
    {
        var total = Cs.Id(Total);
        return Cs.Statement(Cs.Assign(total, NodeFactory.Checked(Cs.Binary(CsOperator.Add, total, addend))));
    }

    private static IEnumerable<CsStatement> Summed(ChainShape shape, Loop loop, TerminalExit exit) =>
        [NodeFactory.Int(Total, Cs.Literal(0)), loop(Added), .. exit.Answer(Cs.Id(Total))];

    private static IEnumerable<CsStatement> Counted(ChainShape shape, Loop loop, TerminalExit exit) =>
    [
        NodeFactory.Int(Total, Cs.Literal(0)),
        loop(each => Cs.If(Matches(shape, each), Cs.Body(Added(Cs.Literal(1))))),
        .. exit.Answer(Cs.Id(Total)),
    ];

    private static IEnumerable<CsStatement> Tested(ChainShape shape, Loop loop, TerminalExit exit)
    {
        var any = shape.Plan.Terminal.Kind == TerminalKind.AnyPredicate;
        CsExpression Deciding(CsExpression each) =>
            any ? Matches(shape, each) : Cs.Unary(CsOperator.Not, Matches(shape, each));
        return
        [
            loop(each => Cs.If(Deciding(each), Cs.Body([.. exit.Answer(Cs.Literal(any))]))),
            .. exit.Missing,
        ];
    }

    private static IEnumerable<CsStatement> First(ChainShape shape, Loop loop, TerminalExit exit) =>
    [
        loop(each => Cs.If(Matches(shape, each), Cs.Body([.. exit.Answer(each)]))),
        .. exit.Missing,
    ];

    // Every element is tested, the ones past the first match too, as System.Linq does over a sequence.
    private static IEnumerable<CsStatement> Last(ChainShape shape, Loop loop, TerminalExit exit)
    {
        var element = shape.Element(shape.TerminalIndex);
        yield return Cs.Local(Cs.Type("bool"), Matched, Cs.Literal(false));
        yield return Cs.Local(element, Kept, NodeFactory.NullForgiving(NodeFactory.Default()));
        yield return loop(each => Cs.If(
            Matches(shape, each),
            Cs.Body(
                Cs.Statement(Cs.Assign(Cs.Id(Matched), Cs.Literal(true))),
                Cs.Statement(Cs.Assign(Cs.Id(Kept), each)))));
        yield return Cs.If(Cs.Id(Matched), Cs.Body([.. exit.Answer(Cs.Id(Kept))]));
        foreach (var statement in exit.Missing)
        {
            yield return statement;
        }
    }
}
