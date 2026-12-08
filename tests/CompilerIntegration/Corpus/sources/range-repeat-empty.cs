#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 16: Enumerable.Range, Repeat and Empty followed by Skip, Take and a terminal (Range.SpeedOpt.cs, Repeat.SpeedOpt.cs, Empty.cs). RangeIterator and RepeatIterator are IList<T>s that answer count,
// element, Contains, ToArray and ToList without enumerating, and Skip and Take of them build a new iterator over the same values (or the empty array). Baseline against Soft is the only claim.
internal static partial class Program
{
    [CorpusEntry] static void BatchA16()
    {
        int n = 6; int k = 2; int zero = 0; int negative = -3;
        Outcome("bA16-range-count", () => Show(Enumerable.Range(3, 10).Count()));
        Outcome("bA16-range-count-variable", () => Show(Enumerable.Range(k, n).Count()));
        Outcome("bA16-range-longcount", () => Show(Enumerable.Range(3, 10).LongCount()));
        Outcome("bA16-range-count-zero", () => Show(Enumerable.Range(3, zero).Count()));
        Outcome("bA16-range-negative-count", () => Show(Enumerable.Range(3, negative).Count()));
        Outcome("bA16-range-overflow", () => Show(Enumerable.Range(int.MaxValue, 2).Count()));
        Outcome("bA16-range-max", () => Show(Enumerable.Range(int.MaxValue, 1).Last()));
        Outcome("bA16-range-max-count", () => Show(Enumerable.Range(int.MaxValue - 4, 5).Count()));
        Outcome("bA16-range-max-toarray", () => Show(Enumerable.Range(int.MaxValue - 2, 3).ToArray()));
        Outcome("bA16-range-min", () => Show(Enumerable.Range(int.MinValue, 3).ToList()));
        Outcome("bA16-range-any", () => Show(Enumerable.Range(3, 10).Any()));
        Outcome("bA16-range-any-zero", () => Show(Enumerable.Range(3, 0).Any()));
        Outcome("bA16-range-first", () => Show(Enumerable.Range(3, 10).First()));
        Outcome("bA16-range-first-empty", () => Show(Enumerable.Range(3, 0).First()));
        Outcome("bA16-range-firstordefault-empty", () => Show(Enumerable.Range(3, 0).FirstOrDefault()));
        Outcome("bA16-range-last", () => Show(Enumerable.Range(3, 10).Last()));
        Outcome("bA16-range-last-empty", () => Show(Enumerable.Range(3, 0).LastOrDefault()));
        Outcome("bA16-range-elementat", () => Show(Enumerable.Range(3, 10).ElementAt(4)));
        Outcome("bA16-range-elementat-out", () => Show(Enumerable.Range(3, 10).ElementAt(10)));
        Outcome("bA16-range-elementat-negative", () => Show(Enumerable.Range(3, 10).ElementAt(-1)));
        Outcome("bA16-range-elementat-empty", () => Show(Enumerable.Range(3, 0).ElementAt(0)));
        Outcome("bA16-range-elementatordefault-out", () => Show(Enumerable.Range(3, 10).ElementAtOrDefault(99)));
        Outcome("bA16-range-contains", () => Show(Enumerable.Range(3, 10).Contains(12)));
        Outcome("bA16-range-contains-below", () => Show(Enumerable.Range(3, 10).Contains(2)));
        Outcome("bA16-range-contains-above", () => Show(Enumerable.Range(3, 10).Contains(13)));
        Outcome("bA16-range-contains-empty", () => Show(Enumerable.Range(3, 0).Contains(3)));
        Outcome("bA16-range-toarray", () => Show(Enumerable.Range(3, 5).ToArray()));
        Outcome("bA16-range-toarray-empty", () => Show(Enumerable.Range(3, 0).ToArray()));
        Outcome("bA16-range-tolist", () => Show(Enumerable.Range(-2, 5).ToList()));
        Outcome("bA16-range-skip-count", () => Show(Enumerable.Range(3, 10).Skip(4).Count()));
        Outcome("bA16-range-skip-all", () => Show(Enumerable.Range(3, 10).Skip(10).Count()));
        Outcome("bA16-range-skip-beyond", () => Show(Enumerable.Range(3, 10).Skip(100).Any()));
        Outcome("bA16-range-skip-negative", () => Show(Enumerable.Range(3, 10).Skip(-5).First()));
        Outcome("bA16-range-skip-zero", () => Show(Enumerable.Range(3, 10).Skip(0).Last()));
        Outcome("bA16-range-take-count", () => Show(Enumerable.Range(3, 10).Take(4).Count()));
        Outcome("bA16-range-take-more", () => Show(Enumerable.Range(3, 10).Take(40).Count()));
        Outcome("bA16-range-take-zero", () => Show(Enumerable.Range(3, 10).Take(0).Any()));
        Outcome("bA16-range-take-negative", () => Show(Enumerable.Range(3, 10).Take(-1).ToArray()));
        Outcome("bA16-range-skip-take", () => Show(Enumerable.Range(3, 10).Skip(2).Take(5).ToArray()));
        Outcome("bA16-range-take-skip", () => Show(Enumerable.Range(3, 10).Take(5).Skip(2).ToList()));
        Outcome("bA16-range-skip-skip", () => Show(Enumerable.Range(3, 10).Skip(2).Skip(3).First()));
        Outcome("bA16-range-take-take", () => Show(Enumerable.Range(3, 10).Take(7).Take(3).Last()));
        Outcome("bA16-range-skip-take-last", () => Show(Enumerable.Range(3, 10).Skip(2).Take(5).Last()));
        Outcome("bA16-range-skip-take-elementat", () => Show(Enumerable.Range(3, 10).Skip(2).Take(5).ElementAt(4)));
        Outcome("bA16-range-skip-take-elementat-out", () => Show(Enumerable.Range(3, 10).Skip(2).Take(5).ElementAt(5)));
        Outcome("bA16-range-skip-take-contains", () => Show(Enumerable.Range(3, 10).Skip(2).Take(5).Contains(9)));
        Outcome("bA16-range-skip-take-contains-out", () => Show(Enumerable.Range(3, 10).Skip(2).Take(5).Contains(10)));
        Outcome("bA16-range-skip-all-first", () => Show(Enumerable.Range(3, 10).Skip(10).First()));
        Outcome("bA16-range-skip-all-contains", () => Show(Enumerable.Range(3, 10).Skip(10).Contains(3)));
        Outcome("bA16-range-variables", () => Show(Enumerable.Range(k, n).Skip(k).Take(k).ToArray()));
        Outcome("bA16-repeat-count", () => Show(Enumerable.Repeat(7, 5).Count()));
        Outcome("bA16-repeat-zero", () => Show(Enumerable.Repeat(7, 0).Count()));
        Outcome("bA16-repeat-negative", () => Show(Enumerable.Repeat(7, -1).Count()));
        Outcome("bA16-repeat-first", () => Show(Enumerable.Repeat("a", 5).First()));
        Outcome("bA16-repeat-last", () => Show(Enumerable.Repeat("a", 5).Last()));
        Outcome("bA16-repeat-first-empty", () => Show(Enumerable.Repeat("a", 0).First()));
        Outcome("bA16-repeat-elementat", () => Show(Enumerable.Repeat("a", 5).ElementAt(4)));
        Outcome("bA16-repeat-elementat-out", () => Show(Enumerable.Repeat("a", 5).ElementAt(5)));
        Outcome("bA16-repeat-elementatordefault-out", () => Show(Enumerable.Repeat("a", 5).ElementAtOrDefault(5) == null));
        Outcome("bA16-repeat-contains", () => Show(Enumerable.Repeat("a", 5).Contains("a")));
        Outcome("bA16-repeat-contains-no", () => Show(Enumerable.Repeat("a", 5).Contains("b")));
        Outcome("bA16-repeat-contains-null", () => Show(Enumerable.Repeat<string?>(null, 2).Contains(null)));
        Outcome("bA16-repeat-toarray", () => Show(Enumerable.Repeat(7, 3).ToArray()));
        Outcome("bA16-repeat-toarray-null", () => Show(Enumerable.Repeat<string?>(null, 3).ToArray().Length));
        Outcome("bA16-repeat-tolist", () => Show(Enumerable.Repeat('x', 4).ToList()));
        Outcome("bA16-repeat-skip-take", () => Show(Enumerable.Repeat(7, 10).Skip(3).Take(4).Count()));
        Outcome("bA16-repeat-skip-all", () => Show(Enumerable.Repeat(7, 10).Skip(10).Any()));
        Outcome("bA16-repeat-take-toarray", () => Show(Enumerable.Repeat(7, 10).Take(3).ToArray()));
        Outcome("bA16-repeat-take-zero", () => Show(Enumerable.Repeat(7, 10).Take(0).Count()));
        Outcome("bA16-repeat-longcount", () => Show(Enumerable.Repeat(7, 10).LongCount()));
        Outcome("bA16-empty-count", () => Show(Enumerable.Empty<int>().Count()));
        Outcome("bA16-empty-any", () => Show(Enumerable.Empty<string>().Any()));
        Outcome("bA16-empty-first", () => Show(Enumerable.Empty<int>().First()));
        Outcome("bA16-empty-firstordefault", () => Show(Enumerable.Empty<int>().FirstOrDefault()));
        Outcome("bA16-empty-last", () => Show(Enumerable.Empty<int>().Last()));
        Outcome("bA16-empty-elementat", () => Show(Enumerable.Empty<int>().ElementAt(0)));
        Outcome("bA16-empty-elementatordefault", () => Show(Enumerable.Empty<int>().ElementAtOrDefault(0)));
        Outcome("bA16-empty-contains", () => Show(Enumerable.Empty<int>().Contains(0)));
        Outcome("bA16-empty-toarray", () => Show(Enumerable.Empty<int>().ToArray().Length));
        Outcome("bA16-empty-tolist", () => Show(Enumerable.Empty<int>().ToList().Count));
        Outcome("bA16-empty-skip-take", () => Show(Enumerable.Empty<int>().Skip(2).Take(3).Count()));
        Outcome("bA16-arguments-order", () => { var log = new List<string>(); int Tick(string name, int value) { log.Add(name); return value; } var r = Show(Enumerable.Range(Tick("s", 1), Tick("c", 9)).Skip(Tick("k", 2)).Take(Tick("t", 3)).ElementAt(Tick("i", 1))); return r + "|" + string.Join(",", log); });
    }
}
