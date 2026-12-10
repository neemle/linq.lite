#nullable enable
using System;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatLazyOperandOrder()
    {
        int[] first = [1, 2, 3];
        int[] second = [4, 5, 6];
        LazyOperandNullPredicate(first, second);
        LazyOperandNullLead(first, second);
        LazyOperandNullSecond(first, second);
        LazyOperandControls(first, second);
    }

    static void LazyOperandNullPredicate(int[] first, int[] second)
    {
        int[]? none = null;
        Func<int, bool>? missing = null;
        Func<int, int>? missingSelector = null;
        Outcome("lazy-null-source-null-predicate",
            () => Show(none!.Where(x => x > 1).Concat(second.Where(missing!)).ToArray()));
        Value("lazy-null-source-null-predicate-log", TakeLog());
        Outcome("lazy-null-source-null-selector",
            () => Show(none!.Where(x => x > 1).Concat(second.Select(missingSelector!)).ToArray()));
        Value("lazy-null-source-null-selector-log", TakeLog());
        Outcome("lazy-null-source-null-predicate-count",
            () => Show(none!.Select(x => x + 1).Concat(second.Where(missing!)).Count()));
        Value("lazy-null-source-null-predicate-count-log", TakeLog());
    }

    static void LazyOperandNullLead(int[] first, int[] second)
    {
        int[]? none = null;
        Func<int, bool>? missing = null;
        Outcome("lazy-null-lead-predicate-null-root",
            () => Show(first.Where(missing!).Concat(none!.Where(y => y > 1)).ToArray()));
        Value("lazy-null-lead-predicate-null-root-log", TakeLog());
        Outcome("lazy-null-lead-predicate-null-root-count",
            () => Show(first.Where(missing!).Select(x => x).Concat(none!.Where(y => y > 1)).Count()));
        Value("lazy-null-lead-predicate-null-root-count-log", TakeLog());
    }

    static void LazyOperandNullSecond(int[] first, int[] second)
    {
        int[]? none = null;
        int[]? missing = null;
        Outcome("lazy-null-source-null-inner-second",
            () => Show(none!.Where(x => x > 1).Concat(second.Concat(missing!)).ToArray()));
        Value("lazy-null-source-null-inner-second-log", TakeLog());
        Outcome("lazy-null-inner-second-only",
            () => Show(first.Where(x => x > 1).Concat(second.Concat(missing!)).ToArray()));
        Value("lazy-null-inner-second-only-log", TakeLog());
    }

    static void LazyOperandControls(int[] first, int[] second)
    {
        int[]? none = null;
        Outcome("lazy-control-null-source",
            () => Show(none!.Where(x => x > 1).Concat(second.Where(y => y > 1)).ToArray()));
        Value("lazy-control-null-source-log", TakeLog());
        Outcome("lazy-control-null-root",
            () => Show(first.Where(x => x > 1).Concat(none!.Where(y => y > 1)).ToArray()));
        Value("lazy-control-null-root-log", TakeLog());
        Outcome("lazy-control-both-null",
            () => Show(none!.Where(x => x > 1).Concat(none!.Where(y => y > 1)).ToArray()));
        Value("lazy-control-both-null-log", TakeLog());
        Outcome("lazy-control-valid", () => Show(first.Where(x => x > 1).Concat(second.Where(y => y > 4)).ToArray()));
        Value("lazy-control-valid-log", TakeLog());
        Outcome("lazy-control-valid-skip",
            () => Show(first.Select(x => x + 1).Concat(second.Select(y => y + 1).Skip(1)).ToArray()));
        Value("lazy-control-valid-skip-log", TakeLog());
    }
}
