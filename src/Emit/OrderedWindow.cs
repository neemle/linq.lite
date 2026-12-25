using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Skip and Take after an ordering: the bounds SkipTakeOrderedIterator of System.Linq keeps, and what it answers
// with them. An upper bound below zero is the empty array System.Linq gives where nothing is left.
internal static class OrderedWindow
{
    public const string Lower = "lower";

    public const string Top = "top";

    private const string Upper = "upper";

    private const string Edge = "edge";

    private const string Wanted = "wanted";

    private const string Chosen = "chosen";

    private const string Ranks = "ranks";

    private const string Made = "made";

    private const string Into = "into";

    private const string Rank = "rank";

    public static IEnumerable<CsStatement> Statements(
        OrderedPlan plan,
        TerminalExit exit,
        IEnumerable<CsStatement> whole,
        Func<OrderedBody, IEnumerable<CsStatement>> chosen)
    {
        var lower = Cs.Id(Lower);
        var upper = Cs.Id(Upper);
        yield return Cs.Var(Lower, Cs.Literal(0));
        yield return Cs.Var(Upper, Greatest);
        foreach (var stage in plan.Narrowing)
        {
            yield return Narrowed(plan.Shape, stage);
        }

        var body = new OrderedBody(plan, exit, false) { Windowed = true };
        var emptied = Cs.Binary(CsOperator.LessThan, upper, Cs.Literal(0));
        yield return Cs.If(emptied, Cs.Body([.. Emptied(body)]));
        var full = Cs.Binary(
            CsOperator.AndAlso,
            Cs.Binary(CsOperator.Equal, lower, Cs.Literal(0)),
            Cs.Binary(CsOperator.Equal, upper, Greatest));
        yield return Cs.If(full, Cs.Body([.. whole]), Cs.Block([.. chosen(body)]));
    }

    // Math.Min(max, count - 1) of System.Linq's walk.
    public static CsStatement Last(CsExpression total)
    {
        var upper = Cs.Id(Upper);
        var end = Arithmetic.Difference(total, Cs.Literal(1));
        return Cs.Var(Top, NodeFactory.Conditional(Cs.Binary(CsOperator.LessThan, upper, end), upper, end));
    }

    public static IEnumerable<CsStatement> Answers(OrderedBody body) => body.Kind switch
    {
        TerminalKind.Count => Count(body),
        TerminalKind.Any => Any(body),
        TerminalKind.First or TerminalKind.FirstOrDefault => First(body),
        TerminalKind.Last or TerminalKind.LastOrDefault => Final(body),
        TerminalKind.ElementAt or TerminalKind.ElementAtOrDefault => At(body),
        _ => Built(body),
    };

    private static CsExpression Greatest => NodeFactory.TypeReference(Cs.Type("int")).Member("MaxValue");

    // Skip and Take of the window as System.Linq combines them: sums that wrap, compared unsigned.
    private static CsStatement Narrowed(ChainShape shape, int stage)
    {
        var count = Cs.Id(shape.Local(stage));
        var lower = Cs.Id(Lower);
        var upper = Cs.Id(Upper);
        var edge = Cs.Id(Edge);
        var none = Cs.Statement(Cs.Assign(upper, Cs.Literal(-1)));
        var left = Cs.Binary(CsOperator.GreaterThanOrEqual, upper, Cs.Literal(0));
        if (shape.Plan.Stages[stage].Operator == OperatorKind.OrderedSkip)
        {
            var past = Cs.Binary(CsOperator.GreaterThan, NodeFactory.Unsigned(edge), NodeFactory.Unsigned(upper));
            var skips = Cs.Binary(CsOperator.GreaterThan, count, Cs.Literal(0));
            return Cs.If(
                Cs.Binary(CsOperator.AndAlso, skips, left),
                Cs.Body(
                    Cs.Var(Edge, NodeFactory.Unchecked(Arithmetic.Sum(lower, count))),
                    Cs.If(past, Cs.Body(none), Cs.Block([Cs.Statement(Cs.Assign(lower, edge))]))));
        }

        var last = Arithmetic.Difference(Arithmetic.Sum(lower, count), Cs.Literal(1));
        var sooner = Cs.Binary(CsOperator.LessThan, NodeFactory.Unsigned(edge), NodeFactory.Unsigned(upper));
        return Cs.If(
            Cs.Binary(CsOperator.LessThanOrEqual, count, Cs.Literal(0)),
            Cs.Body(none),
            Cs.If(left, Cs.Body(
                Cs.Var(Edge, NodeFactory.Unchecked(last)),
                Cs.If(sooner, Cs.Body(Cs.Statement(Cs.Assign(upper, edge)))))));
    }

