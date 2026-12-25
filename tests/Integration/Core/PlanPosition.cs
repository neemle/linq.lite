using LinqLite.Emit;
using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// The laws of Last and ElementAt: one element by its position, met first from the end, or counted and kept in turn.
internal sealed class PlanPosition(Capabilities capabilities, int size)
{
    public static readonly TerminalKind[] Kinds =
        [TerminalKind.Last, TerminalKind.LastOrDefault, TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault];

    private int _last;

    // The source walked in turn as the frame hands it on, and one of its positions.
    public required IEnumerable<object?> Walked { get; init; }

    public required Func<int, object?> Read { get; init; }

    // The stages behind a stream: those whose selectors are left out, or the others.
    public required Func<bool, IEnumerable<object?>, IEnumerable<object?>> Staged { get; init; }

    public object? Answer(TerminalKind kind, object? index, object? nothing)
    {
        var indexed = kind is TerminalKind.ElementAt or TerminalKind.ElementAtOrDefault;
        var byPosition = capabilities.Access == AccessKind.Indexed && capabilities.Elided.Length > 0;
        var found = byPosition ? At(indexed ? (int)index! : size - 1)
            : indexed ? Counted((int)index!)
            : Final();
        return found is { } hit ? hit.Item1
            : kind == TerminalKind.Last ? throw new InvalidOperationException("Sequence contains no elements")
            : kind == TerminalKind.ElementAt ? throw new ArgumentOutOfRangeException("index")
            : nothing;
    }

    private ValueTuple<object?>? At(int position) =>
        (uint)position < (uint)size ? Mapped(Read(position)) : null;

    private ValueTuple<object?> Mapped(object? item) => new(Staged(true, [item]).Single());

    private ValueTuple<object?>? Counted(int index)
    {
        if (index < 0)
        {
            return null;
        }

        foreach (var item in Staged(false, Walked))
        {
            if (index-- == 0)
            {
                return Mapped(item);
            }
        }

        return null;
    }

    // From the end the element is read once more; in turn the last one is kept and mapped behind the walk.
    private ValueTuple<object?>? Final()
    {
        if (capabilities.Order == ElementOrder.Reversed)
        {
            foreach (var _ in Staged(false, FromTheEnd()))
            {
                return Mapped(Read(_last));
            }

            return null;
        }

        var found = false;
        object? kept = null;
        foreach (var item in Staged(false, Walked))
        {
            (found, kept) = (true, item);
        }

        return found ? Mapped(kept) : null;
    }

    private IEnumerable<object?> FromTheEnd()
    {
        for (_last = size - 1; _last >= 0; _last--)
        {
            yield return Read(_last);
        }
    }
}
