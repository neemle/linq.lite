using System.Diagnostics;

static class Workload
{
    static int Main(string[] args)
    {
        int n = int.Parse(args[0]);
        var a = new int[100];
        for (int i = 0; i < a.Length; i++) a[i] = i;
        int r = 0;
        long before = GC.GetAllocatedBytesForCurrentThread();
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < n; i++) r += Program.NonCapturing(a);
        sw.Stop();
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
#if INTERCEPT_ON
        const string mode = "on";
#else
        const string mode = "off";
#endif
        Console.WriteLine($"workload mode={mode} n={n} result={r} bytes_per_call={(n == 0 ? 0 : (double)bytes / n):F2} elapsed_ms={sw.ElapsedMilliseconds}");
        return 0;
    }
}
