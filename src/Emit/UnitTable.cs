using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

public static class UnitTable
{
    public const int DeadSkipBound = 2;

    public const int BodyBound = 81;

    // Past this many links or Skips the tree of the whole chain is not grown: those up to each filter answer for it.
    private const int LongChain = 65;

    private const int ManySkips = 8;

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

    private static readonly HashSet<UnitKind> OverArrays =
    [
        UnitKind.ArrayWhere, UnitKind.ArraySelect, UnitKind.ArrayWhereSelect, UnitKind.ArrayIEnumerableWhere,
        UnitKind.ArrayIEnumerableWhereSelect, UnitKind.ArrayIEnumerableSelect, UnitKind.ArrayOpaqueSequence,
    ];

    private static readonly UnitInterner Interner = new();

    private static readonly FlatRule Flat = new();

    private static readonly WindowRule Window = new();

    private static readonly SelectWindowRule SelectWindow = new();

    private static readonly EnumerableWhereRule Enumerable = new();

    private static readonly AppendPrependRule Wrapper = new();

    private static readonly SkipTakeRule SkipTake = new();

    private static readonly IteratorSelectRule Glued = new();

    private static readonly ConcatRule Concat = new();

    private static readonly OpaqueRule Opaque = new();

    public static IReadOnlyList<UnitState> States { get; } =
        [.. UnitRows.All.Select(row => Interner.Intern(row.Kind, Flat, null))];

    public static IReadOnlyList<UnitState> CollectionStates { get; } =
        [.. CollectionRows.All.Select(row => Interner.Intern(row.Kind, Flat, null))];

    private static readonly Dictionary<UnitKind, UnitState> ByKind =
        States.Concat(CollectionStates).ToDictionary(state => state.Kind);

    internal static UnitState Of(UnitKind kind) => ByKind[kind];

    internal static UnitState WindowOver(UnitState root) => Interner.Intern(UnitKind.IListSkipTake, Window, root);

    internal static UnitState SelectWindowOver(UnitState root) =>
        Interner.Intern(UnitKind.IListSkipTakeSelect, SelectWindow, root);

    internal static UnitState WhereOver(UnitState source) =>
        Interner.Intern(UnitKind.IEnumerableWhere, Enumerable, source);

    internal static UnitState WhereSelectOver(UnitState source) =>
        Interner.Intern(UnitKind.IEnumerableWhereSelect, Enumerable, source);

    internal static UnitState WrapperOver(UnitState source, bool appending) => Interner.Intern(
        UnitKind.AppendPrepend1, Wrapper, source, new UnitParameter("appending", appending ? 1 : 0));

    internal static UnitState WrapperNOver(UnitState source) =>
        Interner.Intern(UnitKind.AppendPrependN, Wrapper, source);

    internal static UnitState ConcatOver(UnitState source) => Interner.Intern(UnitKind.Concat2, Concat, source);

    internal static UnitState ConcatNOver(UnitState source) => Interner.Intern(UnitKind.ConcatN, Concat, source);

    internal static UnitState SkipTakeOver(UnitState source, bool bounded) =>
        Interner.Intern(UnitKind.IEnumerableSkipTake, SkipTake, source, SkipTakeRule.Parameters(bounded));

    internal static UnitState IteratorSelectOver(UnitState source) =>
        Interner.Intern(UnitKind.IteratorSelect, Glued, source);

    internal static UnitState OpaqueOver(UnitState window) =>
        Interner.Intern(UnitKind.OpaqueSequence, Opaque, window);

    internal static UnitState SelectOver(UnitState sequence) =>
        Interner.Intern(UnitKind.IEnumerableSelect, Opaque, sequence);

    public static UnitState Start(RootKind root) => root switch
    {
        RootKind.Array => ArrayRoot,
        RootKind.List => ListRoot,
        RootKind.Collection => Of(UnitKind.CollectionRoot),
        RootKind.Listed => Of(UnitKind.IndexedRoot),
        _ => throw new ArgumentOutOfRangeException(nameof(root)),
    };

    // No window or where iterator of a derived element is one of the wider: behind the read it is only enumerated.
    internal static UnitState? Viewed(UnitState state) =>
        state.Kind == UnitKind.ArrayRoot ? null
        : state.Source is not null ? OpaqueOver(state)
        : Of(OverArrays.Contains(state.Kind) ? UnitKind.ArrayOpaqueSequence : UnitKind.ListOpaqueSequence);

    // Where a generic chain fails, or before: a range, a wider read, or a Next<U> System.Linq does not make.
    public static int? OpenLink(RootKind root, IEnumerable<Stage> stages)
    {
        var links = stages.ToList();
        var open = FirstOpen(links);
        if (open < 0)
        {
            return null;
        }

        var state = Start(root);
        for (var index = 0; index < open; index++)
        {
            var op = links[index].Operator;
            if (CollectionLinks.Leaves(root, state, op) || state.Next(op) is not { } next)
            {
                return index;
            }

            state = next;
        }

        return open;
    }

