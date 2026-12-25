using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The terminal of an ordered chain: which answer of the ordered iterator, or of a walk over it, it takes.
internal static class OrderedTerminal
{
    private static readonly Dictionary<TerminalKind, Func<OrderedBody, IEnumerable<CsStatement>>> Answers = new()
    {
        { TerminalKind.Count, OrderedElement.Count },
        { TerminalKind.Any, OrderedElement.Any },
        { TerminalKind.First, OrderedElement.First },
        { TerminalKind.FirstOrDefault, OrderedElement.First },
        { TerminalKind.Last, OrderedElement.Last },
        { TerminalKind.LastOrDefault, OrderedElement.Last },
        { TerminalKind.ElementAt, OrderedElement.At },
        { TerminalKind.ElementAtOrDefault, OrderedElement.At },
        { TerminalKind.LastPredicate, OrderedElement.LastPassing },
        { TerminalKind.LastOrDefaultPredicate, OrderedElement.LastPassing },
        { TerminalKind.Contains, OrderedElement.Contains },
    };

    private static readonly HashSet<TerminalKind> Enumerating =
    [
        TerminalKind.CountPredicate, TerminalKind.AnyPredicate, TerminalKind.AllPredicate,
        TerminalKind.FirstPredicate, TerminalKind.FirstOrDefaultPredicate,
    ];

    public static IEnumerable<CsStatement> Statements(OrderedPlan plan, TerminalExit exit) =>
    [
        .. NoGroups(plan, exit),
        .. Comparers(plan),
        .. plan.IsWindowed
            ? OrderedWindow.Statements(plan, exit, Whole(plan, exit), Chosen)
            : Whole(plan, exit),
    ];

    // GroupBy hands an empty array on for an empty one, so System.Linq makes no lookup there.
    private static IEnumerable<CsStatement> NoGroups(OrderedPlan plan, TerminalExit exit)
    {
        if (plan.Grouped < 0 || !plan.OverAnArray)
        {
            return [];
        }

        var none = Cs.Binary(CsOperator.Equal, plan.RootSize, Cs.Literal(0));
        var empty = OrderedBuild.Empty(new OrderedBody(plan, exit, false));
        return [Cs.If(none, Cs.Body([.. exit.Answer(empty)]))];
    }

    private static IEnumerable<CsStatement> Comparers(OrderedPlan plan)
    {
        for (var at = 0; at < plan.Levels.Count; at++)
        {
            var level = plan.Levels[at];
            if (level.Given is { } given)
            {
                var chosen = Cs.Binary(CsOperator.Coalesce, Cs.Id(given), OrderingType.Default(level.Type));
                yield return Cs.Local(OrderingType.ComparerOf(level.Type), OrderingType.By(at), chosen);
            }
        }
    }

    private static IEnumerable<CsStatement> Whole(OrderedPlan plan, TerminalExit exit)
    {
        var keyed = new OrderedBody(plan, exit, false);
        if (plan.Levels.Count > 1 || !plan.Levels[0].Identity)
        {
            return Chosen(keyed);
        }

        CsExpression plain = OrderingType.Qualifier(plan).Member(OrderingType.Plain);
        if (plan.Levels[0].Given is not null)
        {
            var usual = NodeFactory.TypeReference(Cs.Type("object")).Member("ReferenceEquals")
                .Call(Cs.Id(OrderingType.By(0)), OrderingType.Default(plan.Levels[0].Type));
            plain = Cs.Binary(CsOperator.AndAlso, plain, usual);
        }

        return
        [
            Cs.If(
                plain,
                Cs.Body([.. Chosen(keyed with { Stable = true })]),
                Cs.Block([.. Chosen(keyed)])),
        ];
    }

    private static bool Walks(OrderedBody body)
    {
        var plan = body.Plan;
        if (plan.FiltersBehind || Enumerating.Contains(body.Kind))
        {
            return true;
        }

        var passed = body.Kind
            is TerminalKind.LastPredicate or TerminalKind.LastOrDefaultPredicate or TerminalKind.Contains;
        return (body.Windowed && passed) || (plan.SelectsBehind && (passed || body.Kind == TerminalKind.Count));
    }

    private static IEnumerable<CsStatement> Chosen(OrderedBody body) =>
        Walks(body) ? OrderedWalk.Statements(body)
        : body.Windowed ? OrderedWindow.Answers(body)
        : Answers.TryGetValue(body.Kind, out var answer) ? answer(body) : OrderedBuild.Statements(body);
}
