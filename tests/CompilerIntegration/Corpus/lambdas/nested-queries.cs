#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C6 (stream C): queries inside the lambdas and operands of other queries. The inner query is rewritten first; the outer site is then planned again over the rewritten tree (RewriteEngine), so both are compiled.
// Every row prints the result (or the exception) and the log of every traced lambda; the differential (Baseline against Soft) is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchC6()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 3, 1, 4, 1, 5, 9, 2, 6 };
        int[] c = { 5, 5, 1, 2, 7 };
        Outcome("c6-nested-where-count", () => Show(a.Where(x => T("w", x) > 0 && b.Where(y => T("iw", y) == x).Count() > 0).ToArray())); Value("c6-nested-where-count-log", TakeLog());
        Outcome("c6-nested-select-any", () => Show(a.Select(x => b.Any(y => T("ia", y) == x)).ToArray())); Value("c6-nested-select-any-log", TakeLog());
        Outcome("c6-nested-select-sum", () => Show(a.Select(x => b.Where(y => y < x).Sum(y => T("is", y))).ToList())); Value("c6-nested-select-sum-log", TakeLog());
        Outcome("c6-nested-count-pred", () => Show(a.Count(x => b.Contains(T("c", x))))); Value("c6-nested-count-pred-log", TakeLog());
        Outcome("c6-nested-first", () => Show(a.Where(x => x > 1).Select(x => b.Where(y => y > x).FirstOrDefault()).ToArray())); Value("c6-nested-first-log", TakeLog());
        Outcome("c6-nested-orderby-key", () => Show(a.OrderBy(x => b.Count(y => y < x)).ToArray())); Value("c6-nested-orderby-key-log", TakeLog());
        Outcome("c6-nested-groupby-key", () => Show(a.GroupBy(x => b.Count(y => y < x)).Select(g => g.Key + ":" + g.Count()).ToArray())); Value("c6-nested-groupby-key-log", TakeLog());
        Outcome("c6-nested-select-toarray-in", () => Show(a.Select(x => b.Where(y => y < x).ToArray().Length).ToArray())); Value("c6-nested-select-toarray-in-log", TakeLog());
        Outcome("c6-nested-concat-arg", () => Show(a.Concat(b.Where(y => T("cw", y) > 1)).ToArray())); Value("c6-nested-concat-arg-log", TakeLog());
        Outcome("c6-nested-concat-arg-sel", () => Show(a.Select(x => x + 1).Concat(b.Select(y => T("cs", y))).Where(z => z > 2).ToArray())); Value("c6-nested-concat-arg-sel-log", TakeLog());
        Outcome("c6-nested-zip-arg", () => Show(a.Zip(b.Where(y => y > 0), (x, y) => x + y).ToArray())); Value("c6-nested-zip-arg-log", TakeLog());
        Outcome("c6-nested-contains-source", () => Show(a.Where(x => T("w", x) > 1).Contains(b.Sum()))); Value("c6-nested-contains-source-log", TakeLog());
        Outcome("c6-nested-first-arg", () => Show(a.FirstOrDefault(b.Max()))); Value("c6-nested-first-arg-log", TakeLog());
        Outcome("c6-nested-two-levels", () => Show(a.Select(x => b.Select(y => c.Count(z => z == x + y)).Sum()).ToArray())); Value("c6-nested-two-levels-log", TakeLog());
        Outcome("c6-nested-intersect-arg", () => Show(a.Intersect(b.Where(y => y > 1)).ToArray())); Value("c6-nested-intersect-arg-log", TakeLog());
        Outcome("c6-nested-throws", () => Show(a.Where(x => b.Where(y => y == 3 ? throw new InvalidOperationException("in") : y > x).Any()).ToArray())); Value("c6-nested-throws-log", TakeLog());
        Outcome("c6-nested-where-second-in-count", () => Show(a.Where(x => b.Count() > x).Count())); Value("c6-nested-where-second-in-count-log", TakeLog());
    }
}
