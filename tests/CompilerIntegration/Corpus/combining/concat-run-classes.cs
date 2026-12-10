#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    private sealed class CountedList : List<int>
    {
        public CountedList(params int[] items) : base(items)
        {
        }
    }

    [CorpusEntry]
    static void ConcatRunClasses()
    {
        int[] items = [1, 2];
        int[] empty = [];
        List<int> list = [3];
        List<int> noList = [];
        var counted = new CountedList(4, 5);
        int[]? missing = null;
        int index = 4;

        Outcome("run-classes-count",
            () => Show(items.Concat(empty).Concat(list).Concat(noList).Concat(counted).Concat(items).Count()));
        Outcome("run-classes-toarray",
            () => Show(items.Concat(empty).Concat(list).Concat(noList).Concat(counted).Concat(items).ToArray()));
        Outcome("run-classes-empty",
            () => Show(empty.Concat(empty).Concat(noList).Concat(empty).Concat(noList).Concat(empty).Count()));
        Outcome("run-classes-last",
            () => Show(items.Concat(counted).Concat(empty).Concat(list).Concat(noList).Concat(empty).Last()));
        Outcome("run-classes-elementat",
            () => Show(items.Concat(counted).Concat(empty).Concat(list).Concat(noList).Concat(empty).ElementAt(index)));
        Outcome("run-classes-null",
            () => Show(items.Concat(counted).Concat(missing!).Concat(list).Concat(noList).Concat(empty).Count()));
    }
}