    // Over the empty array nothing of the chain before it runs, the source included.
    private static IEnumerable<CsStatement> Emptied(OrderedBody body) => body.Kind switch
    {
        TerminalKind.Count or TerminalKind.CountPredicate => body.Exit.Answer(Cs.Literal(0)),
        TerminalKind.ToArray or TerminalKind.ToList => body.Exit.Answer(Empty(body)),
        _ => body.Exit.Missing,
    };

    private static bool Listed(OrderedBody body) => body.Kind == TerminalKind.ToList;

    private static CsType ListOf(OrderedBody body) =>
        Cs.Generic("global::System.Collections.Generic.List", body.Plan.Result);

    private static CsExpression Empty(OrderedBody body) => Listed(body)
        ? NodeFactory.New(ListOf(body))
        : EmptyArray.Of(body.Plan.Result);

    // GetCount of the window over the count of the elements it reads.
    private static IEnumerable<CsStatement> Count(OrderedBody body)
    {
        var answer = body.Exit.Answer;
        var lower = Cs.Id(Lower);
        var upper = Cs.Id(Upper);
        var ranks = Cs.Id(Ranks);
        IEnumerable<CsStatement> Clamped(CsExpression total)
        {
            var within = Cs.Binary(CsOperator.LessThanOrEqual, total, upper);
            var end = NodeFactory.Conditional(within, total, Arithmetic.Sum(upper, Cs.Literal(1)));
            var none = Cs.Binary(CsOperator.LessThanOrEqual, total, lower);
            var kept = NodeFactory.Conditional(none, Cs.Literal(0), Arithmetic.Difference(ranks, lower));
            return [Cs.Var(Ranks, end), .. answer(kept)];
        }

        return OrderedElement.Count(body with { Exit = body.Exit with { Answer = Clamped } });
    }

    private static IEnumerable<CsStatement> Any(OrderedBody body)
    {
        var plan = body.Plan;
        if (!plan.FiltersBefore)
        {
            return body.Exit.Answer(Cs.Binary(CsOperator.GreaterThan, plan.RootSize, Cs.Id(Lower)));
        }

        return
        [
            .. OrderedElement.Indexed(body, Cs.Id(Lower), element =>
                body.Found(element, _ => body.Exit.Answer(Cs.Literal(true)))),
            .. body.Exit.Missing,
        ];
    }

    private static IEnumerable<CsStatement> First(OrderedBody body) =>
    [
        .. OrderedElement.Indexed(body, Cs.Id(Lower), element => body.Found(element, body.Exit.Answer)),
        .. body.Exit.Missing,
    ];

    private static IEnumerable<CsStatement> At(OrderedBody body)
    {
        var wanted = Cs.Id(Wanted);
        var span = Arithmetic.Difference(Cs.Id(Upper), Cs.Id(Lower));
        var held = Cs.Binary(
            CsOperator.LessThanOrEqual, NodeFactory.Unsigned(body.Argument), NodeFactory.Unsigned(span));
        return
        [
            Cs.If(held, Cs.Body(
            [
                Cs.Var(Wanted, Arithmetic.Sum(Cs.Id(Lower), body.Argument)),
                .. OrderedElement.Indexed(body, wanted, element => body.Found(element, body.Exit.Answer)),
            ])),
            .. body.Exit.Missing,
        ];
    }

