#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C15 (stream C): Take and TakeWhile behind and between SelectMany and joins. A Take ends the query once its last element went through everything behind it, so its check sits at the end of the body of the loop it is in
// and leaves every loop; TakeWhile leaves at once. The differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC15()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        int[] c = { 5, 5, 1, 2, 7, 13, 41, 31, 3 };
        Outcome("c15-selectmany-take", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Take(3).ToArray())); Value("c15-selectmany-take-log", TakeLog());
        Outcome("c15-selectmany-take-exact", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Take(14).ToArray())); Value("c15-selectmany-take-exact-log", TakeLog());
        Outcome("c15-selectmany-take-more", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Take(100).ToArray())); Value("c15-selectmany-take-more-log", TakeLog());
        Outcome("c15-selectmany-take0", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Take(0).ToArray())); Value("c15-selectmany-take0-log", TakeLog());
        Outcome("c15-selectmany-take-first", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Take(3).First())); Value("c15-selectmany-take-first-log", TakeLog());
        Outcome("c15-selectmany-take-count", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Take(5).Count())); Value("c15-selectmany-take-count-log", TakeLog());
        Outcome("c15-selectmany-take-sum", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Take(5).Sum())); Value("c15-selectmany-take-sum-log", TakeLog());
        Outcome("c15-selectmany-takewhile", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).TakeWhile(v => T("tw", v) < 4).ToArray())); Value("c15-selectmany-takewhile-log", TakeLog());
        Outcome("c15-selectmany-where-take", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Where(v => T("w", v) > 2).Take(3).ToArray())); Value("c15-selectmany-where-take-log", TakeLog());
        Outcome("c15-take-selectmany", () => Show(a.Take(3).SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).ToArray())); Value("c15-take-selectmany-log", TakeLog());
        Outcome("c15-take-selectmany-take", () => Show(a.Take(4).SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Take(5).ToArray())); Value("c15-take-selectmany-take-log", TakeLog());
        Outcome("c15-selectmany-take-selectmany", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Take(5).SelectMany(v => new[] { v, v * 10 }).ToArray())); Value("c15-selectmany-take-selectmany-log", TakeLog());
        Outcome("c15-selectmany-take-selectmany-take", () => Show(a.SelectMany(x => new[] { T("m1", x), T("m2", x + 1) }).Take(5).SelectMany(v => new[] { v, v * 10 }).Take(7).ToArray())); Value("c15-selectmany-take-selectmany-take-log", TakeLog());
        Outcome("c15-where-selectmany-take", () => Show(a.Where(x => T("w", x) > 1).SelectMany(x => new[] { x, x + 1 }).Take(3).ToList())); Value("c15-where-selectmany-take-log", TakeLog());
        Outcome("c15-traced-selectmany-take", () => Show(new TracedSource<int>("src", 3, 1, 2).SelectMany(x => new TracedSource<int>("in" + x, x, x + 1)).Take(3).ToArray())); Value("c15-traced-selectmany-take-log", TakeLog());
        Outcome("c15-traced-selectmany-takewhile", () => Show(new TracedSource<int>("src", 3, 1, 2).SelectMany(x => new TracedSource<int>("in" + x, x, x + 1)).TakeWhile(v => T("tw", v) != 1).ToArray())); Value("c15-traced-selectmany-takewhile-log", TakeLog());
        Outcome("c15-join-selectmany-take", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => x * 10 + y).SelectMany(v => new[] { v, v + 1 }).Take(5).ToArray())); Value("c15-join-selectmany-take-log", TakeLog());
        Outcome("c15-join-take-selectmany", () => Show(a.Join(b, x => T("ok", x), y => T("ik", y), (x, y) => x * 10 + y).Take(3).SelectMany(v => new[] { T("m", v), v + 1 }).ToArray())); Value("c15-join-take-selectmany-log", TakeLog());
        Outcome("c15-join-take-selectmany-take", () => Show(a.Join(b, x => x, y => y, (x, y) => x * 10 + y).Take(3).SelectMany(v => new[] { v, v + 1 }).Take(4).ToArray())); Value("c15-join-take-selectmany-take-log", TakeLog());
        Outcome("c15-join-join-selectmany-takewhile", () => Show(a.Join(b, x => x, y => y, (x, y) => x * 10 + y).Join(c, x => x, z => z, (x, z) => x + z).SelectMany(v => new[] { v, v + 1 }).TakeWhile(v => v < 100).ToArray())); Value("c15-join-join-selectmany-takewhile-log", TakeLog());
        Outcome("c15-selectmany-last", () => Show(a.SelectMany(x => new[] { x, x + 1 }).Take(5).Last())); Value("c15-selectmany-last-log", TakeLog());
        Outcome("c15-selectmany-elementat", () => Show(a.SelectMany(x => new[] { x, x + 1 }).Take(5).ElementAt(2))); Value("c15-selectmany-elementat-log", TakeLog());
        Outcome("c15-q-from-from-take", () => Show((from x in a from y in b where x == y select x + y).Take(2).ToArray()));
    }
}
