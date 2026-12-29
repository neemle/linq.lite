using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// ToArray and ToList of an ordered iterator, or of a Select over it, sized as System.Linq sizes them.
internal static class OrderedBuild
{
    private const string Made = "made";

    private const string Into = "into";

    private const string Rank = "rank";

    public static IEnumerable<CsStatement> Statements(OrderedBody body) =>
        body.Plan.SelectsBehind ? Selected(body)
        : body.Stable ? Alike(body)
        : [OrderedSort.Sorting(body.Plan, Mapped(body))];

    private static bool Listed(OrderedBody body) => body.Kind == TerminalKind.ToList;

    private static CsType ListOf(CsType element) => Cs.Generic("global::System.Collections.Generic.List", element);

    public static CsExpression Empty(OrderedBody body) => Listed(body)
        ? NodeFactory.New(ListOf(body.Plan.Result))
        : EmptyArray.Of(body.Plan.Result);

    private static CsExpression SpanOf(CsExpression list) => ToListNames.Marshal("AsSpan").Call(list);

    private static CsStatement Counting(CsExpression list, CsExpression length) =>
        Cs.Statement(ToListNames.Marshal("SetCount").Call(list, length));

    private static IEnumerable<CsStatement> Alike(OrderedBody body)
    {
        var plan = body.Plan;
        var total = Cs.Id(OrderedSource.Count);
        var made = Cs.Id(Made);
        if (!Listed(body))
        {
            return
            [
                NodeFactory.Int(OrderedSource.Count, Cs.Literal(0)),
                .. OrderedSource.Collected(
                    plan, TypeSpelling.ArrayOf(plan.Element), length => OrderedSource.Fresh(plan.Element, length)),
                .. OrderedSort.Alike(plan, NodeFactory.New(
                    Cs.Generic("global::System.Span", plan.Element), Cs.Id(OrderedSource.Buffer))),
                .. body.Exit.Answer(Cs.Id(OrderedSource.Buffer)),
            ];
        }

        if (plan.FiltersBefore)
        {
            return
            [
                .. OrderedSource.Built(plan, ListOf(plan.Element), Made, "ToList", TerminalKind.ToList),
                .. OrderedSort.Alike(plan, SpanOf(made)),
                .. body.Exit.Answer(made),
            ];
        }

        return
        [
            NodeFactory.Int(OrderedSource.Count, plan.RootSize),
            Cs.Local(ListOf(plan.Element), Made, NodeFactory.New(ListOf(plan.Element), total)),
            Counting(made, total),
            .. OrderedSource.Collected(plan, ListBuilderNames.SpanOf(plan.Element), _ => SpanOf(made)),
            .. OrderedSort.Alike(plan, SpanOf(made)),
            .. body.Exit.Answer(made),
        ];
    }

    private static IEnumerable<CsStatement> Mapped(OrderedBody body)
    {
        var total = Cs.Id(OrderedSource.Count);
        foreach (var statement in OrderedSort.Collected(body.Plan))
        {
            yield return statement;
        }

        var made = Cs.Id(Made);
        var one = Cs.Binary(CsOperator.Equal, total, Cs.Literal(1));
        var first = NodeFactory.Index(Cs.Id(OrderedSource.Buffer), Cs.Literal(0));
        var few = Cs.Binary(CsOperator.LessThanOrEqual, total, Cs.Literal(1));
        if (Listed(body))
        {
            yield return Cs.Local(
                ListOf(body.Plan.Element), Made, NodeFactory.New(ListOf(body.Plan.Element), total));
            yield return Cs.If(one, Cs.Body(Cs.Statement(made.Member("Add").Call(first))));
            yield return Cs.If(
                Cs.Binary(CsOperator.GreaterThan, total, Cs.Literal(1)),
                Cs.Body(
                [
                    Counting(made, total),
                    Cs.Local(ListBuilderNames.SpanOf(body.Plan.Element), Into, SpanOf(made)),
                    .. Filled(body, Cs.Id(Into)),
                ]));
        }
        else
        {
            CsStatement[] small = body.Plan.FiltersBefore
                ? [.. body.Exit.Answer(Cs.Id(OrderedSource.Buffer))]
                :
                [
                    Cs.Local(
                        TypeSpelling.ArrayOf(body.Plan.Element),
                        "single",
                        OrderedSource.Fresh(body.Plan.Element, total)),
                    Cs.If(one, Cs.Body(Cs.Statement(
                        Cs.Assign(NodeFactory.Index(Cs.Id("single"), Cs.Literal(0)), first)))),
                    .. body.Exit.Answer(Cs.Id("single")),
                ];
            yield return Cs.If(few, Cs.Body(small));
            yield return Cs.Local(
                TypeSpelling.ArrayOf(body.Plan.Element), Made, NodeFactory.NewArray(body.Plan.Element, total));
            foreach (var statement in Filled(body, made))
            {
                yield return statement;
            }
        }

        foreach (var statement in body.Exit.Answer(made))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Filled(OrderedBody body, CsExpression into)
    {
        foreach (var statement in OrderedSort.Whole(body))
        {
            yield return statement;
        }

        var rank = Cs.Id(Rank);
        yield return OrderedSource.Counted(
            Rank,
            Cs.Id(OrderedSource.Count),
            [Cs.Statement(Cs.Assign(NodeFactory.Index(into, rank), OrderedSort.At(body, rank)))]);
    }

    private static IEnumerable<CsStatement> Selected(OrderedBody body)
    {
        var plan = body.Plan;
        if (plan.CountedByTheRoot)
        {
            var none = Cs.Binary(CsOperator.Equal, plan.RootSize, Cs.Literal(0));
            yield return Cs.If(none, Cs.Body([.. body.Exit.Answer(Empty(body))]));
        }

        yield return OrderedSort.Sorting(body.Plan, Walked(body));
    }

    private static IEnumerable<CsStatement> Walked(OrderedBody body)
    {
        var total = Cs.Id(OrderedSource.Count);
        var made = Cs.Id(Made);
        foreach (var statement in OrderedSort.Collected(body.Plan))
        {
            yield return statement;
        }

        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, total, Cs.Literal(0)), Cs.Body([.. body.Exit.Answer(Empty(body))]));
        foreach (var statement in OrderedSort.Whole(body))
        {
            yield return statement;
        }

        var into = made;
        if (Listed(body))
        {
            yield return Cs.Local(
                ListOf(body.Plan.Result), Made, NodeFactory.New(ListOf(body.Plan.Result), total));
            yield return Counting(made, total);
            yield return Cs.Local(ListBuilderNames.SpanOf(body.Plan.Result), Into, SpanOf(made));
            into = Cs.Id(Into);
        }
        else
        {
            yield return Cs.Local(
                TypeSpelling.ArrayOf(body.Plan.Result), Made, NodeFactory.NewArray(body.Plan.Result, total));
        }

        var rank = Cs.Id(Rank);
        var read = Cs.Local(body.Plan.Element, FusedLoop.Item, OrderedSort.At(body, rank));
        var stored = body.Selected(
            FusedLoop.Item, value => [Cs.Statement(Cs.Assign(NodeFactory.Index(into, rank), value))]);
        yield return OrderedSource.Counted(Rank, total, [read, .. stored]);
        foreach (var statement in body.Exit.Answer(made))
        {
            yield return statement;
        }
    }
}
