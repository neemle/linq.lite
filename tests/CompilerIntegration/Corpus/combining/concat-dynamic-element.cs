#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatDynamicElement()
    {
        int[] first = [1, 2, 3];
        int[] second = [4];
        dynamic loud = new LoudElement();
        DynamicElementLazy(first, loud);
        DynamicElementDirect(first, second, loud);
    }

    static void DynamicElementLazy(int[] first, dynamic loud)
    {
        int[]? none = null;
        Outcome("dynamic-list-lazy-null-source",
            () => Show(none!.Where(x => true).Concat(new List<int> { loud }.Where(x => true)).ToArray()));
        Value("dynamic-list-lazy-null-source-log", TakeLog());
        Outcome("dynamic-list-lazy-valid",
            () => Show(first.Where(x => true).Concat(new List<int> { loud }.Where(x => true)).ToArray()));
        Value("dynamic-list-lazy-valid-log", TakeLog());
    }

    static void DynamicElementDirect(int[] first, int[] second, dynamic loud)
    {
        int[]? none = null;
        Outcome("dynamic-array-direct-null-first",
            () => Show(none!.Concat(second).Concat(new int[] { loud }).Count()));
        Value("dynamic-array-direct-null-first-log", TakeLog());
        Outcome("dynamic-array-lead-null-source",
            () => Show(none!.Where(x => true).Concat(new int[] { loud }).Count()));
        Value("dynamic-array-lead-null-source-log", TakeLog());
        Outcome("dynamic-array-direct-valid", () => Show(first.Concat(second).Concat(new int[] { loud }).Count()));
        Value("dynamic-array-direct-valid-log", TakeLog());
        Outcome("dynamic-list-direct-null-first",
            () => Show(none!.Concat(second).Concat(new List<int> { loud }).Count()));
        Value("dynamic-list-direct-null-first-log", TakeLog());
    }
}
