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

    private static void Report(string name, int iterations, Func<long> body)
    {
        sink += body(); // warm-up: JIT, static lambda caches
        // Nothing between the two reads of the allocation counter may allocate (a Stopwatch object would count as 24 bytes), and the average keeps its fraction:
        // 24 bytes over 200 iterations is 0.120 bytes/op, not 0.
        long local = 0;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var i = 0; i < iterations; i++) local += body();
        var elapsed = Stopwatch.GetElapsedTime(start);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        sink += local;
        Console.WriteLine($"MEASURE {name} bytes/op={(allocated / (double)iterations).ToString("F3", CultureInfo.InvariantCulture)} ns/op={elapsed.TotalNanoseconds / iterations:F0} check={local / iterations}");
    }

    private static void Main()
    {
        var data = new int[Size];
        for (var i = 0; i < data.Length; i++) data[i] = (i * 7919) % 1000;
        var items = new Item[1000];
        for (var i = 0; i < items.Length; i++) items[i] = new Item(i % 17, (i * 31) % 101);
        var limit = 500;
        const int N = 200;
        Report("where-select-sum", N, () => data.Where(x => x % 3 == 0).Select(x => x * 2).Sum());
        Report("where-count", N, () => data.Where(x => x > limit).Count());
        Report("count-predicate", N, () => data.Count(x => x > limit));
        Report("any-predicate", N, () => data.Any(x => x == 999) ? 1 : 0);
        Report("first-predicate", N, () => data.First(x => x > 990));
        Report("last-predicate", N, () => data.Last(x => x > 990));
        Report("min-max", N, () => data.Min() + data.Max());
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
        Report("list-skip-take-reverse-toarray", 200, () => dataList.Skip(10).Take(1000).Reverse().ToArray().Length);
        Report("escaping-where-select-foreach", N, () => { long s = 0; foreach (var v in Escaping(data, limit)) s += v; return s; });
        Report("escaping-where-select-sum", N, () => Escaping(data, limit).Sum());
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
        Console.WriteLine("SINK " + sink);
    }
}

internal sealed record Item(int Group, int Value);
