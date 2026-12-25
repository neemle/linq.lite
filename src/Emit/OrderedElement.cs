using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The terminals that ask for one element, or for none: the source iterator's answers, Selects applied to the found.
internal static class OrderedElement
{
    private const string Counted = "counted";

    private const string Chosen = "chosen";

    public static IEnumerable<CsStatement> Count(OrderedBody body)
    {
        var plan = body.Plan;
        if (plan.First == 0)
        {
            return body.Exit.Answer(plan.RootSize);
        }

        if (!plan.FiltersBefore)
        {
            var walked = OrderedSource.Walk(plan, TerminalKind.Count, true, _ => []);
            return [walked, .. body.Exit.Answer(plan.RootSize)];
        }

        var counted = Cs.Id(Counted);
        var more = NodeFactory.Checked(Cs.Binary(CsOperator.Add, counted, Cs.Literal(1)));
        var counting = OrderedSource.Walk(
            plan, TerminalKind.Count, true, _ => [Cs.Statement(Cs.Assign(counted, more))]);
        return [Cs.Var(Counted, Cs.Literal(0)), counting, .. body.Exit.Answer(counted)];
    }

    public static IEnumerable<CsStatement> Any(OrderedBody body)
    {
        var plan = body.Plan;
        if (!plan.FiltersBefore)
        {
            return body.Exit.Answer(Cs.Binary(CsOperator.NotEqual, plan.RootSize, Cs.Literal(0)));
        }

        return
        [
            .. OrderedScan.Over(body, false, null, element =>
                body.Found(element, _ => body.Exit.Answer(Cs.Literal(true)))),
            .. body.Exit.Missing,
        ];
    }

    public static IEnumerable<CsStatement> First(OrderedBody body) =>
    [
        .. OrderedScan.Over(body, false, null, element => body.Found(element, body.Exit.Answer)),
        .. body.Exit.Missing,
    ];

    public static IEnumerable<CsStatement> Last(OrderedBody body) =>
    [
        .. OrderedScan.Over(body, true, null, element => body.Found(element, body.Exit.Answer)),
        .. body.Exit.Missing,
    ];

    public static IEnumerable<CsStatement> LastPassing(OrderedBody body) =>
    [
        .. OrderedScan.Over(body, true, body.Argument, body.Exit.Answer),
        .. body.Exit.Missing,
    ];

    public static IEnumerable<CsStatement> At(OrderedBody body) =>
    [
        .. Indexed(body, body.Argument, element => body.Found(element, body.Exit.Answer)),
        .. body.Exit.Missing,
    ];

    // TryGetElementAt of the ordered iterator: the first by a scan, a later one by a quick-select of the buffer.
    public static IEnumerable<CsStatement> Indexed(
        OrderedBody body,
        CsExpression index,
        Func<CsExpression, IEnumerable<CsStatement>> found)
    {
        var total = Cs.Id(OrderedSource.Count);
        var sorter = Cs.Id(OrderedSort.Sorter);
        var selected = sorter.Member(OrderingType.Selected).Call(Arithmetic.Difference(total, Cs.Literal(1)), index);
        var buffer = Cs.Id(OrderedSource.Buffer);
        var sorted = OrderedSort.Sorting(
        [
            .. OrderedSort.Collected(body.Plan),
            Cs.If(
                Cs.Binary(CsOperator.LessThan, index, total),
                Cs.Body(
                [
                    .. OrderedSort.Prepared(body with { Stable = false }),
                    Cs.Var(Chosen, selected),
                    .. found(NodeFactory.Index(buffer, Cs.Id(Chosen))),
                ])),
        ]);
        return
        [
            Cs.If(
                Cs.Binary(CsOperator.Equal, index, Cs.Literal(0)),
                Cs.Body([.. OrderedScan.Over(body, false, null, found)]),
                Cs.If(Cs.Binary(CsOperator.GreaterThan, index, Cs.Literal(0)), Cs.Body(sorted))),
        ];
    }

    // Contains of the ordered iterator is its source's.
    public static IEnumerable<CsStatement> Contains(OrderedBody body)
    {
        var plan = body.Plan;
        var items = Cs.Id(ChainShape.ItemsName);
        if (plan.First == 0)
        {
            var collection = Cs.Generic("global::System.Collections.Generic.ICollection", plan.Element);
            var answered = body.Exit.Answer(Cs.Id("held").Member("Contains").Call(body.Argument));
            return [Cs.Local(collection, "held", items), .. answered];
        }

        var equal = NodeFactory
            .TypeReference(Cs.Generic("global::System.Collections.Generic.EqualityComparer", plan.Element))
            .Member("Default")
            .Member("Equals");
        var walked = OrderedSource.Walk(plan, TerminalKind.Contains, false, current =>
            [Cs.If(equal.Call(Cs.Id(current), body.Argument), Cs.Body([.. body.Exit.Answer(Cs.Literal(true))]))]);
        return [walked, .. body.Exit.Missing];
    }
}
