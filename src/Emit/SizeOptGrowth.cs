using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace LinqLite.Emit;

// Follows a chain through the classes of the size-optimised System.Linq and splits where a call decides the class.
internal sealed class SizeOptGrowth(ChainPlan plan)
{
    private const int GrowthBound = 64;

    private static readonly HashSet<TerminalKind> Deferring =
    [
        TerminalKind.Last, TerminalKind.LastOrDefault, TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault,
    ];

    private int _grown;

    public static bool Defers(TerminalKind terminal) => Deferring.Contains(terminal);

    public SizeOptTree? Grown()
    {
        var known = Enumerable.Range(0, plan.Stages.Length)
            .Select(stage => (Stage: stage, Value: ValueTypes.Known(plan.Stages[stage].ResultElementType)))
            .Where(pair => pair.Value is not null)
            .ToImmutableDictionary(pair => pair.Stage, pair => pair.Value == true);
        var moved = Enumerable.Range(0, plan.Stages.Length)
            .TakeWhile(stage => RootTraits.Narrows(plan, stage))
            .ToImmutableArray();
        var tree = From(moved.Length, SizeOptObject.RootOf(plan.Root), moved, known);
        return _grown > GrowthBound ? null : tree;
    }

    private SizeOptTree From(
        int start,
        SizeOptObject built,
        ImmutableArray<int> idle,
        ImmutableDictionary<int, bool> toValue)
    {
        for (var link = start; link < plan.Stages.Length && _grown <= GrowthBound; link++)
        {
            var op = plan.Stages[link].Operator;
            if (op == OperatorKind.Skip && built.KeptBySkip && !Rejoins(link, built))
            {
                return Skipped(link, built, idle, toValue);
            }

            var known = toValue.TryGetValue(link, out var value);
            if (!known && op == OperatorKind.Select && Differs(built.Next(op, true), built.Next(op, false)))
            {
                return Joined(
                    new SizeOptTest([], link),
                    From(link + 1, built.Next(op, true), idle, toValue.Add(link, true)),
                    From(link + 1, built.Next(op, false), idle, toValue.Add(link, false)));
            }

            built = built.Next(op, value);
        }

        _grown++;
        return new SizeOptTree(SizeOptForm.Of(plan, idle, toValue));
    }

    // Over an enumerated source the two also differ in when the kept element is selected: after the Dispose or before.
    private bool Differs(SizeOptObject value, SizeOptObject reference) =>
        !value.ReadsAs(reference) || SelectsLate(value) != SelectsLate(reference);

    private bool SelectsLate(SizeOptObject built) => built.SelectsOverAFilter
        && plan.Root is RootKind.Collection or RootKind.Listed
        && plan.Terminal.Kind is TerminalKind.Last or TerminalKind.LastOrDefault;

    private bool Rejoins(int link, SizeOptObject built)
    {
        var end = RunEnd(link);
        var skipped = built.Next(OperatorKind.Skip, false);
        var taken = built.Next(OperatorKind.Take, false);
        return end < plan.Stages.Length && plan.Stages[end].Operator == OperatorKind.Take
            && taken == skipped.Next(OperatorKind.Take, false)
            && skipped.Narrows && (built.Narrows || skipped.IsWindow == taken.IsWindow);
    }

    private int RunEnd(int link)
    {
        var end = link;
        while (end < plan.Stages.Length && plan.Stages[end].Operator == OperatorKind.Skip)
        {
            end++;
        }

        return end;
    }

    private SizeOptTree Skipped(
        int link,
        SizeOptObject built,
        ImmutableArray<int> idle,
        ImmutableDictionary<int, bool> toValue)
    {
        var end = RunEnd(link);
        int[] run = [.. Enumerable.Range(link, end - link)];
        return Joined(
            new SizeOptTest([.. run]),
            From(end, built, idle.AddRange(run), toValue),
            From(end, built.Next(OperatorKind.Skip, false), idle, toValue));
    }

    private SizeOptTree Joined(SizeOptTest test, SizeOptTree yes, SizeOptTree no) =>
        yes.Matches(no, (one, other) => Reading(one, []) == Reading(other, [.. test.Idle]))
            ? no
            : new SizeOptTree(test, yes, no);

    private (bool Live, bool Asked, bool Late, string Deferred, string Groups) Reading(SizeOptForm form, int[] idle)
    {
        var terminal = plan.Terminal.Kind;
        var list = plan.Root is RootKind.List or RootKind.Listed;
        var asked = form.Built.IsWindow && (terminal == TerminalKind.Count || Defers(terminal));
        var groups = form.Groups
            .Select(group => (group.Window, Links: group.Links.Except(idle).ToList()))
            .Where(group => group.Links.Count > 0)
            .Select(group => (group.Window ? "window " : "count ") + string.Join(",", group.Links));
        return (
            list && form.Built.OverWindow,
            list && asked,
            SelectsLate(form.Built),
            Defers(terminal) ? Deferred(form) : string.Empty,
            string.Join(";", groups));
    }

    private string Deferred(SizeOptForm form)
    {
        var deferring = form.Deferring(plan);
        var cut = form.Built.IsWindow ? 0 : deferring?.Cut ?? plan.Stages.Length;
        var maps = plan.Stages.Skip(cut).Count(stage => OperatorTraits.Maps(stage.Operator));
        return maps + ":" + string.Join(",", deferring?.Undecided ?? []);
    }
}
