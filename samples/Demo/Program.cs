int[] data = [3, 1, 4, 1, 5, 9, 2, 6, 5, 3, 5];
int[] none = [];
int[] one = [7];
int[] hundred = new int[100];
for (var i = 0; i < hundred.Length; i++) hundred[i] = i;
int limit = 4;
var step = 0;
var list = data.ToList();

Scenario[] scenarios =
[
    new("where-select-count", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2).Count()),
    new("where-select-sum", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2).Sum()),
    new("where-where-select-count", Gate.Zero, () => data.Where(x => x > 1).Where(x => x < 6).Select(x => x + 1).Count()),
    new("select-select-sum", Gate.Zero, () => data.Select(x => x + 1).Select(x => x * 3).Sum()),
    new("where-select-tolist", Gate.NoMore, Items: () => data.Where(x => x > 2).Select(x => x * 2).ToList()),
    new("closure-cached-where-select-sum", Gate.Info, () => data.Where(x => x > limit).Select(x => x - limit).Sum()),
    new("varying-capture-where-select-sum", Gate.Info, () => Varying(data, 2 + (step++ & 1))),
    new("empty-where-select-count", Gate.Zero, () => none.Where(x => x > 0).Select(x => x).Count()),
    new("empty-where-select-sum", Gate.Zero, () => none.Where(x => x > 0).Select(x => x).Sum()),
    new("empty-where-select-tolist", Gate.NoMore, Items: () => none.Where(x => x > 0).Select(x => x).ToList()),
    new("one-where-select-count", Gate.Zero, () => one.Where(x => x > 2).Select(x => x * 2).Count()),
    new("one-where-select-sum", Gate.Zero, () => one.Where(x => x > 2).Select(x => x * 2).Sum()),
    new("one-where-select-tolist", Gate.NoMore, Items: () => one.Where(x => x > 2).Select(x => x * 2).ToList(), Capacity: false),
    new("hundred-where-select-count", Gate.Zero, () => hundred.Where(x => x > 2).Select(x => x * 2).Count()),
    new("hundred-where-select-sum", Gate.Zero, () => hundred.Where(x => x > 2).Select(x => x * 2).Sum()),
    new("hundred-where-select-tolist", Gate.NoMore, Items: () => hundred.Where(x => x > 2).Select(x => x * 2).ToList(), Capacity: false),
    new("nothing-passes-count", Gate.Zero, () => data.Where(x => x > 100).Select(x => x).Count()),
    new("refused-select-where-count", Gate.Info, () => data.Select(x => x * 2).Where(x => x > 6).Count()),
    new("refused-list-where-select-sum", Gate.Info, () => list.Where(x => x > 2).Select(x => x * 2).Sum()),
    new("refused-where-select-sum-long", Gate.Info, () => data.Where(x => x > 2).Select(x => (long)x).Sum()),
];

if (args.Length == 3 && args[0] == "--repeat") return Repeat(scenarios, args[1], args[2]);

if (args.Length > 1 || (args.Length == 1 && args[0] != "--measure"))
{
    Console.Error.WriteLine("usage: Demo [--measure | --repeat <scenario> <count>]");
    return 2;
}

foreach (var s in scenarios)
{
    if (s.Items is { } items) ReportList(s.Name, items(), s.Capacity);
    else Report(s.Name, s.Value!());
}

if (args.Length == 1) Measure(scenarios);
return 0;

static void Report(string name, long value) => Console.WriteLine($"{name}: {value}");

static void ReportList(string name, List<int> values, bool capacity) => Console.WriteLine($"{name}: [{string.Join(",", values)}] count {values.Count}{(capacity ? $" capacity {values.Capacity}" : "")}");

static long Varying(int[] source, int bound) => source.Where(x => x > bound).Select(x => x - bound).Sum();

static long Call(Scenario s) => s.Items is { } items ? items().Count : s.Value!();

static int Repeat(Scenario[] scenarios, string name, string count)
{
    Scenario? found = null;
    foreach (var s in scenarios) if (s.Name == name) found = s;
    if (found is null || !long.TryParse(count, out var calls) || calls < 0)
    {
        Console.Error.WriteLine($"unknown scenario or bad count: {name} {count}");
        return 2;
    }
    long sink = 0;
    for (var i = 0L; i < calls; i++) sink += Call(found);
    Console.WriteLine($"{found.Name} {found.Gate.ToString().ToLowerInvariant()} {sink}");
    return 0;
}

static void Measure(Scenario[] scenarios)
{
    long sink = 0;
    var maxima = new long[3];
    foreach (var s in scenarios)
    {
        for (var i = 0; i < 200; i++) sink += Call(s);
        var allocating = 0;
        for (var pass = 0; pass < 3; pass++)
        {
            long worst = 0;
            for (var i = 0; i < 1000; i++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                sink += Call(s);
                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                if (bytes > worst) worst = bytes;
            }
            maxima[pass] = worst;
            if (worst > 0) allocating++;
        }
        if (allocating == 1) Console.Error.WriteLine($"note {s.Name} allocated in one pass of three, pass maxima {string.Join(' ', maxima)}");
        Array.Sort(maxima);
        Console.Error.WriteLine($"{s.Name} {maxima[1]} {s.Gate.ToString().ToLowerInvariant()}");
    }
    GC.KeepAlive(sink);
}

enum Gate { Info, Zero, NoMore }

sealed record Scenario(string Name, Gate Gate, Func<long>? Value = null, Func<List<int>>? Items = null, bool Capacity = true);
