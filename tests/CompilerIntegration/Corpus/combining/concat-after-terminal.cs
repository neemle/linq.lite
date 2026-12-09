#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatAfterTerminal()
    {
        int[] a = [2, 3, 4];
        int[] b = [5, 6];
        int at = 3;

        int[] Make()
        {
            FamilyLog.Log.Add("make");
            return [7, 8];
        }

        Outcome("cat-count", () => Show(a.ToArray().Concat(Make()).Count()));
        Value("cat-count-log", TakeLog());
        Outcome("cat-elementat", () => Show(a.ToArray().Concat(Make()).ElementAt(at)));
        Value("cat-elementat-log", TakeLog());
        Outcome("cat-last", () => Show(Enumerable.Concat(a.ToArray(), Make()).Last()));
        Value("cat-last-log", TakeLog());
        Outcome("cat-last-list", () => Show(Enumerable.Concat(a.ToList(), Make()).Last()));
        Value("cat-last-list-log", TakeLog());
        Outcome("cat-toarray", () => Show(string.Join(",", a.ToList().Concat(Make()).ToArray())));
        Value("cat-toarray-log", TakeLog());
        Outcome("cat-two-concats", () => Show(a.Concat(b).ToArray().Concat(Make()).Count()));
        Value("cat-two-concats-log", TakeLog());
    }
}
