#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatLead()
    {
        int[] items = [1, 2, 3, 4];
        int[] more = [5, 6];
        int[] empty = [];
        List<int> list = [7, 8, 9];
        int[] none = [];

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

        Outcome("lead-where-count", () => Show(items.Where(x => Keep(x)).Concat(more).Count()));
        Value("lead-where-count-log", TakeLog());
        Outcome("lead-select-count", () => Show(items.Select(x => Twice(x)).Concat(list).Count()));
        Value("lead-select-count-log", TakeLog());
        Outcome("lead-select-count-empty-second", () => Show(items.Select(x => Twice(x)).Concat(empty).Count()));
        Value("lead-select-count-empty-second-log", TakeLog());
        Outcome("lead-where-any", () => Show(items.Where(x => Keep(x)).Concat(more).Any()));
        Value("lead-where-any-log", TakeLog());
        Outcome("lead-where-first", () => Show(none.Where(x => Keep(x)).Concat(more).First()));
        Value("lead-where-first-log", TakeLog());
        Outcome("lead-select-last", () => Show(items.Select(x => Twice(x)).Concat(more).Last()));
        Value("lead-select-last-log", TakeLog());
        Outcome("lead-where-last", () => Show(items.Where(x => Keep(x)).Concat(empty).Last()));
        Value("lead-where-last-log", TakeLog());
        Outcome("lead-where-elementat", () => Show(items.Where(x => Keep(x)).Concat(more).ElementAt(2)));
        Value("lead-where-elementat-log", TakeLog());
        Outcome("lead-select-elementat", () => Show(items.Select(x => Twice(x)).Concat(list).ElementAt(5)));
        Value("lead-select-elementat-log", TakeLog());
        Outcome("lead-where-toarray",
            () => Show(string.Join(",", items.Where(x => Keep(x)).Concat(more).ToArray())));
        Value("lead-where-toarray-log", TakeLog());
        Outcome("lead-select-tolist",
            () => Show(string.Join(",", items.Select(x => Twice(x)).Concat(list).ToList())));
        Value("lead-select-tolist-log", TakeLog());
        Outcome("lead-where-toarray-empty-second",
            () => Show(string.Join(",", items.Where(x => Keep(x)).Concat(empty).ToArray())));
        Value("lead-where-toarray-empty-second-log", TakeLog());
        Outcome("lead-where-tolist-empty-lead",
            () => Show(string.Join(",", none.Where(x => Keep(x)).Concat(more).ToList())));
        Value("lead-where-tolist-empty-lead-log", TakeLog());
        Outcome("lead-list-select-where-contains",
            () => Show(list.Select(x => Twice(x)).Where(x => Keep(x)).Concat(more).Contains(6)));
        Value("lead-list-select-where-contains-log", TakeLog());
    }
}
