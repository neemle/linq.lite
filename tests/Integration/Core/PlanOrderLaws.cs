using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// The laws of Min, Max, MinBy and MaxBy by an order: nulls are passed over and the first of equals stays.
internal static class PlanOrderLaws<T>
{
    public static readonly Dictionary<TerminalKind, Func<PlanStream<T>, object?>> Rows = new()
    {
        [TerminalKind.MinElement] = stream => Best(stream.Items, Comparer<T>.Default, -1,
            () => stream.Refusal(() => Enumerable.Min<T>(Array.Empty<T>()))),
        [TerminalKind.MaxElement] = stream => Best(stream.Items, Comparer<T>.Default, 1,
            () => stream.Refusal(() => Enumerable.Max<T>(Array.Empty<T>()))),
        [TerminalKind.MinComparer] = stream => Best(stream.Items, Given(stream, 0), -1,
            () => stream.Refusal(() => Enumerable.Min(Array.Empty<T>(), Given(stream, 0)))),
        [TerminalKind.MaxComparer] = stream => Best(stream.Items, Given(stream, 0), 1,
            () => stream.Refusal(() => Enumerable.Max(Array.Empty<T>(), Given(stream, 0)))),
        [TerminalKind.MinProjected] = stream => Best(Projected(stream), Comparer<string?>.Default, -1, null),
        [TerminalKind.MaxProjected] = stream => Best(Projected(stream), Comparer<string?>.Default, 1, null),
        [TerminalKind.MinBy] = stream => Keyed(stream, Comparer<string?>.Default, -1),
        [TerminalKind.MaxBy] = stream => Keyed(stream, Comparer<string?>.Default, 1),
        [TerminalKind.MinByComparer] = stream => Keyed(stream, Ordering(stream), -1),
        [TerminalKind.MaxByComparer] = stream => Keyed(stream, Ordering(stream), 1),
    };

    private static IComparer<T> Given(PlanStream<T> stream, int at) =>
        stream.At<IComparer<T>?>(at) ?? Comparer<T>.Default;

    private static IComparer<string?> Ordering(PlanStream<T> stream) =>
        stream.At<IComparer<string?>?>(1) ?? Comparer<string?>.Default;

    private static IEnumerable<string?> Projected(PlanStream<T> stream)
    {
        foreach (var item in stream.Items)
        {
            yield return stream.At<Func<T, string?>>(0)(item);
        }
    }

    // Over nothing a type that has a null answers it and any other refuses.
    private static TValue Best<TValue>(
        IEnumerable<TValue> values,
        IComparer<TValue> order,
        int sign,
        Func<InvalidOperationException>? refusal)
    {
        var found = false;
        var best = default(TValue);
        foreach (var value in values)
        {
            if (value is not null && (!found || Math.Sign(order.Compare(value, best!)) == sign))
            {
                (found, best) = (true, value);
            }
        }

        return found || default(TValue) is null
            ? best!
            : throw refusal!();
    }

    // The first element is taken whatever its key; a null key yields to the first key that is not null.
    private static object? Keyed(PlanStream<T> stream, IComparer<string?> order, int sign)
    {
        var found = false;
        var chosen = default(T);
        string? best = null;
        foreach (var item in stream.Items)
        {
            var key = stream.At<Func<T, string?>>(0)(item);
            if (!found || (key is not null && (best is null || Math.Sign(order.Compare(key, best)) == sign)))
            {
                (found, chosen, best) = (true, item, key);
            }
        }

        return found || default(T) is null
            ? chosen
            : throw stream.Refusal(() => Enumerable.MinBy(Array.Empty<T>(), stream.At<Func<T, string?>>(0)));
    }
}
