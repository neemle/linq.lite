using System.Diagnostics;
using System.Globalization;

// Efficiency evidence (LINQ-21/LINQ-24): allocated bytes and throughput per operation.
// The same source is built twice: plain LINQ (MeasureBaseline) and rewritten by the Linq.Lite host (Measure).
// Allocation is exact (GC.GetAllocatedBytesForCurrentThread); time is indicative only (single thread, no isolation).
internal static class Program
{
    private const int Size = 100_000;
    private static long sink;

    private static IEnumerable<int> Escaping(int[] source, int minimum) => source.Where(x => x > minimum).Select(x => x * 2);

    // Each row runs one untimed warm-up and then Repeats windows of the same iteration count; the reported figures are the minimum over the windows. Allocation noise only ever adds bytes to a window
    // (the PR #7 hosted run measured 65515.100 against 65496.000 for todictionary-queue: 7,640 bytes more in one 400-iteration window, one stray allocation quantum, while the same row was exact in
    // other windows), so the minimum is the allocation of the code itself, and a real regression, which adds bytes to every window, still raises it. Nothing is tolerated on top of the minimum.
    private const int Repeats = 5;

    private static void Report(string name, int iterations, Func<long> body)
    {
        sink += body(); // warm-up: JIT, static lambda caches
        double bestBytes = double.MaxValue, worstBytes = 0, bestNanoseconds = double.MaxValue;
        long check = 0;
        for (var repeat = 0; repeat < Repeats; repeat++)
        {
            // Nothing between the two reads of the allocation counter may allocate (a Stopwatch object would count as 24 bytes), and the average keeps its fraction:
            // 24 bytes over 200 iterations is 0.120 bytes/op, not 0.
            long local = 0;
            var before = GC.GetAllocatedBytesForCurrentThread();
            var start = Stopwatch.GetTimestamp();
            for (var i = 0; i < iterations; i++) local += body();
            var elapsed = Stopwatch.GetElapsedTime(start);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            sink += local;
            bestBytes = Math.Min(bestBytes, allocated / (double)iterations);
            worstBytes = Math.Max(worstBytes, allocated / (double)iterations);
            bestNanoseconds = Math.Min(bestNanoseconds, elapsed.TotalNanoseconds / iterations);
            check = local / iterations;
        }
        Console.WriteLine($"MEASURE {name} bytes/op={bestBytes.ToString("F3", CultureInfo.InvariantCulture)} ns/op={bestNanoseconds:F0} check={check} noise={(worstBytes - bestBytes).ToString("F3", CultureInfo.InvariantCulture)}");
    }

