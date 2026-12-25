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

    public static IEnumerable<CsStatement> Statements(OrderedPlan plan, TerminalExit exit) => plan.IsWindowed
        ? OrderedWindow.Statements(plan, exit, Whole(plan, exit), Chosen)
        : Whole(plan, exit);

    // The ordered iterator itself, with no window over it.
    private static IEnumerable<CsStatement> Whole(OrderedPlan plan, TerminalExit exit)
    {
        var keyed = new OrderedBody(plan, exit, false);
        if (plan.Levels.Count > 1 || !plan.Levels[0].Identity)
        {
            return Chosen(keyed);
        }

        var plain = Cs.Id(OrderingType.Name).Member(OrderingType.Plain);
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
