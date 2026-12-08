#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C19 (stream C): probe rows for the remaining grouping and join shapes of the published status (ToDictionary after GroupBy and joins, Select between GroupBy and an ordering, Sum over groups, GroupJoin Last).
internal static partial class Program
{
    static void BatchC19()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        Outcome("c19-gb-todictionary", () => Show(a.GroupBy(x => T("k", x % 3)).ToDictionary(g => T("dk", g.Key), g => g.Count()))); Value("c19-gb-todictionary-log", TakeLog());
        Outcome("c19-gb-todictionary-key", () => Show(a.GroupBy(x => T("k", x % 3)).ToDictionary(g => T("dk", g.Key)))); Value("c19-gb-todictionary-key-log", TakeLog());
        Outcome("c19-gb-where-todictionary", () => Show(a.GroupBy(x => T("k", x % 3)).Where(g => T("w", g.Key) != 1).ToDictionary(g => g.Key, g => g.Count()))); Value("c19-gb-where-todictionary-log", TakeLog());
        Outcome("c19-gb-select-orderby", () => Show(a.GroupBy(x => x % 3).Select(g => g).OrderByDescending(g => g.Key).Select(g => g.Key).ToArray())); Value("c19-gb-select-orderby-log", TakeLog());
        Outcome("c19-gb-sum-sel", () => Show(a.GroupBy(x => x % 3).Sum(g => g.Count()))); Value("c19-gb-sum-sel-log", TakeLog());
        Outcome("c19-gb-where-toarray-select", () => Show(a.Where(x => T("w", x) > 1).GroupBy(x => T("k", x % 3)).ToArray().Select(g => g.Key + ":" + g.Count()))); Value("c19-gb-where-toarray-select-log", TakeLog());
        Outcome("c19-gj-last", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => ys).Last().Count())); Value("c19-gj-last-log", TakeLog());
        Outcome("c19-gj-count-groups", () => Show(a.GroupJoin(b, x => T("ok", x), y => T("ik", y), (x, ys) => ys).Select(ys => ys.Count()).ToArray())); Value("c19-gj-count-groups-log", TakeLog());
        Outcome("c19-tl-todictionary", () => Show(a.ToLookup(x => x % 3).ToDictionary(g => g.Key, g => g.Count()))); Value("c19-tl-todictionary-log", TakeLog());
        Outcome("c19-join-todictionary", () => Show(a.Join(b, x => x, y => y, (x, y) => x * 100 + y).ToDictionary(v => T("dk", v)))); Value("c19-join-todictionary-log", TakeLog());
        Outcome("c19-join-todictionary-element", () => Show(a.Join(b, x => x, y => y, (x, y) => x * 100 + y).Distinct().ToDictionary(v => T("dk", v), v => v + 1))); Value("c19-join-todictionary-element-log", TakeLog());
        Outcome("c19-groupjoin-todictionary", () => Show(a.Distinct().GroupJoin(b, x => x, y => y, (x, ys) => ys.Count()).ToDictionary(v => v % 3, v => v))); Value("c19-groupjoin-todictionary-log", TakeLog());
    }
}