    // An item or an operand on the root is taken, what follows it is open.
    private static int FirstOpen(List<Stage> links)
    {
        var item = links.FindIndex(stage => IsClosed(stage) || IsAdded(stage));
        if (item == 0 && !IsClosed(links[0]))
        {
            return links.Count > 1 ? 1 : -1;
        }

        var mapped = links.FindIndex(stage => OperatorTraits.Maps(stage.Operator));
        var behind = mapped < 0 ? -1 : FirstBehind(links, mapped);
        return item < 0 || (behind >= 0 && behind < item) ? behind : item;
    }

    private static bool IsClosed(Stage stage) => stage.Viewed || stage.ArgumentKind == ArgumentKind.Range;

    private static bool IsAdded(Stage stage) => stage.ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence;

    private static int FirstBehind(List<Stage> links, int mapped)
    {
        for (var link = mapped + 1; link < links.Count; link++)
        {
            var op = links[link].Operator;
            if (OperatorTraits.Maps(op)
                && (OperatorTraits.Indexed(op) || OperatorTraits.Indexed(links[link - 1].Operator)))
            {
                return link;
            }
        }

        return -1;
    }

    public static FoldResult Fold(RootKind root, IEnumerable<Stage> stages, Terminal terminal)
    {
        var links = stages.ToList();
        return terminal.Viewed || links.Exists(stage => stage.Viewed)
            ? WiderRead(root, links, terminal)
            : Fold(root, links.Select(stage => stage.Operator), terminal.Kind);
    }

    // From the link that reads a sequence as one of a wider element on, a chain holds Where and Select alone.
    private static FoldResult WiderRead(RootKind root, List<Stage> links, Terminal terminal)
    {
        var state = Start(root);
        var wider = false;
        var plain = IsPlain(root, links);
        for (var index = 0; index < links.Count; index++)
        {
            wider |= links[index].Viewed;
            var held = !wider || (plain && links[index].ArgumentKind == ArgumentKind.Delegate);
            if (!held || state.Edge(LinkStep.Of(links[index])) is not { } edge)
            {
                return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, index);
            }

            state = edge.Next;
        }

        if (!plain || links.Count == 0 || PlanFold.Read(state, terminal) is not { } read)
        {
            return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, links.Count);
        }

        return SkipTree.FirstLinkPast(root, [.. links.Select(LinkStep.Of)], DeadSkipBound) is { } past
            ? FoldResult.Refuse(RefusalReason.CodeSize, past)
            : FoldResult.Accept(read);
    }

    private static bool IsPlain(RootKind root, List<Stage> links) => root is RootKind.Array or RootKind.List
        && links.TakeWhile(link => !link.Viewed)
            .All(link => link.ArgumentKind is ArgumentKind.Delegate or ArgumentKind.Count);

    public static FoldResult Fold(RootKind root, IEnumerable<OperatorKind> operators, TerminalKind terminal)
    {
        var links = operators.ToList();
        var walked = Walk(root, links, terminal);
        return walked.Accepted && FirstLinkPast(root, links) is { } link
            ? FoldResult.Refuse(RefusalReason.CodeSize, link)
            : walked;
    }

    internal static FoldResult Walk(RootKind root, IEnumerable<OperatorKind> operators, TerminalKind terminal)
    {
        List<UnitState> states = [Start(root)];
        var index = 0;
        foreach (var op in operators)
        {
            var next = states.SelectMany(state => Continued(state, op)).Distinct().ToList();
            if (next.Contains(null) || states.Exists(state => CollectionLinks.Leaves(root, state, op)))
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

    internal static UnitState? Follow(RootKind root, IEnumerable<LinkStep> steps) =>
        steps.Aggregate((UnitState?)Start(root), (state, step) => state?.Edge(step)?.Next);

    private static IEnumerable<UnitState?> Continued(UnitState state, OperatorKind op) =>
        op == OperatorKind.TakeRange
            ? [state.Next(op), state.Edge(new LinkStep(op, true))?.Next]
            : [state.Next(op)];

    private static int? FirstLinkPast(RootKind root, List<OperatorKind> operators)
    {
        var grows = operators.Count > LongChain || operators.Count(op => op == OperatorKind.Skip) > ManySkips;
        if (grows && !operators.Contains(OperatorKind.TakeRange))
        {
            return SkipTree.FirstLinkPast(root, [.. operators.Select(op => new LinkStep(op))], DeadSkipBound);
        }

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

        var trees = plans.Select(plan => (Tree: SkipTree.Of(root, plan.Steps), plan.Bodies)).ToList();
        return trees.Select(plan => plan.Tree.FirstLinkPast(DeadSkipBound)).Min()
            ?? (trees.Sum(plan => plan.Tree.Leaves * plan.Bodies) > BodyBound
                ? operators.LastIndexOf(OperatorKind.TakeRange)
                : (int?)null);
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
