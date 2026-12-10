#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatRunBehindStagesNullSource()
    {
        int[] items = [1, 2, 3, 4];
        int[] more = [5, 6];
        List<int> list = [7, 8, 9];
        int[]? none = null;

        bool Keep(int x)
        {
            FamilyLog.Log.Add("keep" + x);
            return x % 2 == 0;
        }

        int Twice(int x)
        {
            FamilyLog.Log.Add("twice" + x);
            return x * 2;
        }

        Outcome("where-two-list-operands-tolist", () => Show(items.Where(x => Keep(x)).Concat(list).Concat(list).ToList()));
        Value("where-two-list-operands-tolist-log", TakeLog());
        Outcome("select-two-array-operands-tolist", () => Show(items.Select(x => Twice(x)).Concat(more).Concat(more).ToList()));
        Value("select-two-array-operands-tolist-log", TakeLog());
        Outcome("null-source-where-tolist", () => Show(none!.Where(x => Keep(x)).Concat(more).ToList()));
        Value("null-source-where-tolist-log", TakeLog());
        Outcome("null-source-select-tolist", () => Show(none!.Select(x => Twice(x)).Concat(list).ToList()));
        Value("null-source-select-tolist-log", TakeLog());
        Outcome("null-source-window-tolist", () => Show(none!.Skip(1).Select(x => Twice(x)).Concat(more).ToList()));
        Value("null-source-window-tolist-log", TakeLog());
        Outcome("null-second-where-tolist", () => Show(items.Where(x => Keep(x)).Concat(none!).ToList()));
        Value("null-second-where-tolist-log", TakeLog());
    }
}
