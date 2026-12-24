using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace LinqLite.Emit;

// Follows a chain through the classes of the size-optimised System.Linq and splits where a call decides the class.
internal sealed class SizeOptGrowth(ChainPlan plan)
{
    private const int FormBound = 4;

    // A chain is given up before its unmerged forms are many: they double with every Skip that may skip nothing.
    private const int GrowthBound = 64;

    private static readonly HashSet<TerminalKind> Deferring =
    [
        TerminalKind.Last, TerminalKind.LastOrDefault, TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault,
    ];

    private int _grown;

    public static bool Defers(TerminalKind terminal) => Deferring.Contains(terminal);

    // Null where the forms are more than the code is worth: the chain is then System.Linq's.
    public SizeOptTree? Grown()
    {
        var known = Enumerable.Range(0, plan.Stages.Length)
            .Select(stage => (Stage: stage, Value: ValueTypes.Known(plan.Stages[stage].ResultElementType)))
            .Where(pair => pair.Value is not null)
            .ToImmutableDictionary(pair => pair.Stage, pair => pair.Value == true);
        var tree = From(0, SizeOptObject.Root, [], known);
        return _grown > GrowthBound || tree.Forms.Count() > FormBound ? null : tree;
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
            if (op == OperatorKind.Skip && built.KeptBySkip)
            {
                return Skipped(link, built, idle, toValue);
            }

            var known = toValue.TryGetValue(link, out var value);
            if (!known && op == OperatorKind.Select && !built.Next(op, true).ReadsAs(built.Next(op, false)))
            {
                return Joined(
                    new SizeOptTest([], link),
                    From(link + 1, built.Next(op, true), idle, toValue.Add(link, true)),
                    From(link + 1, built.Next(op, false), idle, toValue.Add(link, false)));
            }

            built = built.Next(op, value);
        }

        _grown++;
        return Ended(idle, toValue);
    }

    private SizeOptTree Skipped(
        int link,
        SizeOptObject built,
        ImmutableArray<int> idle,
        ImmutableDictionary<int, bool> toValue)
    {
        var end = link;
        while (end < plan.Stages.Length && plan.Stages[end].Operator == OperatorKind.Skip)
        {
            end++;
        }

        int[] run = [.. Enumerable.Range(link, end - link)];
        return Joined(
            new SizeOptTest([.. run]),
            From(end, built, idle.AddRange(run), toValue),
            From(end, built.Next(OperatorKind.Skip, false), idle, toValue));
    }

    // Last and ElementAt defer the selectors from the last one that gives a value type on: asked from the end back.
    private SizeOptTree Ended(ImmutableArray<int> idle, ImmutableDictionary<int, bool> toValue)
    {
        var form = SizeOptForm.Of(plan, idle, toValue);
        var tree = new SizeOptTree(form);
        var under = form.Built.Kind == SizeOptKind.IEnumerableSkipTake ? form.Groups[^1].Links : [];
        foreach (var stage in Defers(plan.Terminal.Kind) ? Undecided([.. idle, .. under], toValue) : [])
        {
            var typed = new SizeOptTree(SizeOptForm.Of(plan, idle, toValue.Add(stage, true)));
            tree = Joined(new SizeOptTest([], stage), typed, tree);
        }

        return tree;
    }

    // The Selects without a known result type that System.Linq combines when the result is a reference, in order.
    private IEnumerable<int> Undecided(ImmutableArray<int> idle, ImmutableDictionary<int, bool> toValue)
    {
        var built = SizeOptObject.Root;
        var open = new List<int>();
        foreach (var stage in Enumerable.Range(0, plan.Stages.Length).Except(idle))
        {
            var op = plan.Stages[stage].Operator;
            var known = toValue.TryGetValue(stage, out var value);
            if (op != OperatorKind.Select || value || !built.Defers)
            {
                open.Clear();
            }

            if (op == OperatorKind.Select && !known && built.Next(op, true) != built.Next(op, false))
            {
                open.Add(stage);
            }

            built = built.Next(op, value);
        }

        return open;
    }

    // The Skips of the run move no bound where the test holds, so equal readings need one form: the one that has them.
    private SizeOptTree Joined(SizeOptTest test, SizeOptTree yes, SizeOptTree no) =>
        yes.Matches(no, (one, other) => Reading(one, []) == Reading(other, [.. test.Idle]))
            ? no
            : new SizeOptTree(test, yes, no);

    // All a terminal sees of a form: how a list is read, what a window answers, what Last defers, what the counts cut.
    private (bool Live, bool Asked, int Deferred, string Groups) Reading(SizeOptForm form, int[] idle)
    {
        var terminal = plan.Terminal.Kind;
        var list = plan.Root == RootKind.List;
        var asked = form.Built.IsWindow && (terminal == TerminalKind.Count || Defers(terminal));
        var groups = form.Groups
            .Select(group => (group.Window, Links: group.Links.Except(idle).ToList()))
            .Where(group => group.Links.Count > 0)
            .Select(group => (group.Window ? "window " : "count ") + string.Join(",", group.Links));
        return (
            list && form.Built.OverWindow,
            list && asked,
            Defers(terminal) ? Deferred(form) : 0,
            string.Join(";", groups));
    }

    private int Deferred(SizeOptForm form)
    {
        var last = plan.Terminal.Kind is TerminalKind.Last or TerminalKind.LastOrDefault;
        var cut = form.Built.IsWindow ? 0
            : form.Built.Kind != SizeOptKind.IEnumerableSkipTake ? form.Cut
            : last ? plan.Stages.Length
            : form.Without(plan, form.Groups[^1].Links).Cut;
        return plan.Stages.Skip(cut).Count(stage => OperatorTraits.Maps(stage.Operator));
    }
}
