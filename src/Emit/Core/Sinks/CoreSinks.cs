using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// Every terminal kind has a sink the planner admits for every Where and Select chain.
internal static class CoreSinks
{
    private static readonly Dictionary<TerminalKind, ISink> Known = new[]
    {
        Each(
            kind => new CountSink(kind),
            TerminalKind.Count, TerminalKind.LongCount,
            TerminalKind.CountPredicate, TerminalKind.LongCountPredicate),
        Each(
            kind => new SumSink(kind),
            TerminalKind.Sum, TerminalKind.SumNumber, TerminalKind.SumSelector,
            TerminalKind.Average, TerminalKind.AverageSelector),
        Each(
            kind => new FoldSink(kind),
            TerminalKind.Aggregate, TerminalKind.AggregateSeed, TerminalKind.AggregateSelector),
        Each(
            kind => new SearchSink(kind),
            TerminalKind.Any, TerminalKind.AnyPredicate, TerminalKind.AllPredicate,
            TerminalKind.Contains, TerminalKind.ContainsComparer),
        Each(
            kind => new ElementSink(kind),
            TerminalKind.First, TerminalKind.FirstOrDefault,
            TerminalKind.FirstPredicate, TerminalKind.FirstOrDefaultPredicate,
            TerminalKind.LastPredicate, TerminalKind.LastOrDefaultPredicate,
            TerminalKind.Single, TerminalKind.SingleOrDefault,
            TerminalKind.SinglePredicate, TerminalKind.SingleOrDefaultPredicate),
        Each(
            kind => new ExtremeSink(kind),
            TerminalKind.Min, TerminalKind.Max, TerminalKind.MinNumber, TerminalKind.MaxNumber,
            TerminalKind.MinSelector, TerminalKind.MaxSelector),
        Each(
            kind => new OrderedSink(kind),
            TerminalKind.MinElement, TerminalKind.MaxElement, TerminalKind.MinComparer, TerminalKind.MaxComparer,
            TerminalKind.MinProjected, TerminalKind.MaxProjected, TerminalKind.MinBy, TerminalKind.MaxBy,
            TerminalKind.MinByComparer, TerminalKind.MaxByComparer),
        Each(kind => new CollectSink(kind), TerminalKind.ToArray, TerminalKind.ToList, TerminalKind.ToHashSet),
        Each(kind => new KeyedSink(kind), TerminalKind.ToDictionary, TerminalKind.ToDictionaryElements),
        Each(_ => new CompareSink(), TerminalKind.SequenceEqual),
        Each(
            kind => new PositionSink(kind),
            TerminalKind.Last, TerminalKind.LastOrDefault, TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault),
    }.SelectMany(sinks => sinks).ToDictionary(sink => sink.Kind);

    public static bool Has(TerminalKind kind) => Known.ContainsKey(kind);

    public static ISink Of(TerminalKind kind) => Known[kind];

    private static IEnumerable<ISink> Each(Func<TerminalKind, ISink> sink, params TerminalKind[] kinds) =>
        kinds.Select(sink);
}
