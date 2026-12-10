#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class LargeReportedList : List<int>, IList<int>
{
    int ICollection<int>.Count
    {
        get
        {
            FamilyLog.Log.Add("large-count");
            return int.MaxValue;
        }
    }

    int IList<int>.this[int index]
    {
        get
        {
            FamilyLog.Log.Add("large-item" + index);
            return 42;
        }
        set => throw new NotSupportedException();
    }
}

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatLeadNegativeOverflow()
    {
        int[] two = [1, 2];
        int[] six = [1, 2, 3, 4, 5, 6];
        List<int> items = [1, 2, 3];
        List<int> second = new LargeReportedList();

        Outcome("lead-select-two-elementat-min",
            () => Show(two.Select(x => x * 2).Concat(second).ElementAt(int.MinValue)));
        Value("lead-select-two-elementat-min-log", TakeLog());
        Outcome("lead-select-two-elementatordefault-min",
            () => Show(two.Select(x => x * 2).Concat(second).ElementAtOrDefault(int.MinValue)));
        Value("lead-select-two-elementatordefault-min-log", TakeLog());
        Outcome("lead-select-six-elementat-min",
            () => Show(six.Select(x => x * 2).Concat(second).ElementAt(int.MinValue)));
        Value("lead-select-six-elementat-min-log", TakeLog());
        Outcome("lead-list-select-elementat-min",
            () => Show(items.Select(x => x * 2).Concat(second).ElementAt(int.MinValue)));
        Value("lead-list-select-elementat-min-log", TakeLog());
        Outcome("lead-list-select-elementatordefault-min",
            () => Show(items.Select(x => x * 2).Concat(second).ElementAtOrDefault(int.MinValue)));
        Value("lead-list-select-elementatordefault-min-log", TakeLog());
        Outcome("lead-where-elementat-min", () => Show(six.Where(x => x > 1).Concat(second).ElementAt(int.MinValue)));
        Value("lead-where-elementat-min-log", TakeLog());
        Outcome("lead-where-elementatordefault-min",
            () => Show(six.Where(x => x > 1).Concat(second).ElementAtOrDefault(int.MinValue)));
        Value("lead-where-elementatordefault-min-log", TakeLog());
        Outcome("lead-where-select-elementat-min",
            () => Show(six.Where(x => x > 1).Select(x => x * 2).Concat(second).ElementAt(int.MinValue)));
        Value("lead-where-select-elementat-min-log", TakeLog());
        Outcome("lead-select-two-elementat-minus-one", () => Show(two.Select(x => x * 2).Concat(second).ElementAt(-1)));
        Value("lead-select-two-elementat-minus-one-log", TakeLog());
    }
}

internal sealed class CountedReportedList : List<int>, IList<int>
{
    int ICollection<int>.Count
    {
        get
        {
            FamilyLog.Log.Add("counted-count");
            return Count;
        }
    }

    int IList<int>.this[int index]
    {
        get
        {
            FamilyLog.Log.Add("counted-item" + index);
            return ((List<int>)this)[index];
        }
        set => throw new NotSupportedException();
    }
}

internal sealed class NegativeReportedList(int reported) : List<int>, IList<int>
{
    int ICollection<int>.Count
    {
        get
        {
            FamilyLog.Log.Add("negative-count");
            return reported;
        }
    }

