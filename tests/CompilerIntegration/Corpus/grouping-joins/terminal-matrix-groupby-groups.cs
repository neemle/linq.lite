#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 20 (GroupBy, head groupby-groups): every terminal of the coverage matrix against this chain head. Each row prints the result (or the exception) and the log of every traced
// lambda and source, so Baseline and Soft must agree on the evaluation order, the exceptions and the disposal whatever the planner decides.
// Generated from the head and terminal lists of the batch by a scratch script; the committed source is the artifact.

internal static partial class Program
{
    [CorpusEntry] static void Batch20_groupby_groups()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        var la = new List<int>(a);
        var lb = new List<int>(b);
        IEnumerable<int> ea = a;
        IEnumerable<int> eb = b;
        IEqualityComparer<int> tc = new TraceComparer();
        Outcome("groupby-groups-count", () => Show(a.GroupBy(x => T("k", x % 3)).Count())); Value("groupby-groups-count-log", TakeLog());
        Outcome("groupby-groups-longcount", () => Show(a.GroupBy(x => T("k", x % 3)).LongCount())); Value("groupby-groups-longcount-log", TakeLog());
        Outcome("groupby-groups-any", () => Show(a.GroupBy(x => T("k", x % 3)).Any())); Value("groupby-groups-any-log", TakeLog());
    }
}
