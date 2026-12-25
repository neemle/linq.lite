using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The terminal of an ordered chain: which of the ordered iterator's answers, or of a walk over it, it takes.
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
        .. Comparers(plan),
        .. plan.IsWindowed
            ? OrderedWindow.Statements(plan, exit, Whole(plan, exit), Chosen)
            : Whole(plan, exit),
    ];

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

    // The ordered iterator itself, with no window over it.
    private static IEnumerable<CsStatement> Whole(OrderedPlan plan, TerminalExit exit)
    {
        var keyed = new OrderedBody(plan, exit, false);
        if (plan.Levels.Count > 1 || !plan.Levels[0].Identity)
        {
            return Chosen(keyed);
        }

        CsExpression plain = Cs.Id(OrderingType.Name).Member(OrderingType.Plain);
        if (plan.Levels[0].Given is not null)
        {
            // Under another comparer than the default an ordering of such a type is one by a key, the element.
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
