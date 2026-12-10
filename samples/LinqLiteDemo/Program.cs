using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// The Linq.Lite demo application (LINQ-97). One source, two builds: LinqLiteDemo is rewritten by the Linq.Lite build host (the LINQ chains below become fused loops),
// LinqLiteDemoBaseline is the same file through plain System.Linq. Both are published NativeAOT as one static file and run from a FROM scratch image.
//
//   (no argument)                 prints the deterministic demo output: one line per workload with its result (the two builds must print the same text)
//   bench [windows] [targetMs]    measures every workload: warm-up, calibration to a window of at least targetMs, several windows;
//                                 prints one BENCH line per workload (min and median ns/op, minimum bytes/op, window time, user-mode instructions and cycles when the kernel allows)
//   instr <workload> <iterations> runs one workload a fixed number of times, for an instruction counter that wraps the process (callgrind)
internal static class Program
{
    private sealed record Workload(string Name, string Family, Func<long> Body);

    private static Workload[] ConcatWorkloads(int[] data, int[] other, int[] unique)
    {
        var listData = new List<int>(data);
        var listOther = new List<int>(other);
        var few = new int[8];
        for (var i = 0; i < few.Length; i++) few[i] = i * 11;
        return
        [
            new("concat-count", "concat", () => data.Concat(other).Count()),
            new("concat-longcount", "concat", () => (int)data.Concat(other).LongCount()),
            new("concat-last", "concat", () => data.Concat(other).Last()),
            new("concat-elementat", "concat", () => data.Concat(other).ElementAt(700)),
            new("concat-toarray", "concat", () => data.Concat(other).ToArray().Length),
            new("concat-four-toarray", "concat", () => data.Concat(other).Concat(unique).Concat(data).ToArray().Length),
            new("concat-three-tolist", "concat", () => data.Concat(other).Concat(unique).ToList().Count),
            new("concat-lists-toarray", "concat", () => listData.Concat(listOther).ToArray().Length),
            new("concat-lists-any", "concat", () => Convert.ToInt32(listData.Concat(listOther).Any())),
            new("concat-run-30-toarray", "concat", () => few.Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).ToArray().Length),
            new("concat-run-bound-toarray", "concat", () => few.Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).Concat(few).ToArray().Length),
        ];
    }

    private static Workload[] Workloads()
    {
        // Deterministic data. 1000 elements keep one operation in the microsecond range, so a window of tens of milliseconds holds thousands to hundreds of thousands of operations.
        var data = new int[1000];
        for (var i = 0; i < data.Length; i++) data[i] = (i * 7919) % 1000;
        var other = new int[500];
        for (var i = 0; i < other.Length; i++) other[i] = (i * 31) % 1000;
        var unique = new int[1000];
        for (var i = 0; i < unique.Length; i++) unique[i] = i * 3 + 1;
        // Variables of this method that the queries below read (never written): their values are passed into the generated helpers, and the lambda bodies are inlined there.
        var limit = 500; var factor = 3; var offset = 7; var floor = 17; var mask = 21; var modulus = 13;
        return
        [
            new("where-select-sum", "filter/project/aggregate", () => data.Where(x => x % 3 == 0).Select(x => x * 2).Sum()),
            new("where-captured-count", "filter/project/aggregate", () => data.Count(x => x > limit)),
            new("select-captured-sum", "filter/project/aggregate", () => data.Select(x => x * factor + offset).Sum()),
            new("where-select-toarray", "filter/project/aggregate", () => data.Where(x => x > 500).Select(x => x + 1).ToArray().Length),
            new("orderby-toarray", "sort", () => { var sorted = data.OrderBy(x => x % 97).ToArray(); return sorted[0] + sorted[sorted.Length - 1] + sorted.Length; }),
            new("orderby-first", "sort", () => data.OrderBy(x => x % 97).First()),
            new("distinct-toarray", "set operators", () => data.Distinct().ToArray().Length),
            new("intersect-toarray", "set operators", () => data.Intersect(other).ToArray().Length),
            new("except-count", "set operators", () => data.Except(other).Count()),
            new("union-toarray", "set operators", () => data.Union(other).ToArray().Length),
            new("join-toarray", "join", () => data.Join(other, x => x % 500, y => y % 500, (x, y) => x + y).ToArray().Length),
            new("join-count", "join", () => data.Join(other, x => x % 500, y => y % 500, (x, y) => x + y).Count()),
            new("groupby-select-key", "group-by", () => data.GroupBy(x => x % 97).Select(g => g.Key).ToArray().Length),
            new("groupby-count", "group-by", () => data.GroupBy(x => x % 97).Count()),
            new("todictionary", "ToDictionary", () => unique.ToDictionary(x => x, x => x * 2).Count),
            new("sum-selector", "numeric terminals", () => data.Sum(x => x * 2)),
            new("average-selector", "numeric terminals", () => (long)data.Average(x => x + 1)),
            new("max-selector", "numeric terminals", () => data.Max(x => x % 997)),
            new("any-predicate", "search terminals", () => data.Any(x => x == 999) ? 1 : 0),
            new("first-predicate", "search terminals", () => data.First(x => x > 990)),
            new("count-predicate", "search terminals", () => data.Count(x => x > 500)),
            new("aggregate-seed", "search terminals", () => data.Aggregate(0L, (sum, x) => sum + x)),
            ..ConcatWorkloads(data, other, unique),
            // Append and Prepend with a lambda-heavy consumer (docs/design-stage-composition.md, 3.3): the compiled
            // query, which tracks the local function shape the design chose (the instruction gate holds it to that
            // row), and the same query written out by hand in each consumer shape. The hand-written rows run the same
            // code in both builds; the report reads them against the compiled row (Ir per operation, bytes per
            // operation). The prepended values are 6 then 5 (the last Prepend comes first), the appended one is 7.
            new("append-prepend-count", "append/prepend consumer shapes", () => data.Prepend(5).Prepend(6).Append(7).Count(x => (x * 31 + 7) % 11 < 4 && ((x ^ (x >> 3)) & 3) != 2)), // tracks shape-local-function
            new("shape-old-emission", "append/prepend consumer shapes", () => ShapeOldEmission(data, 5, 6, 7)), // hand-written consumer shape
            new("shape-state-machine", "append/prepend consumer shapes", () => ShapeStateMachine(data, 5, 6, 7)), // hand-written consumer shape
            new("shape-inline-duplicate", "append/prepend consumer shapes", () => ShapeInlineDuplicate(data, 5, 6, 7)), // hand-written consumer shape
            new("shape-local-function", "append/prepend consumer shapes", () => ShapeLocalFunction(data, 5, 6, 7)), // hand-written consumer shape
            // The same three parts with a large consumer: an accumulator and six captured variables, all of them held
            // by the local function of the compiled query. The instruction gate holds this row to plain LINQ.
            new("append-prepend-captured", "append/prepend consumer shapes", () => data.Prepend(5).Prepend(6).Append(7).Aggregate(0L, (total, x) => total + (x > limit ? (x - limit) * factor + offset : (limit - x) * offset + factor) + ((x ^ mask) % modulus) * ((x + floor) % factor + offset) + (((x * factor + floor) >> 2) & mask) - ((total & mask) < floor ? modulus : offset))),
            // Shapes the library keeps on the BCL by design (nothing to fuse; the declaration says so in a trailing comment): they are in the report so that no row compares the BCL with itself unnoticed; the status column says which rows those are.
            new("append-sum", "kept on the BCL", () => data.Append(1).Sum()), // kept on the BCL by design
            new("union-sum", "kept on the BCL", () => data.Union(other).Sum()), // kept on the BCL by design
            new("sequenceequal", "kept on the BCL", () => data.Where(x => x > 3).SequenceEqual(other) ? 1 : 0), // kept on the BCL by design
            new("tolookup-count", "kept on the BCL", () => data.ToLookup(x => x % 10).Count), // kept on the BCL by design
            new("chunk-count", "kept on the BCL", () => data.Chunk(10).Count()), // kept on the BCL by design
        ];
    }

    // The consumer of the shapes below: `Count(x => ...)` over the three parts of `Prepend(5).Prepend(6).Append(7)` of an array (the prepended values, the array, the appended value).

    // The emission before the Append and Prepend families moved to the typed pipeline (MidRunHeader of the old planner): one loop over a phase counter, the array read by index, one consumer.
    private static long ShapeOldEmission(int[] source, int first, int second, int last)
    {
        var result = 0;
        int phase = 0, step = 0;
        IEnumerator<int> enumerator = null!;
        try
        {
            for (;;)
            {
                int merged;
                if (phase == 0)
                {
                    switch (step++)
                    {
                        case 0: merged = second; break;
                        case 1: merged = first; break;
                        default: phase = 1; step = 0; continue;
                    }
                }
                else if (phase == 1)
                {
                    if (step >= source.Length) { phase = 2; step = 0; continue; }
                    merged = source[step++];
                }
                else
                {
                    switch (step++)
                    {
                        case 0: merged = last; break;
                        default: goto done;
                    }
                }
                if (!((merged * 31 + 7) % 11 < 4 && ((merged ^ (merged >> 3)) & 3) != 2)) continue;
                checked { result++; }
            }
            done:;
        }
        finally { enumerator?.Dispose(); }
        return result;
    }

    // Shape 1 as the typed pipeline emitted it for an array until PR 3a-4: one loop over a phase counter, the array
    // taken through its enumerator when the second phase starts, one consumer. The pipeline keeps the state machine for
    // a DefaultIfEmpty and for the index of ElementAt, with the array read by index.
    private static long ShapeStateMachine(int[] source, int first, int second, int last)
    {
        var count = 0;
        var phase = 0;
        var index = 0;
        IEnumerator<int>? enumerator = null;
        try
        {
            while (true)
            {
                var item = 0;
                if (phase == 0)
                {
                    if (index < 2)
                    {
                        item = index == 0 ? second : first;
                        index = index + 1;
                    }
                    else
                    {
                        phase = 1;
                        index = 0;
                        continue;
                    }
                }
                else if (phase == 1)
                {
                    if (enumerator is null) enumerator = ((IEnumerable<int>)source).GetEnumerator();
                    if (!enumerator.MoveNext())
                    {
                        enumerator.Dispose();
                        enumerator = null;
                        phase = 2;
                        index = 0;
                        continue;
                    }
                    item = enumerator.Current;
                }
                else
                {
                    if (index < 1)
                    {
                        item = last;
                        index = index + 1;
                    }
                    else break;
                }
                if (!((item * 31 + 7) % 11 < 4 && ((item ^ (item >> 3)) & 3) != 2)) continue;
                count = checked(count + 1);
            }
        }
        finally
        {
            if (enumerator is not null)
            {
                enumerator.Dispose();
                enumerator = null;
            }
        }
        return count;
    }

    // Shape 2: the consumer text at each yield point (a loop per part), the array read by index.
    private static long ShapeInlineDuplicate(int[] source, int first, int second, int last)
    {
        var count = 0;
        { var x = second; if ((x * 31 + 7) % 11 < 4 && ((x ^ (x >> 3)) & 3) != 2) count = checked(count + 1); }
        { var x = first; if ((x * 31 + 7) % 11 < 4 && ((x ^ (x >> 3)) & 3) != 2) count = checked(count + 1); }
        for (var i = 0; i < source.Length; i++) { var x = source[i]; if ((x * 31 + 7) % 11 < 4 && ((x ^ (x >> 3)) & 3) != 2) count = checked(count + 1); }
        { var x = last; if ((x * 31 + 7) % 11 < 4 && ((x ^ (x >> 3)) & 3) != 2) count = checked(count + 1); }
        return count;
    }

    // Shape 3: the consumer as a local function over the captured counter (a struct closure, never a delegate), called from each yield point, the array read by index.
    private static long ShapeLocalFunction(int[] source, int first, int second, int last)
    {
        var count = 0;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] void Sink(int x) { if ((x * 31 + 7) % 11 < 4 && ((x ^ (x >> 3)) & 3) != 2) count = checked(count + 1); }
        Sink(second);
        Sink(first);
        for (var i = 0; i < source.Length; i++) Sink(source[i]);
        Sink(last);
        return count;
    }

    private static int Main(string[] args)
    {
        var workloads = Workloads();
        if (args.Length == 0)
        {
            Console.WriteLine("linq-lite demo");
            foreach (var workload in workloads) Console.WriteLine(workload.Name + ":" + workload.Body().ToString(CultureInfo.InvariantCulture));
            // The hand-written shapes are the same query as the compiled row: a shape that counts differently measures something else.
            var query = Array.Find(workloads, x => x.Name == "append-prepend-count")!.Body();
            foreach (var shape in workloads)
                if (shape.Name.StartsWith("shape-", StringComparison.Ordinal) && shape.Body() != query) { Console.Error.WriteLine("the shape " + shape.Name + " does not count what append-prepend-count counts"); return 1; }
            return 0;
        }
        if (args[0] == "bench")
        {
            var windows = args.Length > 1 && int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out var w) && w is >= 3 and <= 99 ? w : 9;
            var targetMs = args.Length > 2 && double.TryParse(args[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var t) && t is >= 1 and <= 5000 ? t : 75;
            // An optional fourth argument keeps only the workloads whose name contains it (to measure one workload in a process of its own).
            Bench(args.Length > 3 ? Array.FindAll(workloads, x => x.Name.Contains(args[3], StringComparison.Ordinal)) : workloads, windows, targetMs);
            return 0;
        }
        if (args[0] == "instr" && args.Length == 3 && int.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out var count))
        {
            var chosen = Array.Find(workloads, x => x.Name == args[1]);
            if (chosen == null) { Console.Error.WriteLine("unknown workload " + args[1]); return 2; }
            long total = 0;
            for (var i = 0; i < count; i++) total += chosen.Body();
            Console.WriteLine("instr:" + chosen.Name + ":" + count.ToString(CultureInfo.InvariantCulture) + ":" + total.ToString(CultureInfo.InvariantCulture));
            return 0;
        }
        Console.Error.WriteLine("usage: [bench [windows] [targetMs] [name filter] | instr <workload> <iterations>]");
        return 2;
    }

    private static string Num(double value) => value.ToString("F3", CultureInfo.InvariantCulture);

    private static void Bench(Workload[] workloads, int windows, double targetMs)
    {
        using var counters = HardwareCounters.TryOpen(out var perfStatus);
        Console.WriteLine("BENCH-ENV|arch=" + RuntimeInformation.ProcessArchitecture + "|cpus=" + Environment.ProcessorCount.ToString(CultureInfo.InvariantCulture) + "|windows=" + windows.ToString(CultureInfo.InvariantCulture) + "|targetMs=" + Num(targetMs) + "|perf=" + perfStatus);
        long sink = 0;
        foreach (var workload in workloads)
        {
            // Warm-up: a few calls and about 20 ms, so static caches exist and the code is hot.
            var warm = Stopwatch.GetTimestamp();
            for (var i = 0; i < 8 || Stopwatch.GetElapsedTime(warm).TotalMilliseconds < 20; i++) sink += workload.Body();
            // Calibration: double the iteration count until a run takes a quarter of the target, then scale to the target.
            long iterations = 1;
            double elapsedMs;
            while (true)
            {
                var start = Stopwatch.GetTimestamp();
                for (long i = 0; i < iterations; i++) sink += workload.Body();
                elapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                if (elapsedMs >= targetMs / 4 || iterations >= (1L << 30)) break;
                iterations *= 2;
            }
            iterations = Math.Max(1, (long)(iterations * targetMs / Math.Max(elapsedMs, 0.001)));
            var nanoseconds = new double[windows];
            var windowMs = new double[windows];
            var instructions = new double[windows];
            var cycles = new double[windows];
            var bestBytes = double.MaxValue;
            long check = 0;
            for (var window = 0; window < windows; window++)
            {
                long local = 0;
                // Nothing between the two reads of the counters may allocate.
                var bytesBefore = GC.GetAllocatedBytesForCurrentThread();
                var instructionsBefore = counters.Instructions();
                var cyclesBefore = counters.Cycles();
                var start = Stopwatch.GetTimestamp();
                for (long i = 0; i < iterations; i++) local += workload.Body();
                var elapsed = Stopwatch.GetElapsedTime(start);
                var cyclesAfter = counters.Cycles();
                var instructionsAfter = counters.Instructions();
                var bytes = GC.GetAllocatedBytesForCurrentThread() - bytesBefore;
                sink += local;
                nanoseconds[window] = elapsed.TotalNanoseconds / iterations;
                windowMs[window] = elapsed.TotalMilliseconds;
                bestBytes = Math.Min(bestBytes, bytes / (double)iterations);
                instructions[window] = instructionsBefore < 0 || instructionsAfter < 0 ? -1 : (instructionsAfter - instructionsBefore) / (double)iterations;
                cycles[window] = cyclesBefore < 0 || cyclesAfter < 0 ? -1 : (cyclesAfter - cyclesBefore) / (double)iterations;
                check = local / iterations;
            }
            Array.Sort(nanoseconds);
            Array.Sort(windowMs);
            Array.Sort(instructions);
            Array.Sort(cycles);
            var middle = windows / 2;
            Console.WriteLine("BENCH|" + workload.Name + "|" + workload.Family + "|" + iterations.ToString(CultureInfo.InvariantCulture) + "|" + Num(nanoseconds[0]) + "|" + Num(nanoseconds[middle]) + "|" + Num(bestBytes) + "|" + Num(windowMs[middle])
                + "|" + (instructions[middle] < 0 ? "-" : Num(instructions[middle])) + "|" + (cycles[middle] < 0 ? "-" : Num(cycles[middle])) + "|" + check.ToString(CultureInfo.InvariantCulture));
        }
        Console.WriteLine("BENCH-SINK|" + sink.ToString(CultureInfo.InvariantCulture));
    }
}

