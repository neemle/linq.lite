// SPIKE (LINQ-185): consumer. The chains below are the call sites that the rendered Generated/Interceptors.cs intercepts.
// *Ref methods use the static form Enumerable.X(...), which is never intercepted: they are the System.Linq reference.
using System.Diagnostics;

static class Program
{
    // ---- the four cases of the acceptance criterion ----
    public static int NonCapturing(int[] a) => a.Where(x => x > 1).Select(x => x * 2).Sum();
    public static int Capturing(int[] a, int k) => a.Where(x => x > k).Select(x => x * k).Sum();
    public static int MethodGroup(int[] a) => a.Where(IsOdd).Select(Twice).Sum();
    public static int Generic<T>(T[] a, Func<T, bool> p) => a.Where(p).Count();

    static bool IsOdd(int x) => (x & 1) == 1;
    static int Twice(int x) => x * 2;

    // ---- System.Linq reference (static form, never intercepted) ----
    public static int NonCapturingRef(int[] a) => Enumerable.Sum(Enumerable.Select(Enumerable.Where(a, x => x > 1), x => x * 2));
    public static int CapturingRef(int[] a, int k) => Enumerable.Sum(Enumerable.Select(Enumerable.Where(a, x => x > k), x => x * k));
    public static int MethodGroupRef(int[] a) => Enumerable.Sum(Enumerable.Select(Enumerable.Where(a, IsOdd), Twice));
    public static int GenericRef<T>(T[] a, Func<T, bool> p) => Enumerable.Count(Enumerable.Where(a, p));

    // ---- behaviour probes ----
    static int Throwing(int[] a, int k) => a.Where(x => x > 0).Select(x => 10 / k + x).Sum();            // lambda throws when k == 0
    static int ThrowingRef(int[] a, int k) => Enumerable.Sum(Enumerable.Select(Enumerable.Where(a, x => x > 0), x => 10 / k + x));
    static int Nested(int[] a, int[] b) => a.Where(x => b.Where(y => y > x).Select(y => y).Sum() > 3).Select(x => x).Sum();
    static int NestedRef(int[] a, int[] b) => Enumerable.Sum(Enumerable.Select(Enumerable.Where(a, x => Enumerable.Sum(Enumerable.Select(Enumerable.Where(b, y => y > x), y => y)) > 3), x => x));
    static int Recur(int[] a, int d) => d == 0 ? 0 : a.Where(x => x > 0).Select(x => Recur(a, d - 1) + x).Sum();   // same call site re-entered from the terminal's loop
    static int RecurRef(int[] a, int d) => d == 0 ? 0 : Enumerable.Sum(Enumerable.Select(Enumerable.Where(a, x => x > 0), x => RecurRef(a, d - 1) + x));
    static int Stored(int[] a)                                                                              // chain kept in a variable: must NOT be intercepted
    {
        var q = a.Where(x => x > 1).Select(x => x * 2);
        return q.Sum() + q.Sum();
    }
    static int NullSource(int[]? a) => a!.Where(x => x > 1).Select(x => x * 2).Sum();

    static string Try(Func<int> f)
    {
        try { return f().ToString(); } catch (Exception e) { return e.GetType().Name; }
    }

