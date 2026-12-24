using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

public static class UnitTable
{
    public const int DeadSkipBound = 2;

    public const int BodyBound = 81;

    public static UnitState ArrayRoot => Of(UnitKind.ArrayRoot);

    public static UnitState ArrayWhere => Of(UnitKind.ArrayWhere);

    public static UnitState ArraySelect => Of(UnitKind.ArraySelect);

    public static UnitState ArrayWhereSelect => Of(UnitKind.ArrayWhereSelect);

    public static UnitState ArrayIEnumerableWhere => Of(UnitKind.ArrayIEnumerableWhere);

    public static UnitState ArrayIEnumerableWhereSelect => Of(UnitKind.ArrayIEnumerableWhereSelect);

    public static UnitState ListRoot => Of(UnitKind.ListRoot);

    public static UnitState ListWhere => Of(UnitKind.ListWhere);

    public static UnitState ListSelect => Of(UnitKind.ListSelect);

    public static UnitState ListWhereSelect => Of(UnitKind.ListWhereSelect);

    public static UnitState ListIEnumerableWhere => Of(UnitKind.ListIEnumerableWhere);

    public static UnitState ListIEnumerableWhereSelect => Of(UnitKind.ListIEnumerableWhereSelect);

    private static readonly UnitInterner Interner = new();

    private static readonly FlatRule Flat = new();

    private static readonly WindowRule Window = new();

    private static readonly SelectWindowRule SelectWindow = new();

    private static readonly EnumerableWhereRule Enumerable = new();

    private static readonly AppendPrepend1Rule Wrapper = new();

    private static readonly SkipTakeRule SkipTake = new();

    private static readonly IteratorSelectRule Glued = new();

    private static readonly ConcatRule Concat = new();

    private static readonly OpaqueRule Opaque = new();

    public static IReadOnlyList<UnitState> States { get; } =
        [.. UnitRows.All.Select(row => Interner.Intern(row.Kind, Flat, null))];

    private static readonly Dictionary<UnitKind, UnitState> ByKind = States.ToDictionary(state => state.Kind);

    internal static UnitState Of(UnitKind kind) => ByKind[kind];

    internal static UnitState WindowOver(UnitState root) => Interner.Intern(UnitKind.IListSkipTake, Window, root);

    internal static UnitState SelectWindowOver(UnitState root) =>
        Interner.Intern(UnitKind.IListSkipTakeSelect, SelectWindow, root);

    internal static UnitState WhereOver(UnitState source) =>
        Interner.Intern(UnitKind.IEnumerableWhere, Enumerable, source);

    internal static UnitState WhereSelectOver(UnitState source) =>
        Interner.Intern(UnitKind.IEnumerableWhereSelect, Enumerable, source);

    internal static UnitState WrapperOver(UnitState root, bool appending) => Interner.Intern(
        UnitKind.AppendPrepend1, Wrapper, root, new UnitParameter("appending", appending ? 1 : 0));

    internal static UnitState ConcatOver(UnitState root) => Interner.Intern(UnitKind.Concat2, Concat, root);

    internal static UnitState SkipTakeOver(UnitState source, bool bounded) =>
        Interner.Intern(UnitKind.IEnumerableSkipTake, SkipTake, source, SkipTakeRule.Parameters(bounded));

    internal static UnitState IteratorSelectOver(UnitState source) =>
        Interner.Intern(UnitKind.IteratorSelect, Glued, source);

    internal static UnitState OpaqueOver(UnitState source) => source.Kind switch
    {
        UnitKind.ArrayOpaqueSequence or UnitKind.ListOpaqueSequence => source,
        UnitKind.OpaqueSequence or UnitKind.IEnumerableSelect => OpaqueOver(source.Source!),
        UnitKind.IEnumerableWhere or UnitKind.IEnumerableWhereSelect => OpaqueOver(source.Source!),
        _ => Interner.Intern(UnitKind.OpaqueSequence, Opaque, source),
    };

    internal static UnitState EnumerableSelectOver(UnitState source) =>
        Interner.Intern(UnitKind.IEnumerableSelect, Opaque, source);

    // What a range from the end gives: the same compiler iterator, which Skip and Take may follow.
    internal static UnitState RangedOver(UnitState source) =>
        Interner.Intern(UnitKind.OpaqueSequence, Opaque, source, new UnitParameter("ranged", 1));