    // TryGetLast of the window: the element of its upper bound, or the last of the buffer where that ends sooner.
    private static IEnumerable<CsStatement> Final(OrderedBody body)
    {
        var total = Cs.Id(OrderedSource.Count);
        var upper = Cs.Id(Upper);
        var buffer = Cs.Id(OrderedSource.Buffer);
        IEnumerable<CsStatement> Found(CsExpression element) => body.Found(element, body.Exit.Answer);
        CsStatement[] bounded =
        [
            .. OrderedSort.Prepared(body),
            Cs.Var(Chosen, OrderedSort.Single(upper)),
            .. Found(NodeFactory.Index(buffer, Cs.Id(Chosen))),
        ];
        var within = Cs.Binary(CsOperator.LessThan, upper, Arithmetic.Difference(total, Cs.Literal(1)));
        return
        [
            OrderedSort.Sorting(
            [
                .. OrderedSort.Collected(body.Plan),
                Cs.If(
                    Cs.Binary(CsOperator.GreaterThan, total, Cs.Id(Lower)),
                    Cs.Body(Cs.If(within, Cs.Body(bounded), Cs.Block([.. OrderedScan.OfBuffer(body, Found)])))),
            ]),
            .. body.Exit.Missing,
        ];
    }

    // ToArray and ToList of the window, and of a Select over it, which asks a cheap count before it walks.
    private static IEnumerable<CsStatement> Built(OrderedBody body)
    {
        var plan = body.Plan;
        if (plan.SelectsBehind && !plan.FiltersBefore)
        {
            var spent = Cs.Binary(CsOperator.LessThanOrEqual, plan.RootSize, Cs.Id(Lower));
            yield return Cs.If(spent, Cs.Body([.. body.Exit.Answer(Empty(body))]));
        }

        yield return OrderedSort.Sorting(Filled(body));
    }

    private static IEnumerable<CsStatement> Filled(OrderedBody body)
    {
        var total = Cs.Id(OrderedSource.Count);
        var lower = Cs.Id(Lower);
        var ranks = Cs.Id(Ranks);
        var rank = Cs.Id(Rank);
        foreach (var statement in OrderedSort.Collected(body.Plan))
        {
            yield return statement;
        }

        var few = Cs.Binary(CsOperator.LessThanOrEqual, total, lower);
        yield return Cs.If(few, Cs.Body([.. body.Exit.Answer(Empty(body))]));
        yield return Last(total);
        yield return Cs.Var(Ranks, Arithmetic.Sum(Arithmetic.Difference(Cs.Id(Top), lower), Cs.Literal(1)));
        var into = Cs.Id(Made);
        foreach (var statement in Sized(body, ranks))
        {
            yield return statement;
        }

        if (Listed(body))
        {
            yield return Cs.Var(Into, ToListNames.Marshal("AsSpan").Call(into));
            into = Cs.Id(Into);
        }

        foreach (var statement in OrderedSort.Ranging(body))
        {
            yield return statement;
        }

        var stored = body.Selected(FusedLoop.Item, value =>
            [Cs.Statement(Cs.Assign(NodeFactory.Index(into, Arithmetic.Difference(rank, lower)), value))]);
        var read = Cs.Local(body.Plan.Element, FusedLoop.Item, OrderedSort.At(body, rank));
        var past = Arithmetic.Sum(Cs.Id(Top), Cs.Literal(1));
        yield return OrderedSource.Ranged(Rank, lower, past, [read, .. stored]);
        foreach (var statement in body.Exit.Answer(Cs.Id(Made)))
        {
            yield return statement;
        }
    }

    // The window's own ToList grows an empty list unless it holds one element; a Select's list is made to size.
    private static IEnumerable<CsStatement> Sized(OrderedBody body, CsExpression ranks)
    {
        if (!Listed(body))
        {
            yield return Cs.Var(Made, NodeFactory.NewArray(body.Plan.Result, ranks));
            yield break;
        }

        var sized = NodeFactory.New(ListOf(body), ranks);
        CsExpression list = body.Plan.SelectsBehind
            ? sized
            : NodeFactory.Conditional(
                Cs.Binary(CsOperator.Equal, ranks, Cs.Literal(1)), sized, NodeFactory.New(ListOf(body)));
        yield return Cs.Var(Made, list);
        yield return Cs.Statement(ToListNames.Marshal("SetCount").Call(Cs.Id(Made), ranks));
    }
}