    static void Check()
    {
        var a100 = Enumerable.Range(0, 100).ToArray();
        var a1 = new[] { 5 };
        var a0 = Array.Empty<int>();
        var s = new[] { "a", "bb", "ccc" };
        Func<string, bool> p = x => x.Length > 1;
#if INTERCEPT_ON
        Console.WriteLine("mode=on");
#else
        Console.WriteLine("mode=off");
#endif
        foreach (var (name, arr) in new[] { ("0", a0), ("1", a1), ("100", a100) })
        {
            Console.WriteLine($"NonCapturing[{name}]={NonCapturing(arr)} ref={NonCapturingRef(arr)}");
            Console.WriteLine($"Capturing[{name}]={Capturing(arr, 3)} ref={CapturingRef(arr, 3)}");
            Console.WriteLine($"MethodGroup[{name}]={MethodGroup(arr)} ref={MethodGroupRef(arr)}");
        }
        Console.WriteLine($"Generic[string]={Generic(s, p)} ref={GenericRef(s, p)}");
        Console.WriteLine($"Generic[int]={Generic(a100, x => x % 3 == 0)} ref={GenericRef(a100, x => x % 3 == 0)}");
        Console.WriteLine($"Throwing k=0: {Try(() => Throwing(a100, 0))} ref={Try(() => ThrowingRef(a100, 0))}");
        Console.WriteLine($"Throwing k=5 after the throw: {Throwing(a100, 5)} ref={ThrowingRef(a100, 5)}");
        Console.WriteLine($"NonCapturing after the throw: {NonCapturing(a100)}");
        var b = new[] { 1, 2, 3, 4, 5, 6 };
        Console.WriteLine($"Nested={Nested(b, b)} ref={NestedRef(b, b)}");
        Console.WriteLine($"Recur(3)={Recur(new[] { 1, 2, 3 }, 3)} ref={RecurRef(new[] { 1, 2, 3 }, 3)}");
        Console.WriteLine($"Stored={Stored(a100)} ref={2 * NonCapturingRef(a100)}");
        Console.WriteLine($"NullSource={Try(() => NullSource(null))}");
        int[] parallel = new int[64];
        Parallel.For(0, parallel.Length, i => { int r = 0; for (int j = 0; j < 2000; j++) r += NonCapturing(a100) - NonCapturingRef(a100); parallel[i] = r; });
        Console.WriteLine($"Parallel difference vs ref={parallel.Sum()}");
        Console.WriteLine($"Overflow={Try(() => NonCapturing(new[] { int.MaxValue, int.MaxValue }))} ref={Try(() => NonCapturingRef(new[] { int.MaxValue, int.MaxValue }))}");
    }

    // ---- measurement ----
    // Each case is run as a pair (the chain, and its System.Linq static-form reference) in alternating rounds, because the
    // machine is shared and the first case run in a process is penalised by tiering; the median of the rounds is reported.
    const int Warm = 20000, Iter = 500000, Rounds = 7;
    static (int result, double bytes, double ns) Run(Func<int> f)
    {
        int r = 0;
        for (int i = 0; i < Warm; i++) r = f();
        Thread.Sleep(100);                       // let tiered JIT promote
        for (int i = 0; i < Warm; i++) r = f();
        long before = GC.GetAllocatedBytesForCurrentThread();
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < Iter; i++) r = f();
        sw.Stop();
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return (r, (double)bytes / Iter, sw.Elapsed.TotalNanoseconds / Iter);
    }

    static void Pair(string name, int n, Func<int> chain, Func<int> reference)
    {
        var a = new List<(int result, double bytes, double ns)>();
        var b = new List<(int result, double bytes, double ns)>();
        for (int round = 0; round < Rounds; round++) { a.Add(Run(chain)); b.Add(Run(reference)); }
        Report(name, n, a);
        Report(name + "Ref", n, b);
    }

    static void Report(string name, int n, List<(int result, double bytes, double ns)> runs)
    {
        var ns = runs.Select(r => r.ns).Order().ToArray();
        Console.WriteLine($"{name},{n},{runs[0].result},{runs.Max(r => r.bytes):F2},{ns[ns.Length / 2]:F1},{ns[0]:F1},{ns[^1]:F1}");
    }

    static void Bench()
    {
        Console.WriteLine("case,n,result,bytes_per_call(max of rounds),ns_median,ns_min,ns_max");
        foreach (int n in new[] { 0, 1, 100 })
        {
            var a = Enumerable.Range(2, n).ToArray();
            Pair("NonCapturing", n, () => NonCapturing(a), () => NonCapturingRef(a));
        }
        var a100 = Enumerable.Range(2, 100).ToArray();
        var s = Enumerable.Range(0, 100).Select(i => new string('x', i % 4)).ToArray();
        Func<string, bool> p = x => x.Length > 1;
        Pair("Capturing", 100, () => Capturing(a100, 3), () => CapturingRef(a100, 3));
        Pair("MethodGroup", 100, () => MethodGroup(a100), () => MethodGroupRef(a100));
        Pair("Generic", 100, () => Generic(s, p), () => GenericRef(s, p));
    }

    static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "bench") Bench(); else Check();
        return 0;
    }
}