    private static void Main()
    {
        var data = new int[Size];
        for (var i = 0; i < data.Length; i++) data[i] = (i * 7919) % 1000;
        var items = new Item[1000];
        for (var i = 0; i < items.Length; i++) items[i] = new Item(i % 17, (i * 31) % 101);
        var longs = new long[Size]; var doubles = new double[Size]; var floats = new float[Size]; var decimals = new decimal[10_000]; var nullables = new int?[Size];
        for (var i = 0; i < Size; i++) { longs[i] = (long)data[i] * 100_003; doubles[i] = data[i] * 0.25; floats[i] = data[i] * 0.5f; nullables[i] = i % 5 == 0 ? null : data[i]; }
        for (var i = 0; i < decimals.Length; i++) decimals[i] = data[i] * 0.01m;
        var intList = new List<int>(data); var doubleList = new List<double>(doubles); IEnumerable<long> longQueue = new Queue<long>(longs);
        var limit = 500;
        const int N = 200;
        Report("where-select-sum", N, () => data.Where(x => x % 3 == 0).Select(x => x * 2).Sum());
        Report("where-count", N, () => data.Where(x => x > limit).Count());
        Report("count-predicate", N, () => data.Count(x => x > limit));
        Report("any-predicate", N, () => data.Any(x => x == 999) ? 1 : 0);
        Report("first-predicate", N, () => data.First(x => x > 990));
        Report("last-predicate", N, () => data.Last(x => x > 990));
        Report("min-max", N, () => data.Min() + data.Max()); // fallback
        Report("select-average", N, () => (long)data.Select(x => x + 1).Average());
        Report("takewhile-count", N, () => data.TakeWhile(x => x != 12345).Count());
        Report("skip-take-sum", N, () => data.Skip(10).Take(50_000).Sum());
        Report("aggregate", N, () => data.Aggregate(0L, (acc, x) => acc + x));
        Report("where-toarray", 50, () => data.Where(x => x % 10 == 0).ToArray().Length);
        Report("distinct-toarray", 20, () => data.Distinct().ToArray().Length);
        Report("orderby-toarray", 10, () => data.OrderBy(x => x).ToArray().Length);
        Report("items-orderby-thenby-select-toarray", 50, () => items.OrderBy(x => x.Group).ThenBy(x => x.Value).Select(x => x.Value).ToArray().Length);
        Report("foreach-where-select", N, () => { long s = 0; foreach (var v in data.Where(x => x > limit).Select(x => x + 1)) s += v; return s; });
        Report("query-syntax-foreach", N, () => { long s = 0; foreach (var v in from x in data where x > limit select x * 2) s += v; return s; });
        var dataList = new List<int>(data);
        Report("takewhile-orderby-toarray", 10, () => data.TakeWhile(x => x != 12345).OrderBy(x => x).ToArray().Length);
        Report("list-skip-take-reverse-toarray", 200, () => dataList.Skip(10).Take(1000).Reverse().ToArray().Length); // fallback
        Report("escaping-where-select-foreach", N, () => { long s = 0; foreach (var v in Escaping(data, limit)) s += v; return s; }); // helper: the query is in Escaping, which has its own site
        Report("escaping-where-select-sum", N, () => Escaping(data, limit).Sum()); // fallback
        Report("foreach-three-stages", N, () => { long s = 0; foreach (var v in data.Where(x => x > limit).Select(x => x * 2).Where(x => x % 3 == 0)) s += v; return s; });
        Report("let-query-foreach", N, () => { long s = 0; foreach (var v in from x in data let y = x * 2 where y > limit select y + 1) s += v; return s; });
        Report("longcount-where", N, () => data.Where(x => x > limit).LongCount());
        Report("elementat-where", N, () => data.Where(x => x > limit).ElementAt(40_000));
        Report("elementat-array", N, () => data.ElementAt(77_777));
        Report("tohashset-where", 20, () => data.Where(x => x % 7 == 0).ToHashSet().Count);
        Report("last-array", N, () => data.Last());
        var other = new int[5000];
        for (var i = 0; i < other.Length; i++) other[i] = (i * 104729) % 1500;
        var boxed = new object[20_000];
        for (var i = 0; i < boxed.Length; i++) boxed[i] = i % 3 == 0 ? "s" + (i % 10) : i;
        var unique = new int[16_384];
        for (var i = 0; i < unique.Length; i++) unique[i] = (i * 7919) % 16_411;
        var defaultComparer = EqualityComparer<int>.Default;
        var zeros16k = new int[16_384];
        var chunkSource = new int[1024];
        for (var i = 0; i < chunkSource.Length; i++) chunkSource[i] = i;
        Report("distinct-any-16k", 1000, () => zeros16k.Distinct().Any() ? 1 : 0);
        Report("distinct-first-16k", 1000, () => zeros16k.Distinct().First());
        Report("distinct-where-selective-toarray", 1000, () => unique.Where(x => x < 8).Distinct().ToArray().Length);
        Report("chunk-array-1024", 1000, () => chunkSource.Chunk(1024).ToArray().Length);
        Report("chunk-array-100x10", 1000, () => chunkSource.Chunk(100).ToArray().Length);
        Report("distinct-select-low-cardinality-16k", 1000, () => zeros16k.Distinct().Select(x => x + 1).ToArray().Length);
        Report("distinct-unique-toarray", 1000, () => unique.Distinct().ToArray().Length);
        Report("distinct-unique-comparer-toarray", 1000, () => unique.Distinct(defaultComparer).ToArray().Length);
        Report("distinct-unique-tolist", 5000, () => unique.Distinct().ToList().Count);
        Report("distinctby-toarray", 200, () => data.DistinctBy(x => x % 100).ToArray().Length);
        Report("intersect-toarray", 200, () => data.Intersect(other).ToArray().Length);
        Report("except-count", 200, () => data.Except(other).Count());
        Report("union-toarray", 200, () => data.Union(other).ToArray().Length);
        Report("order-toarray", 10, () => data.Order().ToArray().Length);
        Report("minby-array", N, () => data.MinBy(x => (x * 31) % 997));
        Report("maxby-items", N, () => items.MaxBy(x => x.Value)!.Value);
        Report("oftype-sum", 200, () => boxed.OfType<int>().Sum());
        Report("skiplast-toarray", 400, () => data.SkipLast(10).ToArray().Length);
        Report("takelast-toarray", 200, () => data.TakeLast(1000).ToArray().Length);
        // Numeric terminals (batch 14): bare and selector forms over arrays, lists and a queue; scalar results, so the generated code must not allocate
        Report("sum-int-array", N, () => data.Sum()); // fallback
        Report("sum-long-array", N, () => longs.Sum()); // fallback
        Report("average-int-array", N, () => (long)data.Average()); // fallback
        Report("sum-double-array", N, () => (long)doubles.Sum()); // fallback
        Report("sum-float-array", N, () => (long)floats.Sum()); // fallback
        Report("sum-decimal-array", N, () => (long)decimals.Sum()); // fallback
        Report("min-double-array", N, () => (long)doubles.Min()); // fallback
        Report("max-float-array", N, () => (long)floats.Max()); // fallback
        Report("max-nullable-array", N, () => data.Length + nullables.Max() ?? 0); // fallback
        Report("sum-int-list", N, () => intList.Sum()); // fallback
        Report("sum-long-queue", N, () => longQueue.Sum()); // fallback
        Report("sum-int-selector-array", N, () => data.Sum(x => x * 2));
        Report("sum-double-selector-list", N, () => (long)doubleList.Sum(x => x * 0.5));
        Report("average-decimal-selector", N, () => (long)decimals.Average(x => x * 2m));
        Report("min-long-selector-array", N, () => longs.Min(x => x ^ 5));
        Report("sum-where-double-list", N, () => (long)doubleList.Where(x => x > 0.25).Sum());
        Report("average-where-int-list", N, () => (long)intList.Where(x => x > 10).Average());
        Report("min-select-float", N, () => (long)floats.Select(x => x * 2).Min());
        // ToDictionary by source type and form: the result is allocated, so the gate is generated <= plain (capacity from Count, no growth)
        var keyed = new Keyed[2000]; for (var i = 0; i < keyed.Length; i++) keyed[i] = new Keyed(i * 3, i % 97);
        var keyedList = new List<Keyed>(keyed); IEnumerable<Keyed> keyedQueue = new Queue<Keyed>(keyed); IEqualityComparer<int> intComparer = EqualityComparer<int>.Default;
        Report("todictionary-array", 400, () => keyed.ToDictionary(x => x.Id).Count);
        Report("todictionary-list-element", 400, () => keyedList.ToDictionary(x => x.Id, x => x.Value).Count);
        Report("todictionary-queue", 400, () => keyedQueue.ToDictionary(x => x.Id).Count);
        Report("todictionary-array-comparer", 400, () => keyed.ToDictionary(x => x.Id, intComparer).Count);
        Report("todictionary-where-list", 400, () => keyedList.Where(x => x.Value > 10).ToDictionary(x => x.Id).Count);
        Report("todictionary-select-list", 400, () => keyedList.Select(x => x.Id).ToDictionary(x => x).Count);
        Report("todictionary-select-array-element", 400, () => keyed.Select(x => x.Id).ToDictionary(x => x, x => x * 2).Count);
        Report("todictionary-range-select", 400, () => Enumerable.Range(0, 2000).Select(x => x).ToDictionary(x => x).Count);
        Report("todictionary-range-select-element", 400, () => Enumerable.Range(0, 2000).Select(x => x + 1).ToDictionary(x => x, x => x).Count);
        // Joins and grouping (batch 18): the lookup is the BCL's own structure, so the generated code must not allocate more than Lookup and its groupings plus the result.
        var joinOuter = new int[2000]; var joinInner = new int[1000];
        for (var i = 0; i < joinOuter.Length; i++) joinOuter[i] = i % 500;
        for (var i = 0; i < joinInner.Length; i++) joinInner[i] = i * 3 % 700;
        Report("join-toarray", 100, () => joinOuter.Join(joinInner, x => x, y => y, (x, y) => x + y).ToArray().Length);
        Report("leftjoin-toarray", 100, () => joinOuter.LeftJoin(joinInner, x => x, y => y, (x, y) => x + y).ToArray().Length);
        Report("rightjoin-toarray", 100, () => joinOuter.RightJoin(joinInner, x => x, y => y, (x, y) => x + y).ToArray().Length);
        Report("groupjoin-toarray", 100, () => joinOuter.GroupJoin(joinInner, x => x, y => y, (x, ys) => x + 1).ToArray().Length);
        Report("groupby-select-key-toarray", 100, () => data.GroupBy(x => x % 97).Select(g => g.Key).ToArray().Length);
        Report("groupby-element-select-key-toarray", 100, () => data.GroupBy(x => x % 97, x => x * 2).Select(g => g.Key).ToArray().Length);
        Report("groupby-result-toarray", 100, () => data.GroupBy(x => x % 97, (k, g) => k).ToArray().Length);
        var emptyJoinOuter = Array.Empty<int>(); var nonemptyJoinInner = new[] { 1 };
        Report("join-empty-outer-toarray", 1000, () => emptyJoinOuter.Join(nonemptyJoinInner, static x => x, static y => y, static (x, y) => x + y).ToArray().Length);
        Report("groupjoin-empty-outer-toarray", 1000, () => emptyJoinOuter.GroupJoin(nonemptyJoinInner, static x => x, static y => y, static (x, ys) => x).ToArray().Length);
        var words = new string[1000]; for (var i = 0; i < words.Length; i++) words[i] = "w" + (i % 37);
        Report("groupby-result-group-join-toarray", 100, () => words.GroupBy(x => x, (k, g) => string.Join("+", g)).ToArray().Length);
        // Terminals after the join family, GroupBy, ordering and concatenation (batch 20)
        Report("join-count", 100, () => joinOuter.Join(joinInner, x => x, y => y, (x, y) => x + y).Count());
        Report("join-first", 1000, () => joinOuter.Join(joinInner, x => x, y => y, (x, y) => x + y).First());
        Report("join-any-pred", 1000, () => joinOuter.Join(joinInner, x => x, y => y, (x, y) => x + y).Any(v => v > 1000) ? 1 : 0);
        Report("join-sum-selector", 100, () => joinOuter.Join(joinInner, x => x, y => y, (x, y) => x + y).Sum(v => v * 2));
        Report("join-aggregate-seed", 100, () => joinOuter.Join(joinInner, x => x, y => y, (x, y) => x + y).Aggregate(0L, (s, v) => s + v));
        Report("join-tohashset", 100, () => joinOuter.Join(joinInner, x => x, y => y, (x, y) => x + y).ToHashSet().Count);
        Report("groupjoin-count", 100, () => joinOuter.GroupJoin(joinInner, x => x, y => y, (x, ys) => x + 1).Count());
        Report("groupby-count", 100, () => data.GroupBy(x => x % 97).Count());
        Report("groupby-select-sum", 100, () => data.GroupBy(x => x % 97).Select(g => g.Key).Sum());
        Report("orderby-first-key", 100, () => data.OrderBy(x => x % 97).First());
        Report("orderby-last-key", 100, () => data.OrderByDescending(x => x % 97).Last());
        Report("orderby-sum-selector", 20, () => data.OrderBy(x => x).Sum(v => v));
        Report("concat-sum", 100, () => data.Concat(joinInner).Sum());
        Console.WriteLine("SINK " + sink);
    }
}

internal sealed record Item(int Group, int Value);

internal sealed record Keyed(int Id, int Value);