    public static UnitState Start(RootKind root) => root switch
    {
        RootKind.Array => ArrayRoot,
        RootKind.List => ListRoot,
        _ => throw new ArgumentOutOfRangeException(nameof(root)),
    };

    // Where a generic chain fails at an item or an operand, or before it.
    public static int? OpenLink(RootKind root, IEnumerable<Stage> stages)
    {
        var links = stages.ToList();
        var open = links.FindIndex(stage => stage.ArgumentKind
            is ArgumentKind.Item or ArgumentKind.Sequence or ArgumentKind.Range);
        var state = Start(root);
        for (var index = 0; index <= open; index++)
        {
            if (state.Next(links[index].Operator) is not { } next)
            {
                return index;
            }

            state = next;
        }

        return null;
    }

    public static FoldResult Fold(RootKind root, IEnumerable<OperatorKind> operators, TerminalKind terminal)
    {
        var links = operators.ToList();
        var walked = Walk(Start(root), links, terminal);
        return walked.Accepted && links.Contains(OperatorKind.TakeRange) && FirstLinkPast(root, links) is { } link
            ? FoldResult.Refuse(RefusalReason.CodeSize, link)
            : walked;
    }

    internal static FoldResult Walk(UnitState start, IEnumerable<OperatorKind> operators, TerminalKind terminal)
    {
        List<UnitState> states = [start];
        var index = 0;
        foreach (var op in operators)
        {
            var next = states.SelectMany(state => Continued(state, op)).Distinct().ToList();
            if (next.Contains(null))
            {
                return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, index);
            }

            states = [.. next.OfType<UnitState>()];
            index++;
        }

        return states.Any(state => state.Answer(terminal) is null)
            ? FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, index)
            : FoldResult.Accept(states[0]);
    }

    internal static UnitState? Follow(UnitState start, IEnumerable<LinkStep> steps) =>
        steps.Aggregate((UnitState?)start, (state, step) => state?.Edge(step)?.Next);

    private static IEnumerable<UnitState?> Continued(UnitState state, OperatorKind op) =>
        op == OperatorKind.TakeRange
            ? [state.Next(op), state.Edge(new LinkStep(op, true)) is { } ended ? Settled(ended.Next) : null]
            : [state.Next(op)];

    // A range over a range answers as one, so the states of a walk do not double with every range.
    private static UnitState Settled(UnitState state)
    {
        if (state.Kind != UnitKind.OpaqueSequence || state.Parameters.Length == 0)
        {
            return state;
        }

        var bottom = state.Source!;
        while (bottom.Source is { } source && bottom.Window != bottom)
        {
            bottom = source;
        }

        return RangedOver(bottom);
    }

    private static int? FirstLinkPast(RootKind root, IReadOnlyList<OperatorKind> operators)
    {
        List<(IReadOnlyList<LinkStep> Steps, UnitState State, int Bodies)> plans = [([], Start(root), 1)];
        for (var link = 0; link < operators.Count; link++)
        {
            var op = operators[link];
            plans = [.. plans.SelectMany(plan => Planned(plan.Steps, plan.State, plan.Bodies, op))];
            if (plans.Sum(plan => plan.Bodies) > BodyBound)
            {
                return link;
            }
        }

        var trees = plans.Select(plan => (Tree: SkipTree.Of(Start(root), plan.Steps), plan.Bodies)).ToList();
        return trees.Any(plan => plan.Tree is null)
            || trees.Sum(plan => plan.Tree!.Leaves * plan.Bodies) > BodyBound
                ? operators.ToList().LastIndexOf(OperatorKind.TakeRange)
                : null;
    }

    private static IEnumerable<(IReadOnlyList<LinkStep> Steps, UnitState State, int Bodies)> Planned(
        IReadOnlyList<LinkStep> steps,
        UnitState state,
        int bodies,
        OperatorKind op)
    {
        yield return ([.. steps, new LinkStep(op)], state.Next(op)!, bodies);
        if (op == OperatorKind.TakeRange)
        {
            var step = new LinkStep(op, true);
            var forms = state.CheaplyCounted ? 1 : 2;
            yield return ([.. steps, step], state.Edge(step)!.Value.Next, bodies * forms);
        }
    }
}