// User-mode hardware counters of the calling thread through perf_event_open, called directly (the binary is static: the libc symbols are linked in).
// A hosted VM usually exposes no PMU, and a container needs CAP_PERFMON: when the kernel refuses, every read returns -1 and the reason is reported, not hidden.
internal sealed class HardwareCounters : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private struct PerfEventAttr
    {
        public uint Type; public uint Size; public ulong Config; public ulong SamplePeriod; public ulong SampleType; public ulong ReadFormat; public ulong Flags;
        public uint WakeupEvents; public uint BpType; public ulong Config1; public ulong Config2; public ulong BranchSampleType; public ulong SampleRegsUser;
        public uint SampleStackUser; public int Clockid; public ulong SampleRegsIntr; public uint AuxWatermark; public ushort SampleMaxStack; public ushort Reserved;
    }

    [DllImport("libc", EntryPoint = "syscall", SetLastError = true)] private static extern long PerfEventOpen(long number, ref PerfEventAttr attr, int pid, int cpu, int groupFd, ulong flags);
    [DllImport("libc", EntryPoint = "read", SetLastError = true)] private static extern long Read(int fd, ref ulong value, ulong count);
    [DllImport("libc", EntryPoint = "close")] private static extern int Close(int fd);

    private int instructionsFd = -1, cyclesFd = -1;

    private static int Open(ulong config, out int error)
    {
        var attr = new PerfEventAttr { Type = 0 /* PERF_TYPE_HARDWARE */, Size = (uint)Marshal.SizeOf<PerfEventAttr>(), Config = config, Flags = (1UL << 5) | (1UL << 6) /* exclude_kernel, exclude_hv */ };
        var number = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? 241 : 298;
        var fd = PerfEventOpen(number, ref attr, 0, -1, -1, 0);
        error = fd < 0 ? Marshal.GetLastPInvokeError() : 0;
        return (int)fd;
    }

    internal static HardwareCounters TryOpen(out string status)
    {
        var counters = new HardwareCounters();
        int instructionError = 0, cycleError = 0;
        try
        {
            counters.instructionsFd = Open(1 /* PERF_COUNT_HW_INSTRUCTIONS */, out instructionError);
            counters.cyclesFd = Open(0 /* PERF_COUNT_HW_CPU_CYCLES */, out cycleError);
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            status = "unavailable(" + e.GetType().Name + ")";
            return counters;
        }
        status = counters.instructionsFd >= 0 && counters.cyclesFd >= 0 ? "available"
            : "unavailable(instructions errno " + instructionError.ToString(CultureInfo.InvariantCulture) + ", cycles errno " + cycleError.ToString(CultureInfo.InvariantCulture) + ")";
        return counters;
    }

    private static double ReadCounter(int fd)
    {
        if (fd < 0) return -1;
        ulong value = 0;
        return Read(fd, ref value, 8) == 8 ? value : -1;
    }

    internal double Instructions() => ReadCounter(instructionsFd);
    internal double Cycles() => ReadCounter(cyclesFd);

    public void Dispose()
    {
        if (instructionsFd >= 0) Close(instructionsFd);
        if (cyclesFd >= 0) Close(cyclesFd);
    }
}
