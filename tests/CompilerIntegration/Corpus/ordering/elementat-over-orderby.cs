#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch C8 (stream C): ElementAt and ElementAtOrDefault over OrderBy and ThenBy (index 0 is the CachingComparer scan of TryGetFirst, a larger index the sorted map) and First and Last over orderings with a user comparer
// (OrderedEnumerable.cs: the comparer replaces the default one; the scan calls it once per element after the first). Every row prints the result (or the exception) and the log of every traced lambda; the differential
// (Baseline against Soft) is the only claim.
internal sealed class C8Compare : IComparer<int>
{
    public int Compare(int x, int y) { FamilyLog.Log.Add("cmp" + x + "," + y); return x.CompareTo(y); }
}

internal static partial class Program
{
    [CorpusEntry] static void BatchC8()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        string?[] words = { "b", "B", null, "a", "bb", "a", null, "A" };
        var idx = 0;
        var cmp = new C8Compare();
        Outcome("c8-ob-tb-elementat0", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).ElementAt(0))); Value("c8-ob-tb-elementat0-log", TakeLog());
        Outcome("c8-ob-tbd-elementat0", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenByDescending(x => T("k2", x)).ElementAt(0))); Value("c8-ob-tbd-elementat0-log", TakeLog());
        Outcome("c8-ob-tb-elementatordefault0", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).ElementAtOrDefault(0))); Value("c8-ob-tb-elementatordefault0-log", TakeLog());
        Outcome("c8-ob-tb-elementat1", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).ElementAt(1))); Value("c8-ob-tb-elementat1-log", TakeLog());
        Outcome("c8-ob-tb-elementat3", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).ElementAt(3))); Value("c8-ob-tb-elementat3-log", TakeLog());
        Outcome("c8-ob-tb-elementat6", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).ElementAt(6))); Value("c8-ob-tb-elementat6-log", TakeLog());
        Outcome("c8-ob-tb-elementat7-throws", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).ElementAt(7))); Value("c8-ob-tb-elementat7-throws-log", TakeLog());
        Outcome("c8-ob-tb-elementatordefault7", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).ElementAtOrDefault(7))); Value("c8-ob-tb-elementatordefault7-log", TakeLog());
        Outcome("c8-ob-tb-tb-elementat2", () => Show(a.OrderByDescending(x => T("k1", x % 2)).ThenBy(x => T("k2", x % 3)).ThenBy(x => T("k3", x)).ElementAt(2))); Value("c8-ob-tb-tb-elementat2-log", TakeLog());
        Outcome("c8-where-ob-tb-elementat0", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).ElementAt(0))); Value("c8-where-ob-tb-elementat0-log", TakeLog());
        Outcome("c8-where-ob-tb-elementat2", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).ElementAt(2))); Value("c8-where-ob-tb-elementat2-log", TakeLog());
        Outcome("c8-select-ob-tb-elementat0", () => Show(a.Select(x => T("s", x * 2)).OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).ElementAt(0))); Value("c8-select-ob-tb-elementat0-log", TakeLog());
        Outcome("c8-empty-ob-tb-elementat0", () => Show(Array.Empty<int>().OrderBy(x => T("k1", x)).ThenBy(x => T("k2", x)).ElementAt(0))); Value("c8-empty-ob-tb-elementat0-log", TakeLog());
        Outcome("c8-empty-ob-tb-elementatordefault0", () => Show(Array.Empty<int>().OrderBy(x => T("k1", x)).ThenBy(x => T("k2", x)).ElementAtOrDefault(0))); Value("c8-empty-ob-tb-elementatordefault0-log", TakeLog());
        Outcome("c8-ob-elementat0", () => Show(a.OrderBy(x => T("k1", x % 3)).ElementAt(0))); Value("c8-ob-elementat0-log", TakeLog());
        Outcome("c8-ob-var-elementat", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenBy(x => T("k2", x)).ElementAt(idx))); Value("c8-ob-var-elementat-log", TakeLog());
        Outcome("c8-ob-cmp-first", () => Show(a.OrderBy(x => T("k1", x), cmp).First())); Value("c8-ob-cmp-first-log", TakeLog());
        Outcome("c8-ob-cmp-last", () => Show(a.OrderBy(x => T("k1", x), cmp).Last())); Value("c8-ob-cmp-last-log", TakeLog());
        Outcome("c8-obd-cmp-first", () => Show(a.OrderByDescending(x => T("k1", x), cmp).First())); Value("c8-obd-cmp-first-log", TakeLog());
        Outcome("c8-ob-cmp-tb-first", () => Show(a.OrderBy(x => T("k1", x % 3), cmp).ThenBy(x => T("k2", x), cmp).First())); Value("c8-ob-cmp-tb-first-log", TakeLog());
        Outcome("c8-ob-tb-cmp-last", () => Show(a.OrderBy(x => T("k1", x % 3)).ThenByDescending(x => T("k2", x), cmp).Last())); Value("c8-ob-tb-cmp-last-log", TakeLog());
        Outcome("c8-ob-cmp-elementat0", () => Show(a.OrderBy(x => T("k1", x), cmp).ElementAt(0))); Value("c8-ob-cmp-elementat0-log", TakeLog());
        Outcome("c8-ob-cmp-null-first", () => Show(a.OrderBy(x => T("k1", x), null).First())); Value("c8-ob-cmp-null-first-log", TakeLog());
        Outcome("c8-ob-cmp-ordinal-first", () => Show(words.Where(x => x != null).OrderBy(x => x, StringComparer.Ordinal).First())); Value("c8-ob-cmp-ordinal-first-log", TakeLog());
        Outcome("c8-ob-cmp-ordinalic-last", () => Show(words.Where(x => x != null).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ThenBy(x => x!.Length).Last())); Value("c8-ob-cmp-ordinalic-last-log", TakeLog());
        Outcome("c8-ob-cmp-last-pred", () => Show(a.OrderBy(x => T("k1", x), cmp).Last(x => T("p", x) > 1))); Value("c8-ob-cmp-last-pred-log", TakeLog());
        Outcome("c8-where-ob-cmp-first", () => Show(a.Where(x => T("w", x) > 1).OrderBy(x => T("k1", x), cmp).First())); Value("c8-where-ob-cmp-first-log", TakeLog());
        Outcome("c8-ob-cmp-empty-first", () => Show(Array.Empty<int>().OrderBy(x => x, cmp).FirstOrDefault(-5))); Value("c8-ob-cmp-empty-first-log", TakeLog());
        Outcome("c8-obd-cmp-last", () => Show(a.OrderByDescending(x => T("k1", x), cmp).Last())); Value("c8-obd-cmp-last-log", TakeLog());
        Outcome("c8-where-obd-cmp-first", () => Show(a.Where(x => T("w", x) > 1).OrderByDescending(x => T("k1", x), cmp).First())); Value("c8-where-obd-cmp-first-log", TakeLog());
        Outcome("c8-where-obd-cmp-last", () => Show(a.Where(x => T("w", x) > 1).OrderByDescending(x => T("k1", x), cmp).Last())); Value("c8-where-obd-cmp-last-log", TakeLog());
        Outcome("c8-obd-cmp-tb-first", () => Show(a.OrderByDescending(x => T("k1", x % 3), cmp).ThenBy(x => T("k2", x)).First())); Value("c8-obd-cmp-tb-first-log", TakeLog());
        Outcome("c8-obd-cmp-tb-last", () => Show(a.OrderByDescending(x => T("k1", x % 3), cmp).ThenBy(x => T("k2", x)).Last())); Value("c8-obd-cmp-tb-last-log", TakeLog());
        Outcome("c8-ob-cmp-tbd-first", () => Show(a.OrderBy(x => T("k1", x % 3), cmp).ThenByDescending(x => T("k2", x), cmp).First())); Value("c8-ob-cmp-tbd-first-log", TakeLog());
        Outcome("c8-obd-cmp-elementat0", () => Show(a.OrderByDescending(x => T("k1", x), cmp).ElementAt(0))); Value("c8-obd-cmp-elementat0-log", TakeLog());
        Outcome("c8-obd-cmp-last-pred", () => Show(a.OrderByDescending(x => T("k1", x), cmp).Last(x => T("p", x) > 1))); Value("c8-obd-cmp-last-pred-log", TakeLog());
    }
}
