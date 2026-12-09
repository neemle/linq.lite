#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatAfterStageOperandOrder()
    {
        int[]? none = null;
        List<int>? noList = null;
        TracedList<int>? noIList = null;
        TracedCollection<int>? noColl = null;
        int[] items = [1, 2, 3];

        int[] Make()
        {
            FamilyLog.Log.Add("make");
            return [9];
        }

        Outcome("select-last", () => Show(none!.Select(x => x + 1).Concat(Make()).Last()));
        Value("select-last-log", TakeLog());
        Outcome("where-last", () => Show(none!.Where(x => x > 0).Concat(Make()).Last()));
        Value("where-last-log", TakeLog());
        Outcome("select-count", () => Show(none!.Select(x => x + 1).Concat(Make()).Count()));
        Value("select-count-log", TakeLog());
        Outcome("select-contains", () => Show(none!.Select(x => x + 1).Concat(Make()).Contains(2)));
        Value("select-contains-log", TakeLog());
        Outcome("list-where-last", () => Show(noList!.Where(x => x > 0).Concat(Make()).Last()));
        Value("list-where-last-log", TakeLog());
        Outcome("sealed-ilist-select-count", () => Show(noIList!.Select(x => x + 1).Concat(Make()).Count()));
        Value("sealed-ilist-select-count-log", TakeLog());
        Outcome("sealed-collection-select-count", () => Show(noColl!.Select(x => x + 1).Concat(Make()).Count()));
        Value("sealed-collection-select-count-log", TakeLog());
        Outcome("sealed-collection-select-toarray", () => Show(noColl!.Select(x => x + 1).Concat(Make()).ToArray()));
        Value("sealed-collection-select-toarray-log", TakeLog());
        Outcome("window-last", () => Show(none!.Skip(1).Take(2).Concat(Make()).Last()));
        Value("window-last-log", TakeLog());
        Outcome("operand-after-source", () => Show(items.Select(x => x + 1).Concat(Make()).Last()));
        Value("operand-after-source-log", TakeLog());
    }
}