    int IList<int>.this[int index]
    {
        get
        {
            FamilyLog.Log.Add("negative-item" + index);
            return 42;
        }
        set => throw new NotSupportedException();
    }
}

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatLeadAnyCount()
    {
        int[] one = [7];
        int[] two = [7, 8];
        int[] empty = [];
        List<int> items = [7, 8];
        List<int> large = new LargeReportedList();
        List<int> counted = new CountedReportedList { 5 };
        List<int> minusOne = new NegativeReportedList(-1);
        List<int> minusTwo = new NegativeReportedList(-2);

        int Twice(int x)
        {
            FamilyLog.Log.Add("twice" + x);
            return x * 2;
        }

        Outcome("lead-select-any-large", () => Show(one.Select(x => Twice(x)).Concat(large).Any()));
        Value("lead-select-any-large-log", TakeLog());
        Outcome("lead-select-two-any-large", () => Show(two.Select(x => Twice(x)).Concat(large).Any()));
        Value("lead-select-two-any-large-log", TakeLog());
        Outcome("lead-list-select-any-large", () => Show(items.Select(x => Twice(x)).Concat(large).Any()));
        Value("lead-list-select-any-large-log", TakeLog());
        Outcome("lead-select-any-counted", () => Show(one.Select(x => Twice(x)).Concat(counted).Any()));
        Value("lead-select-any-counted-log", TakeLog());
        Outcome("lead-list-select-any-counted", () => Show(items.Select(x => Twice(x)).Concat(counted).Any()));
        Value("lead-list-select-any-counted-log", TakeLog());
        Outcome("lead-select-any-minus-one", () => Show(one.Select(x => Twice(x)).Concat(minusOne).Any()));
        Value("lead-select-any-minus-one-log", TakeLog());
        Outcome("lead-select-any-minus-two", () => Show(one.Select(x => Twice(x)).Concat(minusTwo).Any()));
        Value("lead-select-any-minus-two-log", TakeLog());
        Outcome("lead-select-two-any-minus-two", () => Show(two.Select(x => Twice(x)).Concat(minusTwo).Any()));
        Value("lead-select-two-any-minus-two-log", TakeLog());
        Outcome("lead-list-select-any-minus-two", () => Show(items.Select(x => Twice(x)).Concat(minusTwo).Any()));
        Value("lead-list-select-any-minus-two-log", TakeLog());
        Outcome("lead-select-empty-any-minus-one", () => Show(empty.Select(x => Twice(x)).Concat(minusOne).Any()));
        Value("lead-select-empty-any-minus-one-log", TakeLog());
        Outcome("lead-select-empty-any-counted", () => Show(empty.Select(x => Twice(x)).Concat(counted).Any()));
        Value("lead-select-empty-any-counted-log", TakeLog());
    }
}

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatLeadToListReported()
    {
        int[] one = [7];
        int[] two = [7, 8];
        List<int> items = [7, 8];
        List<int> large = new LargeReportedList();
        List<int> counted = new CountedReportedList { 5 };
        List<int> minusOne = new NegativeReportedList(-1);
        List<int> minusTwo = new NegativeReportedList(-2);
        List<int> minusThree = new NegativeReportedList(-3);

        Outcome("lead-select-tolist-large", () => Show(one.Select(x => x * 2).Concat(large).ToList()));
        Value("lead-select-tolist-large-log", TakeLog());
        Outcome("lead-list-select-tolist-large", () => Show(items.Select(x => x * 2).Concat(large).ToList()));
        Value("lead-list-select-tolist-large-log", TakeLog());
        Outcome("lead-select-tolist-counted", () => Show(two.Select(x => x * 2).Concat(counted).ToList()));
        Value("lead-select-tolist-counted-log", TakeLog());
        Outcome("lead-select-tolist-minus-one", () => Show(one.Select(x => x * 2).Concat(minusOne).ToList()));
        Value("lead-select-tolist-minus-one-log", TakeLog());
        Outcome("lead-select-tolist-minus-two", () => Show(one.Select(x => x * 2).Concat(minusTwo).ToList()));
        Value("lead-select-tolist-minus-two-log", TakeLog());
        Outcome("lead-select-two-tolist-minus-two", () => Show(two.Select(x => x * 2).Concat(minusTwo).ToList()));
        Value("lead-select-two-tolist-minus-two-log", TakeLog());
        Outcome("lead-list-select-tolist-minus-two", () => Show(items.Select(x => x * 2).Concat(minusTwo).ToList()));
        Value("lead-list-select-tolist-minus-two-log", TakeLog());
        Outcome("lead-select-tolist-minus-three", () => Show(one.Select(x => x * 2).Concat(minusThree).ToList()));
        Value("lead-select-tolist-minus-three-log", TakeLog());
        Outcome("lead-where-tolist-minus-two", () => Show(two.Where(x => x > 0).Concat(minusTwo).ToList()));
        Value("lead-where-tolist-minus-two-log", TakeLog());
    }

    [CorpusEntry]
    static void ConcatLeadToArrayReported()
    {
        int[] one = [7];
        int[] two = [7, 8];
        List<int> items = [7, 8];
        List<int> large = new LargeReportedList();
        List<int> counted = new CountedReportedList { 5 };
        List<int> minusOne = new NegativeReportedList(-1);
        List<int> minusTwo = new NegativeReportedList(-2);
        List<int> minusThree = new NegativeReportedList(-3);

        Outcome("lead-select-toarray-large", () => Show(one.Select(x => x * 2).Concat(large).ToArray()));
        Value("lead-select-toarray-large-log", TakeLog());
        Outcome("lead-list-select-toarray-large", () => Show(items.Select(x => x * 2).Concat(large).ToArray()));
        Value("lead-list-select-toarray-large-log", TakeLog());
        Outcome("lead-select-toarray-counted", () => Show(two.Select(x => x * 2).Concat(counted).ToArray()));
        Value("lead-select-toarray-counted-log", TakeLog());
        Outcome("lead-select-toarray-minus-one", () => Show(one.Select(x => x * 2).Concat(minusOne).ToArray()));
        Value("lead-select-toarray-minus-one-log", TakeLog());
        Outcome("lead-select-toarray-minus-two", () => Show(one.Select(x => x * 2).Concat(minusTwo).ToArray()));
        Value("lead-select-toarray-minus-two-log", TakeLog());
        Outcome("lead-list-select-toarray-minus-two", () => Show(items.Select(x => x * 2).Concat(minusTwo).ToArray()));
        Value("lead-list-select-toarray-minus-two-log", TakeLog());
        Outcome("lead-select-toarray-minus-three", () => Show(one.Select(x => x * 2).Concat(minusThree).ToArray()));
        Value("lead-select-toarray-minus-three-log", TakeLog());
        Outcome("lead-where-toarray-minus-two", () => Show(two.Where(x => x > 0).Concat(minusTwo).ToArray()));
        Value("lead-where-toarray-minus-two-log", TakeLog());
    }
}
