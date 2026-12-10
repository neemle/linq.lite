// SPIKE (LINQ-198): which lambda runs when, and what a static-form System.Linq chain allocates, in this build's System.Linq.
using System.Text;

static class Probe
{
    static int Main()
    {
        var a = new[] { 1, 2, 3, 4 };
        var log = new StringBuilder();
        Func<int, bool> w = x => { log.Append($"w{x} "); return x > 1; };
        Func<int, int> s = x => { log.Append($"s{x} "); return x * 2; };

        void Show(string name, Func<object?> f) { log.Clear(); var r = f(); Console.WriteLine($"{name}: result={r} order=[{log.ToString().Trim()}]"); }

        Show("Where.Select.Sum", () => Enumerable.Sum(Enumerable.Select(Enumerable.Where(a, w), s)));
        Show("Where.Select.First", () => Enumerable.First(Enumerable.Select(Enumerable.Where(a, w), s)));
        Show("Select.Where.Count", () => Enumerable.Count(Enumerable.Where(Enumerable.Select(a, s), x => { log.Append($"w{x} "); return x > 4; })));
        Show("Where.Select.ToArray", () => string.Join(",", Enumerable.ToArray(Enumerable.Select(Enumerable.Where(a, w), s))));
        log.Clear();
        var deferred = Enumerable.Select(Enumerable.Where(a, w), s);
        Console.WriteLine($"deferred (nothing run yet): order=[{log.ToString().Trim()}] type={deferred.GetType().Name}");

        var big = Enumerable.Range(0, 100).ToArray();
        Func<int, bool> w2 = x => x > 1;
        Func<int, int> s2 = x => x * 2;
        foreach (var (name, f) in new (string, Func<int>)[] {
            ("Where.Select.Sum n=100", () => Enumerable.Sum(Enumerable.Select(Enumerable.Where(big, w2), s2))),
            ("Where.Count n=100", () => Enumerable.Count(Enumerable.Where(big, w2))) })
        {
            for (int i = 0; i < 20000; i++) f();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) f();
            Console.WriteLine($"{name}: bytes/call={(GC.GetAllocatedBytesForCurrentThread() - before) / 1000.0:F1}");
        }
        return 0;
    }
}
