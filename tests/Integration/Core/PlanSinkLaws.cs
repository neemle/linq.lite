using LinqLite.Emit;
using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// The laws of the sinks that count, search and pick, written as loops; the other two law files join them here.
internal static class PlanSinkLaws<T>
{
    private const string NoElements = "Sequence contains no elements";

    private const string NoMatch = "Sequence contains no matching element";

    public static readonly Dictionary<TerminalKind, Func<PlanStream<T>, object?>> All = new(Counting()
        .Concat(Searching()).Concat(Picking()).Concat(PlanReductionLaws<T>.Rows).Concat(PlanOrderLaws<T>.Rows)
        .Concat(PlanBuildLaws<T>.Rows));

    private static Dictionary<TerminalKind, Func<PlanStream<T>, object?>> Counting() => new()
    {
        [TerminalKind.Count] = Counted,
        [TerminalKind.LongCount] = stream => (long)Walked(stream.Items),
        [TerminalKind.CountPredicate] = stream => Walked(Passing(stream, true)),
        [TerminalKind.LongCountPredicate] = stream => (long)Walked(Passing(stream, true)),
    };

    private static Dictionary<TerminalKind, Func<PlanStream<T>, object?>> Searching() => new()
    {
        [TerminalKind.Any] = Any,
        [TerminalKind.AnyPredicate] = stream => Some(Passing(stream, true)),
        [TerminalKind.AllPredicate] = All1,
        [TerminalKind.Contains] = stream => Holds(stream, EqualityComparer<T>.Default),
        [TerminalKind.ContainsComparer] = stream =>
            Holds(stream, stream.At<IEqualityComparer<T>?>(1) ?? EqualityComparer<T>.Default),
    };

    private static Dictionary<TerminalKind, Func<PlanStream<T>, object?>> Picking() => new()
    {
        [TerminalKind.First] = stream => First(stream, false, NoElements),
        [TerminalKind.FirstOrDefault] = stream => First(stream, false, null),
        [TerminalKind.FirstPredicate] = stream => First(stream, true, NoMatch),
        [TerminalKind.FirstOrDefaultPredicate] = stream => First(stream, true, null),
        [TerminalKind.LastPredicate] = stream => Last(stream, NoMatch),
        [TerminalKind.LastOrDefaultPredicate] = stream => Last(stream, null),
        [TerminalKind.Single] = stream => Only(stream, false, NoElements),
        [TerminalKind.SingleOrDefault] = stream => Only(stream, false, null),
        [TerminalKind.SinglePredicate] = stream => Only(stream, true, NoMatch),
        [TerminalKind.SingleOrDefaultPredicate] = stream => Only(stream, true, null),
    };

    // A free count is the length; a walk runs the lambdas first; an unknown count is counted.
    private static object Counted(PlanStream<T> stream)
    {
        if (stream.Capabilities.Count == CountCost.Unknown)
        {
            return Walked(stream.Items);
        }

        if (stream.Capabilities.Count == CountCost.Walk && stream.Laws.WalksAKnownCount)
        {
            Walked(stream.Items);
        }

        return stream.Length;
    }

    private static int Walked(IEnumerable<T> items)
    {
        var count = 0;
        foreach (var _ in items)
        {
            count++;
        }

        return count;
    }

    private static IEnumerable<T> Passing(PlanStream<T> stream, bool tested)
    {
        foreach (var item in stream.Items)
        {
            if (!tested || stream.At<Func<T, bool>>(0)(item))
            {
                yield return item;
            }
        }
    }

    // Over a count read cheaply no element is made.
    private static object Any(PlanStream<T> stream) => stream.Sized && stream.Laws.AnyReadsACheapCount
        ? stream.Length != 0
        : Some(stream.Items);

    private static bool Some(IEnumerable<T> items)
    {
        using var walk = items.GetEnumerator();
        return walk.MoveNext();
    }

    private static object All1(PlanStream<T> stream)
    {
        foreach (var item in stream.Items)
        {
            if (!stream.At<Func<T, bool>>(0)(item))
            {
                return false;
            }
        }

        return true;
    }

    private static bool Holds(PlanStream<T> stream, IEqualityComparer<T> equality)
    {
        foreach (var item in stream.Items)
        {
            if (equality.Equals(item, stream.At<T>(0)))
            {
                return true;
            }
        }

        return false;
    }

    private static object? First(PlanStream<T> stream, bool tested, string? refusal)
    {
        foreach (var item in Passing(stream, tested))
        {
            return item;
        }

        return Missing(refusal);
    }

    private static object? Last(PlanStream<T> stream, string? refusal)
    {
        var found = false;
        var kept = default(T);
        foreach (var item in Passing(stream, true))
        {
            (found, kept) = (true, item);
        }

        return found ? kept : Missing(refusal);
    }

    private static object? Only(PlanStream<T> stream, bool tested, string? refusal)
    {
        var found = false;
        var kept = default(T);
        foreach (var item in Passing(stream, tested))
        {
            if (found)
            {
                var what = tested ? "matching element" : "element";
                throw new InvalidOperationException("Sequence contains more than one " + what);
            }

            (found, kept) = (true, item);
        }

        return found ? kept : Missing(refusal);
    }

    private static object? Missing(string? refusal) =>
        refusal is null ? default(T) : throw new InvalidOperationException(refusal);
}
