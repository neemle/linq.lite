using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// The laws of the folds: sums, averages and number extremes pass over nulls; Aggregate seeds from the first element.
internal static class PlanReductionLaws<T>
{
    private const string NoElements = "Sequence contains no elements";

    public static readonly Dictionary<TerminalKind, Func<PlanStream<T>, object?>> Rows = new()
    {
        [TerminalKind.Sum] = stream => checked((int)Totals(Wide(stream)).Sum),
        [TerminalKind.SumNumber] = stream => (long?)Totals(stream.Items.Cast<long?>()).Sum,
        [TerminalKind.SumSelector] = stream => (long?)Totals(Selected(stream)).Sum,
        [TerminalKind.Average] = stream => Averaged(Wide(stream)) ?? throw new InvalidOperationException(NoElements),
        [TerminalKind.AverageSelector] = stream => Averaged(Selected(stream)),
        [TerminalKind.Min] = stream =>
            (int)(Extreme(Wide(stream), -1) ?? throw stream.Refusal(() => Enumerable.Min(Array.Empty<int>()))),
        [TerminalKind.Max] = stream =>
            (int)(Extreme(Wide(stream), 1) ?? throw stream.Refusal(() => Enumerable.Max(Array.Empty<int>()))),
        [TerminalKind.MinNumber] = stream => Extreme(stream.Items.Cast<long?>(), -1),
        [TerminalKind.MaxNumber] = stream => Extreme(stream.Items.Cast<long?>(), 1),
        [TerminalKind.MinSelector] = stream => Extreme(Selected(stream), -1),
        [TerminalKind.MaxSelector] = stream => Extreme(Selected(stream), 1),
        [TerminalKind.Aggregate] = Unseeded,
        [TerminalKind.AggregateSeed] = stream => Seeded(stream),
        [TerminalKind.AggregateSelector] = stream => stream.At<Func<string, int>>(2)(Seeded(stream)),
    };

    private static IEnumerable<long?> Wide(PlanStream<T> stream)
    {
        foreach (var item in stream.Items)
        {
            yield return (int)(object)item!;
        }
    }

    private static IEnumerable<long?> Selected(PlanStream<T> stream)
    {
        foreach (var item in stream.Items)
        {
            yield return stream.At<Func<T, long?>>(0)(item);
        }
    }

    private static (long Sum, long Count) Totals(IEnumerable<long?> values)
    {
        long sum = 0;
        long count = 0;
        foreach (var value in values)
        {
            if (value is { } number)
            {
                sum = checked(sum + number);
                count++;
            }
        }

        return (sum, count);
    }

    private static double? Averaged(IEnumerable<long?> values)
    {
        var (sum, count) = Totals(values);
        return count == 0 ? null : (double)sum / count;
    }

    private static long? Extreme(IEnumerable<long?> values, int sign)
    {
        long? extreme = null;
        foreach (var value in values)
        {
            if (value is { } number && (extreme is null || number.CompareTo(extreme.Value) == sign))
            {
                extreme = number;
            }
        }

        return extreme;
    }

    private static object? Unseeded(PlanStream<T> stream)
    {
        var found = false;
        var total = default(T);
        foreach (var item in stream.Items)
        {
            total = found ? stream.At<Func<T, T, T>>(0)(total!, item) : item;
            found = true;
        }

        return found ? total : throw new InvalidOperationException(NoElements);
    }

    private static string Seeded(PlanStream<T> stream)
    {
        var total = stream.At<string>(0);
        foreach (var item in stream.Items)
        {
            total = stream.At<Func<string, T, string>>(1)(total, item);
        }

        return total;
    }
}
