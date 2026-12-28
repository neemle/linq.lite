using LinqLite.Emit;
using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// The laws of the sinks that build a collection, and of SequenceEqual, which pulls a second one.
internal static class PlanBuildLaws<T>
{
    public static readonly Dictionary<TerminalKind, Func<PlanStream<T>, object?>> Rows = new()
    {
        [TerminalKind.ToArray] = Array1,
        [TerminalKind.ToList] = Listed,
        [TerminalKind.ToHashSet] = Set,
        [TerminalKind.ToDictionary] = stream => Map(stream, item => item),
        [TerminalKind.ToDictionaryElements] = stream => Map(stream, stream.At<Func<T, string>>(1)),
        [TerminalKind.SequenceEqual] = stream => Equal(stream),
    };

    // A known count over positions sizes the array ahead; else the elements are gathered.
    private static object Array1(PlanStream<T> stream)
    {
        if (stream.Sized)
        {
            var made = new T[stream.Length];
            var at = 0;
            foreach (var item in stream.Items)
            {
                made[at++] = item;
            }

            return made;
        }

        var held = Gathered(stream);
        if (held.Count > 0)
        {
            return held.ToArray();
        }

        return stream.Laws.SharesTheEmptyArray ? System.Array.Empty<T>() : new T[0];
    }

    private static List<T> Gathered(PlanStream<T> stream)
    {
        var held = new List<T>();
        foreach (var item in stream.Items)
        {
            held.Add(item);
        }

        return held;
    }

    // Sized or gathered, the list has room for exactly its elements.
    private static object Listed(PlanStream<T> stream)
    {
        var held = Gathered(stream);
        var made = new List<T>(held.Count);
        made.AddRange(held);
        return made;
    }

    private static object Set(PlanStream<T> stream)
    {
        var set = new HashSet<T>();
        foreach (var item in stream.Items)
        {
            set.Add(item);
        }

        return set;
    }

    // The key, then the element, then Add; a count read ahead sizes the dictionary.
    private static object Map<TValue>(PlanStream<T> stream, Func<T, TValue> element)
    {
        var counted = stream.Capabilities.Count != CountCost.Unknown;
        var map = new Dictionary<int, TValue>(counted ? stream.Length : 0);
        foreach (var item in stream.Items)
        {
            map.Add(stream.At<Func<T, int>>(0)(item), element(item));
        }

        return map;
    }

    // Over an empty array handed on a collection is asked for its count before anything is enumerated.
    private static bool Equal(PlanStream<T> stream)
    {
        var second = stream.At<IEnumerable<T>>(0);
        if (stream.Handed && second is ICollection<T> collection)
        {
            if (collection.Count != 0)
            {
                return false;
            }

            if (collection is IList<T>)
            {
                return true;
            }
        }

        using var others = second.GetEnumerator();
        foreach (var item in stream.Items)
        {
            if (!others.MoveNext() || !EqualityComparer<T>.Default.Equals(item, others.Current))
            {
                return false;
            }
        }

        return !others.MoveNext();
    }
}
