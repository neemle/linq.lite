#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry] static void ConcatSealedListAnswers()
    {
        var items = new[] { new int[0], new[] { 5 }, new[] { 1, 2, 3 } };
        foreach (var first in items)
            foreach (var second in items)
            {
                var id = first.Length + "_" + second.Length;
                var a = new ConcatBag("a", "none", first);
                var b = new ConcatBag("b", "none", second);
                var c = new ConcatBag("c", "none", 4, 4);
                Outcome($"cb-count-{id}", () => Show(a.Concat(b).Count()));
                Value($"cb-count-log-{id}", TakeLog());
                Outcome($"cb-any-{id}", () => Show(a.Concat(b).Any()));
                Value($"cb-any-log-{id}", TakeLog());
                Outcome($"cb-first-{id}", () => Show(a.Concat(b).First()));
                Value($"cb-first-log-{id}", TakeLog());
                Outcome($"cb-last-{id}", () => Show(a.Concat(b).LastOrDefault()));
                Value($"cb-last-log-{id}", TakeLog());
                var at = first.Length;
                Outcome($"cb-elementat-{id}", () => Show(a.Concat(b).ElementAt(at)));
                Value($"cb-elementat-log-{id}", TakeLog());
                Outcome($"cb-contains-{id}", () => Show(a.Concat(b).Concat(c).Contains(4)));
                Value($"cb-contains-log-{id}", TakeLog());
                Outcome($"cb-toarray-{id}", () => Show(string.Join(",", a.Concat(b).ToArray())));
                Value($"cb-toarray-log-{id}", TakeLog());
                Outcome($"cb-toarray3-{id}", () => Show(string.Join(",", a.Concat(b).Concat(c).ToArray())));
                Value($"cb-toarray3-log-{id}", TakeLog());
                Outcome($"cb-tolist-{id}", () => Show(a.Concat(b).Concat(c).ToList().Capacity));
                Value($"cb-tolist-log-{id}", TakeLog());
            }
    }

    [CorpusEntry] static void ConcatSealedListOverflow()
    {
        var big = new ConcatBag("big", "count", 1);
        var other = new ConcatBag("other", "count", 2);
        Outcome("cb-overflow-count", () => Show(big.Concat(other).Count()));
        Value("cb-overflow-count-log", TakeLog());
        Outcome("cb-overflow-any", () => Show(big.Concat(other).Any()));
        Value("cb-overflow-any-log", TakeLog());
        Outcome("cb-overflow-toarray", () => Show(big.Concat(other).ToArray().Length));
        Value("cb-overflow-toarray-log", TakeLog());
        Outcome("cb-overflow-tolist", () => Show(big.Concat(other).ToList().Count));
        Value("cb-overflow-tolist-log", TakeLog());
    }

    [CorpusEntry] static void ConcatDisposalThrows()
    {
        foreach (var mode in new[] { "dispose", "movenext", "enumerator" })
            foreach (var position in new[] { 0, 1, 2 })
            {
                var parts = new ConcatBag[3];
                for (var i = 0; i < parts.Length; i++)
                    parts[i] = new ConcatBag("p" + i, i == position ? mode : "none", 1, 2, 3);
                var id = mode + "-" + position;
                var (p0, p1, p2) = (parts[0], parts[1], parts[2]);
                Outcome($"cd-longcount-{id}", () => Show(p0.Concat(p1).Concat(p2).LongCount()));
                Value($"cd-longcount-log-{id}", TakeLog());
                Outcome($"cd-longcount2-{id}", () => Show(p0.Concat(p1).LongCount()));
                Value($"cd-longcount2-log-{id}", TakeLog());
            }
    }

    [CorpusEntry] static void ConcatNullsAndEmpty()
    {
        int[] none = [];
        int[] some = [3, 4];
        int[]? missing = null;
        var empty = new List<int>();
        Outcome("cn-first-null", () => Show(missing!.Concat(some).Count()));
        Outcome("cn-second-null", () => Show(some.Concat(missing!).Count()));
        Outcome("cn-third-null", () => Show(some.Concat(some).Concat(missing!).Count()));
        Outcome("cn-all-empty-count", () => Show(none.Concat(none).Concat(none).Count()));
        Outcome("cn-all-empty-longcount", () => Show(none.Concat(none).Concat(none).LongCount()));
        Outcome("cn-all-empty-toarray", () => Show(none.Concat(none).Concat(none).ToArray().Length));
        Outcome("cn-all-empty-tolist", () => Show(none.Concat(none).Concat(none).ToList().Capacity));
        Outcome("cn-empty-lists-toarray", () => Show(empty.Concat(empty).ToArray().Length));
        Outcome("cn-empty-lists-three-toarray", () => Show(empty.Concat(empty).Concat(empty).ToArray().Length));
        Outcome("cn-empty-lists-three-tolist", () => Show(empty.Concat(empty).Concat(empty).ToList().Capacity));
    }
}
