using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// The terminal call of the reference: System.Linq's own method for each kind the core has a sink for.
internal static class PlanEnds<T>
{
    public static readonly Dictionary<TerminalKind, Func<IEnumerable<T>, object?[], object?>> Rows = new()
    {
        [TerminalKind.Count] = (s, _) => s.Count(),
        [TerminalKind.LongCount] = (s, _) => s.LongCount(),
        [TerminalKind.CountPredicate] = (s, g) => s.Count(At<Func<T, bool>>(g, 0)),
        [TerminalKind.LongCountPredicate] = (s, g) => s.LongCount(At<Func<T, bool>>(g, 0)),
        [TerminalKind.Sum] = (s, _) => Ints(s).Sum(),
        [TerminalKind.SumNumber] = (s, _) => Longs(s).Sum(),
        [TerminalKind.SumSelector] = (s, g) => s.Sum(At<Func<T, long?>>(g, 0)),
        [TerminalKind.Average] = (s, _) => Ints(s).Average(),
        [TerminalKind.AverageSelector] = (s, g) => s.Average(At<Func<T, long?>>(g, 0)),
        [TerminalKind.Min] = (s, _) => Ints(s).Min(),
        [TerminalKind.Max] = (s, _) => Ints(s).Max(),
        [TerminalKind.MinNumber] = (s, _) => Longs(s).Min(),
        [TerminalKind.MaxNumber] = (s, _) => Longs(s).Max(),
        [TerminalKind.MinSelector] = (s, g) => s.Min(At<Func<T, long?>>(g, 0)),
        [TerminalKind.MaxSelector] = (s, g) => s.Max(At<Func<T, long?>>(g, 0)),
        [TerminalKind.Aggregate] = (s, g) => s.Aggregate(At<Func<T, T, T>>(g, 0)),
        [TerminalKind.AggregateSeed] = (s, g) => s.Aggregate(At<string>(g, 0), At<Func<string, T, string>>(g, 1)),
        [TerminalKind.AggregateSelector] = (s, g) =>
            s.Aggregate(At<string>(g, 0), At<Func<string, T, string>>(g, 1), At<Func<string, int>>(g, 2)),
        [TerminalKind.Any] = (s, _) => s.Any(),
        [TerminalKind.AnyPredicate] = (s, g) => s.Any(At<Func<T, bool>>(g, 0)),
        [TerminalKind.AllPredicate] = (s, g) => s.All(At<Func<T, bool>>(g, 0)),
        [TerminalKind.Contains] = (s, g) => s.Contains(At<T>(g, 0)),
        [TerminalKind.ContainsComparer] = (s, g) => s.Contains(At<T>(g, 0), At<IEqualityComparer<T>?>(g, 1)),
        [TerminalKind.First] = (s, _) => s.First(),
        [TerminalKind.FirstOrDefault] = (s, _) => s.FirstOrDefault(),
        [TerminalKind.FirstPredicate] = (s, g) => s.First(At<Func<T, bool>>(g, 0)),
        [TerminalKind.FirstOrDefaultPredicate] = (s, g) => s.FirstOrDefault(At<Func<T, bool>>(g, 0)),
        [TerminalKind.LastPredicate] = (s, g) => s.Last(At<Func<T, bool>>(g, 0)),
        [TerminalKind.LastOrDefaultPredicate] = (s, g) => s.LastOrDefault(At<Func<T, bool>>(g, 0)),
        [TerminalKind.Last] = (s, _) => s.Last(),
        [TerminalKind.LastOrDefault] = (s, _) => s.LastOrDefault(),
        [TerminalKind.ElementAt] = (s, g) => s.ElementAt(At<int>(g, 0)),
        [TerminalKind.ElementAtOrDefault] = (s, g) => s.ElementAtOrDefault(At<int>(g, 0)),
        [TerminalKind.Single] = (s, _) => s.Single(),
        [TerminalKind.SingleOrDefault] = (s, _) => s.SingleOrDefault(),
        [TerminalKind.SinglePredicate] = (s, g) => s.Single(At<Func<T, bool>>(g, 0)),
        [TerminalKind.SingleOrDefaultPredicate] = (s, g) => s.SingleOrDefault(At<Func<T, bool>>(g, 0)),
        [TerminalKind.MinElement] = (s, _) => s.Min(),
        [TerminalKind.MaxElement] = (s, _) => s.Max(),
        [TerminalKind.MinComparer] = (s, g) => s.Min(At<IComparer<T>?>(g, 0)),
        [TerminalKind.MaxComparer] = (s, g) => s.Max(At<IComparer<T>?>(g, 0)),
        [TerminalKind.MinProjected] = (s, g) => s.Min(At<Func<T, string?>>(g, 0)),
        [TerminalKind.MaxProjected] = (s, g) => s.Max(At<Func<T, string?>>(g, 0)),
        [TerminalKind.MinBy] = (s, g) => s.MinBy(At<Func<T, string?>>(g, 0)),
        [TerminalKind.MaxBy] = (s, g) => s.MaxBy(At<Func<T, string?>>(g, 0)),
        [TerminalKind.MinByComparer] = (s, g) => s.MinBy(At<Func<T, string?>>(g, 0), At<IComparer<string?>?>(g, 1)),
        [TerminalKind.MaxByComparer] = (s, g) => s.MaxBy(At<Func<T, string?>>(g, 0), At<IComparer<string?>?>(g, 1)),
        [TerminalKind.ToArray] = (s, _) => s.ToArray(),
        [TerminalKind.ToList] = (s, _) => s.ToList(),
        [TerminalKind.ToHashSet] = (s, _) => s.ToHashSet(),
        [TerminalKind.ToDictionary] = (s, g) => s.ToDictionary(At<Func<T, int>>(g, 0)),
        [TerminalKind.ToDictionaryElements] = (s, g) =>
            s.ToDictionary(At<Func<T, int>>(g, 0), At<Func<T, string>>(g, 1)),
        [TerminalKind.SequenceEqual] = (s, g) => s.SequenceEqual(At<IEnumerable<T>>(g, 0)),
    };

    private static TArgument At<TArgument>(object?[] given, int at) => (TArgument)given[at]!;

    private static IEnumerable<int> Ints(IEnumerable<T> source) => (IEnumerable<int>)source;

    private static IEnumerable<long?> Longs(IEnumerable<T> source) => (IEnumerable<long?>)source;
}
