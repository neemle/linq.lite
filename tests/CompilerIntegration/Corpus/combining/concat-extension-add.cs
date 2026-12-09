#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatExtensionAdd()
    {
        int[] first = [1, 2, 3];
        int[] second = [4];
        ExtensionAddLazy(first);
        ExtensionAddDirect(first, second);
    }

    static void ExtensionAddLazy(int[] first)
    {
        int[]? none = null;
        Outcome("extension-add-lead-null-source",
            () => Show(none!.Where(x => true).Concat(new List<int> { "abc" }).Count()));
        Value("extension-add-lead-null-source-log", TakeLog());
        Outcome("extension-add-lead-null-source-toarray",
            () => Show(none!.Where(x => true).Concat(new List<int> { "abc" }).ToArray()));
        Value("extension-add-lead-null-source-toarray-log", TakeLog());
        Outcome("extension-add-cast-null-source",
            () => Show(none!.Where(x => true).Concat((IEnumerable<int>)new List<int> { "abc" }).Count()));
        Value("extension-add-cast-null-source-log", TakeLog());
        Outcome("extension-add-lazy-root-null-source",
            () => Show(none!.Where(x => true).Concat(new List<int> { "abc" }.Where(x => true)).Count()));
        Value("extension-add-lazy-root-null-source-log", TakeLog());
        Outcome("extension-add-lead-valid",
            () => Show(first.Where(x => true).Concat(new List<int> { "abc" }).Count()));
        Value("extension-add-lead-valid-log", TakeLog());
    }

    static void ExtensionAddDirect(int[] first, int[] second)
    {
        int[]? none = null;
        Outcome("extension-add-direct-null-first",
            () => Show(none!.Concat(second).Concat(new List<int> { "abc" }).Count()));
        Value("extension-add-direct-null-first-log", TakeLog());
        Outcome("extension-add-direct-valid",
            () => Show(first.Concat(second).Concat(new List<int> { "abc" }).Count()));
        Value("extension-add-direct-valid-log", TakeLog());
        Outcome("instance-add-null-first",
            () => Show(none!.Where(x => true).Concat(new List<int> { 5 }).Count()));
        Value("instance-add-null-first-log", TakeLog());
    }
}
