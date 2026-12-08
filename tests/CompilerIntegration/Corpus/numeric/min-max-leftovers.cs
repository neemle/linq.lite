#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B batch 6: Min and Max leftovers over types without a numeric overload, with selectors, comparers and nullable results, and ToDictionary after cheap-count iterators.
internal static partial class Program
{
    [CorpusEntry] static void BatchB6()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14, 9 };
        var la = new List<int>(a);
        IEnumerable<int> ea = a;
        string[] words = { "pear", "fig", "apple", "kiwi", "plum" };
        string?[] maybe = { "pear", null, "fig", null, "apple" };
        DateTime[] days = { new DateTime(2020, 5, 1), new DateTime(2019, 1, 1), new DateTime(2021, 2, 3) };
        int?[] nums = { 4, null, 2, 9, null };
        (int, string)[] tuples = { (2, "b"), (1, "z"), (2, "a") };
        var none = new string[0];
        Outcome("b6-min-string", () => Show(words.Min())); 
        Outcome("b6-max-string-where", () => Show(words.Where(w => T("w", w.Length) > 3).Max())); Value("b6-max-string-where-log", TakeLog());
        Outcome("b6-min-string-select", () => Show(a.Select(x => T("s", x).ToString()).Min())); Value("b6-min-string-select-log", TakeLog());
        Outcome("b6-min-string-selector", () => Show(a.Min(x => T("m", x).ToString()))); Value("b6-min-string-selector-log", TakeLog());
        Outcome("b6-max-string-selector-list", () => Show(la.Max(x => T("m", x).ToString()))); Value("b6-max-string-selector-list-log", TakeLog());
        Outcome("b6-min-null-strings", () => Show(maybe.Min()));
        Outcome("b6-max-null-strings", () => Show(maybe.Max()));
        Outcome("b6-min-empty-strings", () => Show(none.Min()));
        Outcome("b6-max-empty-strings-where", () => Show(words.Where(w => w.Length > 10).Max()));
        Outcome("b6-min-datetime", () => Show(days.Min()));
        Outcome("b6-max-datetime-selector", () => Show(days.Max(d => d.AddDays(1))));
        Outcome("b6-min-datetime-empty", () => Show(days.Where(d => d.Year > 3000).Min()));
        Outcome("b6-min-tuples", () => Show(tuples.Min()));
        Outcome("b6-max-tuples-selector", () => Show(a.Max(x => (x % 3, x))));
        Outcome("b6-min-nullable-int", () => Show(nums.Min()));
        Outcome("b6-max-nullable-int-where", () => Show(nums.Where(n => n != 9).Max()));
        Outcome("b6-min-nullable-selector", () => Show(a.Min(x => x > 5 ? (int?)null : x)));
        Outcome("b6-max-nullable-all-null", () => Show(a.Max(x => (int?)null)));
        Outcome("b6-min-enumerable-selector", () => Show(ea.Min(x => T("m", x).ToString()))); Value("b6-min-enumerable-selector-log", TakeLog());
        Outcome("b6-max-bool", () => Show(a.Select(x => x > 3).Max()));
        Outcome("b6-min-char", () => Show(words.Select(w => w[0]).Min()));
        Outcome("b6-max-byte", () => Show(a.Select(x => (byte)x).Max()));
        Outcome("b6-min-short-selector", () => Show(a.Min(x => (short)x)));
        Outcome("b6-max-uint-selector", () => Show(a.Max(x => (uint)x)));
        Outcome("b6-min-ulong", () => Show(a.Select(x => (ulong)x).Min()));
        Outcome("b6-max-float-nan", () => Show(a.Select(x => x == 3 ? float.NaN : x).Max()));
        Outcome("b6-min-double-nan", () => Show(a.Select(x => x == 3 ? double.NaN : (double)x).Min()));
        Outcome("b6-min-decimal-null", () => Show(a.Min(x => x > 5 ? (decimal?)null : x)));
        Outcome("b6-min-null-source", () => Show(((string[])null!).Where(w => w.Length > 1).Min()));
        Outcome("b6-max-null-selector", () => Show(a.Max((Func<int, string>)null!)));
        Outcome("b6-min-comparer", () => Show(words.Min(StringComparer.Ordinal)));
        Outcome("b6-max-comparer-where", () => Show(words.Where(w => w.Length > 3).Max(StringComparer.OrdinalIgnoreCase)));
        Outcome("b6-min-comparer-select-null", () => Show(maybe.Select(w => w).Min(StringComparer.Ordinal)));
        var cap = new int[] { 1, 2, 3, 4, 5 };
        var lcap = new List<int>(cap);
        Outcome("b6-todict-reverse", () => Show(cap.Reverse().ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b6-todict-reverse-list", () => Show(lcap.AsEnumerable().Reverse().ToDictionary(x => T("k", x), x => x * 2))); Value("b6-todict-reverse-list-log", TakeLog());
        Outcome("b6-todict-orderby", () => Show(cap.OrderBy(x => -x).ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b6-todict-orderby-keys", () => Show(cap.OrderByDescending(x => T("o", x)).ToDictionary(x => T("k", x)))); Value("b6-todict-orderby-keys-log", TakeLog());
        Outcome("b6-todict-append", () => Show(cap.Append(9).ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b6-todict-prepend-list", () => Show(lcap.Prepend(9).ToDictionary(x => x, x => T("v", x)))); Value("b6-todict-prepend-list-log", TakeLog());
        Outcome("b6-todict-concat", () => Show(cap.Concat(cap.Select(x => x + 10)).ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b6-todict-defaultifempty", () => Show(cap.DefaultIfEmpty().ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b6-todict-select-skip", () => Show(cap.Select(x => x * 2).Skip(1).ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b6-todict-select-select", () => Show(lcap.Select(x => x * 2).Select(x => x + 1).ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b6-todict-where", () => Show(cap.Where(x => x > 1).ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b6-todict-range", () => Show(Enumerable.Range(0, 5).ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b6-todict-cast", () => Show(cap.Cast<int>().ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b6-todict-distinct", () => Show(cap.Distinct().ToDictionary(x => x).EnsureCapacity(0)));
        Outcome("b6-todict-empty-select", () => Show(new int[0].Select(x => x).ToDictionary(x => x).EnsureCapacity(0)));
        int[]? nullArray = null;
        Outcome("b6-take-range-end-null-source", () => Show(nullArray!.Take(^2..).ToArray()));
        Outcome("b6-take-range-end-null-source-count", () => Show(nullArray!.Take(1..^1).Count()));
        Outcome("b6-take-range-end-suppressed", () => Show(cap!.Take(^2..).ToArray()));
        Outcome("b6-take-range-end-suppressed-list", () => Show((lcap!).Take(1..^1).ToList()));
    }
}
