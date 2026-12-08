#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream B second pass (LINQ-99): a run of Append and Prepend directly over an array reads the array by index (no enumerator); every result, exception, deferral and mutation seen through the run is the BCL's.
internal static partial class Program
{
    [CorpusEntry] static void BatchB16()
    {
        var a = new[] { 1, 2, 3, 4 };
        var empty = new int[0];
        var words = new[] { "x", "y" };
        int[]? nullArray = null;
        var big = new[] { int.MaxValue, 1 };
        Outcome("b16-append-sum", () => Show(a.Append(5).Sum()));
        Outcome("b16-prepend-sum", () => Show(a.Prepend(5).Sum()));
        Outcome("b16-append-prepend-sum", () => Show(a.Prepend(9).Append(5).Append(6).Sum()));
        Outcome("b16-empty-append-sum", () => Show(empty.Append(5).Sum()));
        Outcome("b16-empty-prepend-append-toarray", () => Show(empty.Prepend(1).Append(2).ToArray()));
        Outcome("b16-append-toarray", () => Show(a.Append(5).ToArray()));
        Outcome("b16-prepend-tolist", () => Show(a.Prepend(0).ToList()));
        Outcome("b16-append-count", () => Show(a.Append(5).Count()));
        Outcome("b16-append-first", () => Show(a.Append(5).First()));
        Outcome("b16-prepend-first", () => Show(a.Prepend(7).First()));
        Outcome("b16-append-last", () => Show(a.Append(5).Last()));
        Outcome("b16-append-min", () => Show(a.Append(-5).Min()));
        Outcome("b16-append-max", () => Show(a.Append(50).Max()));
        Outcome("b16-append-any", () => Show(empty.Append(1).Any()));
        Outcome("b16-append-contains", () => Show(a.Append(77).Contains(77)));
        Outcome("b16-append-strings", () => Show(words.Append("z").Prepend("w").ToArray()));
        Outcome("b16-append-sum-overflow", () => Show(big.Append(5).Sum()));
        Outcome("b16-append-sum-selector", () => Show(a.Append(5).Sum(v => v * 2)));
        Outcome("b16-append-where-sum", () => Show(a.Append(5).Where(v => v % 2 == 1).Sum()));
        Outcome("b16-append-select-sum", () => Show(a.Append(5).Select(v => v + 1).Sum()));
        Outcome("b16-append-take-toarray", () => Show(a.Append(5).Take(3).ToArray()));
        Outcome("b16-append-take-all-toarray", () => Show(a.Append(5).Take(10).ToArray()));
        Outcome("b16-prepend-skip-toarray", () => Show(a.Prepend(0).Skip(2).ToArray()));
        Outcome("b16-where-append-sum", () => Show(a.Where(v => v > 1).Append(5).Sum()));
        Outcome("b16-select-prepend-sum", () => Show(a.Select(v => v * 3).Prepend(1).Sum()));
        Outcome("b16-append-null-source", () => Show(nullArray!.Append(5).Sum()));
        Outcome("b16-append-null-source-toarray", () => Show(nullArray!.Prepend(5).ToArray()));
        Outcome("b16-append-deferred", () => { var m = new[] { 1, 2, 3 }; var q = m.Append(9); m[0] = 100; m[2] = 300; return Show(q.Sum()); });
        Outcome("b16-append-deferred-replace", () => { var m = new[] { 1, 2, 3 }; var q = m.Append(9); var r1 = q.Sum(); m[1] = 20; return Show(r1 + "," + q.Sum()); });
        Outcome("b16-append-mutating-selector", () => { var m = new[] { 1, 2, 3 }; return Show(m.Append(9).Select(v => { m[2] = 50; return v; }).Sum()); });
        Outcome("b16-append-mutating-where", () => { var m = new[] { 1, 2, 3, 4 }; return Show(m.Prepend(0).Where(v => { m[3] = 40; return v >= 0; }).ToArray()); });
        Outcome("b16-append-order", () => { var log = new List<string>(); var r = a.Append(5).Select(v => { log.Add("s" + v); return v; }).Take(2).ToArray(); return Show(string.Join(",", log) + "|" + string.Join(",", r)); });
        Outcome("b16-append-sum-selector-throws", () => Show(a.Append(5).Sum(v => v == 5 ? throw new InvalidOperationException("five") : v)));
        Outcome("b16-append-long-sum", () => Show(a.Append(5).Select(v => (long)v).Sum()));
        Outcome("b16-append-list-source", () => Show(new List<int> { 1, 2 }.Append(3).Sum()));
        Outcome("b16-append-aggregate", () => Show(a.Append(5).Aggregate(0L, (s, v) => s + v)));
        Outcome("b16-append-foreach-twice", () => { var q = a.Append(5); var t = 0; foreach (var v in q) t += v; foreach (var v in q) t += v; return Show(t); });
    }
}
