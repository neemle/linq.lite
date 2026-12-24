using System.Globalization;

// Time of one chain while threads share its site, against the same chain as nested calls through function pointers,
// which the generator cannot intercept; each figure before and after two compacting collections that move the site.
const int Threads = 8;
int[] items = [1, 2, 3, 4, 5, 6, 7, 8];
Func<int, bool> keep = static x => x % 3 != 0;
(string Name, Func<int, int> Selector)[] works = [("none", static x => x + 1), ("busy", Sites.Busy)];
foreach (var (name, selector) in works)
{
    var expected = Sites.Linq(items, keep, selector);
    Func<int> ours = () => Sites.Ours(items, keep, selector);
    Func<int> linq = () => Sites.Linq(items, keep, selector);
    Clock.Best(ours, expected, Threads);
    Clock.Best(linq, expected, Threads);
    foreach (var phase in new[] { "warm", "compacted" })
    {
        if (phase == "compacted")
        {
            GC.Collect(2, GCCollectionMode.Forced, true, true);
            GC.Collect(2, GCCollectionMode.Forced, true, true);
        }

        foreach (var threads in new[] { 2, 4, Threads })
        {
            Console.WriteLine(string.Join('|', "overlap", name, threads.ToString(CultureInfo.InvariantCulture), phase,
                Clock.Best(linq, expected, threads).ToString("F1", CultureInfo.InvariantCulture),
                Clock.Best(ours, expected, threads).ToString("F1", CultureInfo.InvariantCulture)));
        }
    }
}
