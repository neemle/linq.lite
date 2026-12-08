#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// LINQ-100 PR 2c: Single and SingleOrDefault (plain, with a predicate, with the default value) and the nullable forms of Sum, Average, Min and Max, over sequences of every length around one, with traced lambdas so that a lambda called twice,
// not at all, or after the exception shows in the log. A sequence of no item, of one, of several that match and of several that do not; values with no value at the start, in the middle and everywhere.
internal static partial class Program
{
    private static bool SnTest(int x) { FamilyLog.Log.Add("p" + x); return x > 3; }

    private static int? SnNullable(int x) { FamilyLog.Log.Add("n" + x); return x % 3 == 0 ? null : x; }

    private static double? SnDouble(int x) { FamilyLog.Log.Add("d" + x); return x % 4 == 0 ? null : x * 0.5; }

    [CorpusEntry] static void SingleAndNullableNumeric()
    {
        var sets = new[] { new int[0], new[] { 3 }, new[] { 4 }, new[] { 4, 5 }, new[] { 3, 6, 9 }, new[] { 3, 4, 6 }, new[] { 2, 3, 4, 5 }, new[] { 4, 3, 5, 6, 9, 8 } };
        foreach (var a in sets)
        {
            var id = a.Length == 0 ? "empty" : string.Join("_", a);
            var list = new List<int>(a);
            Outcome($"sn-single-where-{id}", () => Show(a.Where(x => x > 3).Single())); Value($"sn-single-where-log-{id}", TakeLog());
            Outcome($"sn-singleordefault-where-{id}", () => Show(a.Where(x => x > 3).SingleOrDefault())); Value($"sn-singleordefault-where-log-{id}", TakeLog());
            Outcome($"sn-singleordefault-default-where-{id}", () => Show(a.Where(x => x > 3).SingleOrDefault(-1)));
            Outcome($"sn-single-select-{id}", () => Show(a.Select(x => x + 1).Single()));
            Outcome($"sn-singleordefault-select-{id}", () => Show(a.Select(x => x * 2).SingleOrDefault(-7)));
            Outcome($"sn-single-predicate-{id}", () => Show(a.Single(x => SnTest(x)))); Value($"sn-single-predicate-log-{id}", TakeLog());
            Outcome($"sn-singleordefault-predicate-{id}", () => Show(a.SingleOrDefault(x => SnTest(x)))); Value($"sn-singleordefault-predicate-log-{id}", TakeLog());
            Outcome($"sn-singleordefault-predicate-default-{id}", () => Show(a.SingleOrDefault(x => SnTest(x), -9))); Value($"sn-singleordefault-predicate-default-log-{id}", TakeLog());
            Outcome($"sn-single-where-predicate-{id}", () => Show(a.Where(x => x > 2).Single(x => SnTest(x)))); Value($"sn-single-where-predicate-log-{id}", TakeLog());
            Outcome($"sn-singleordefault-select-predicate-{id}", () => Show(a.Select(x => x + 1).SingleOrDefault(x => x > 4, -3)));
            Outcome($"sn-single-list-select-{id}", () => Show(list.Select(x => x - 1).Single()));
            Outcome($"sn-single-list-where-predicate-{id}", () => Show(list.Where(x => x > 0).Single(x => x > 3)));
            Outcome($"sn-singleordefault-list-where-{id}", () => Show(list.Where(x => x > 3).SingleOrDefault(-2)));

            Outcome($"sn-sum-nullable-select-{id}", () => Show(a.Select(x => SnNullable(x)).Sum())); Value($"sn-sum-nullable-select-log-{id}", TakeLog());
            Outcome($"sn-sum-nullable-selector-{id}", () => Show(a.Sum(x => SnNullable(x)))); Value($"sn-sum-nullable-selector-log-{id}", TakeLog());
            Outcome($"sn-average-nullable-select-{id}", () => Show(a.Select(x => SnNullable(x)).Average())); Value($"sn-average-nullable-select-log-{id}", TakeLog());
            Outcome($"sn-average-nullable-selector-{id}", () => Show(a.Average(x => SnNullable(x)))); Value($"sn-average-nullable-selector-log-{id}", TakeLog());
            Outcome($"sn-min-nullable-select-{id}", () => Show(a.Select(x => SnNullable(x)).Min())); Value($"sn-min-nullable-select-log-{id}", TakeLog());
            Outcome($"sn-max-nullable-selector-{id}", () => Show(a.Max(x => SnNullable(x)))); Value($"sn-max-nullable-selector-log-{id}", TakeLog());
            Outcome($"sn-min-nullable-selector-where-{id}", () => Show(a.Where(x => x > 2).Min(x => SnNullable(x)))); Value($"sn-min-nullable-selector-where-log-{id}", TakeLog());
            Outcome($"sn-sum-nullable-long-{id}", () => Show(a.Select(x => (long?)SnNullable(x)).Sum()));
            Outcome($"sn-max-nullable-long-{id}", () => Show(a.Select(x => (long?)SnNullable(x)).Max()));
            Outcome($"sn-sum-nullable-double-{id}", () => Show(a.Select(x => SnDouble(x)).Sum())); Value($"sn-sum-nullable-double-log-{id}", TakeLog());
            Outcome($"sn-average-nullable-double-{id}", () => Show(a.Average(x => SnDouble(x)))); Value($"sn-average-nullable-double-log-{id}", TakeLog());
            Outcome($"sn-min-nullable-double-{id}", () => Show(a.Select(x => SnDouble(x)).Min())); Value($"sn-min-nullable-double-log-{id}", TakeLog());
            Outcome($"sn-max-nullable-double-nan-{id}", () => Show(a.Max(x => x == 4 ? double.NaN : SnDouble(x)))); Value($"sn-max-nullable-double-nan-log-{id}", TakeLog());
            Outcome($"sn-min-nullable-double-nan-{id}", () => Show(a.Min(x => x == 4 ? (double?)double.NaN : SnDouble(x)))); Value($"sn-min-nullable-double-nan-log-{id}", TakeLog());
            Outcome($"sn-sum-nullable-decimal-{id}", () => Show(a.Sum(x => x % 3 == 0 ? (decimal?)null : x * 1.5m)));
            Outcome($"sn-average-nullable-decimal-{id}", () => Show(a.Select(x => x % 2 == 0 ? (decimal?)null : x * 1.5m).Average()));
            Outcome($"sn-average-nullable-float-{id}", () => Show(a.Average(x => x % 3 == 0 ? (float?)null : x * 0.25f)));
            Outcome($"sn-min-nullable-float-{id}", () => Show(a.Select(x => x % 3 == 0 ? (float?)null : x * 0.25f).Min()));
        }
    }
}
