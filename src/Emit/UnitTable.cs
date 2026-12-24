using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

public static class UnitTable
{
    public const int DeadSkipBound = 2;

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

    private static readonly AppendPrepend1Rule Wrapper = new();

    private static readonly SkipTakeRule SkipTake = new();

    private static readonly IteratorSelectRule Glued = new();

    private static readonly ConcatRule Concat = new();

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

    public static UnitState Start(RootKind root) => root switch
    {
        RootKind.Array => ArrayRoot,
        RootKind.List => ListRoot,
        _ => throw new ArgumentOutOfRangeException(nameof(root)),
    };

    internal static UnitState? Viewed(UnitState state) =>
        state.Source is not null || state.Kind == UnitKind.ArrayRoot ? null
        : Of(OverArrays.Contains(state.Kind) ? UnitKind.ArrayOpaqueSequence : UnitKind.ListOpaqueSequence);

    // Where a generic chain fails, or before: an item, an operand, or a Next<U> System.Linq does not make.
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
            if (state.Next(links[index].Operator) is not { } next)
            {
                return index;
            }

            state = next;
        }

        return open;
    }

    private static int FirstOpen(List<Stage> links)
    {
        var item = links.FindIndex(stage => stage.Viewed
            || stage.ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence);
        var mapped = links.FindIndex(stage => OperatorTraits.Maps(stage.Operator));
        var behind = mapped < 0 ? -1 : FirstBehind(links, mapped);
        return item < 0 || (behind >= 0 && behind < item) ? behind : item;
    }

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

    public static FoldResult Fold(RootKind root, IEnumerable<OperatorKind> operators, TerminalKind terminal) =>
        Fold(root, UnitLinks.Of(operators), terminal);

    public static FoldResult Fold(RootKind root, IEnumerable<Stage> stages, Terminal terminal) =>
        Fold(root, UnitLinks.Of(stages, terminal.Viewed), terminal.Kind);

    internal static FoldResult Fold(RootKind root, UnitLinks links, TerminalKind terminal)
    {
        var walked = Walk(root, links, terminal);
        return walked.Accepted && SkipTree.FirstLinkPast(root, links, DeadSkipBound) is { } link
            ? FoldResult.Refuse(RefusalReason.CodeSize, link)
            : walked;
    }

    internal static FoldResult Walk(RootKind root, IEnumerable<OperatorKind> operators, TerminalKind terminal) =>
        Walk(root, UnitLinks.Of(operators), terminal);

    internal static FoldResult Walk(RootKind root, UnitLinks links, TerminalKind terminal)
    {
        var state = Start(root);
        for (var index = 0; index < links.Count; index++)
        {
            if (links.Edge(state, index) is not { } edge)
            {
                return FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, index);
            }

            state = edge.Next;
        }

        return links.Read(state, links.Count) is { } read && read.Answer(terminal) is not null
            ? FoldResult.Accept(read)
            : FoldResult.Refuse(RefusalReason.LinkOutsideUnitTable, links.Count);
    }
}
