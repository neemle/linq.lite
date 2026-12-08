#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// LINQ-100 PR 1c, the negative control of the structured predicate fact (docs/design-stage-composition.md, 3.6): a predicate over an int array that has a call, an increment, an assignment, a division, checked arithmetic or a conversion must never be
// read a vector at a time. Every row prints the answer and the log of what the predicate did, so a vector loop that skipped a call, evaluated one twice or let a division or an overflow go unseen prints something else than plain LINQ does.
internal static partial class Program
{
    private static int ImpureTraced(int x) { FamilyLog.Log.Add("p" + x); return x; }

    private static int[] ImpureArray(int length) { var a = new int[length]; for (var i = 0; i < length; i++) a[i] = (i * 5 + 3) % 11 - 2; return a; }

    [CorpusEntry] static void ImpurePredicates()
    {
        var edge = new[] { 3, 7, 5, int.MaxValue, 9, 1, 2, 8, 11, 12, 4, 6, 10, 13, 14, 15, 16, 17, 18 };
        foreach (var length in new[] { 0, 1, 7, 9, 17, 33 })
        {
            var a = ImpureArray(length);
            var tail = length == 0 ? new int[0] : edge.Take(Math.Min(length, edge.Length)).ToArray();
            var n = 0;
            var m = 0;
            Outcome($"impure-call-count-{length}", () => Show(a.Count(x => ImpureTraced(x) > 3))); Value($"impure-call-count-log-{length}", TakeLog());
            Outcome($"impure-call-any-{length}", () => Show(a.Any(x => ImpureTraced(x) > 5))); Value($"impure-call-any-log-{length}", TakeLog());
            Outcome($"impure-call-all-{length}", () => Show(a.All(x => ImpureTraced(x) < 9))); Value($"impure-call-all-log-{length}", TakeLog());
            Outcome($"impure-call-first-{length}", () => Show(a.First(x => ImpureTraced(x) > 6))); Value($"impure-call-first-log-{length}", TakeLog());
            Outcome($"impure-call-firstordefault-{length}", () => Show(a.FirstOrDefault(x => ImpureTraced(x) > 6))); Value($"impure-call-firstordefault-log-{length}", TakeLog());
            Outcome($"impure-call-where-count-{length}", () => Show(a.Where(x => ImpureTraced(x) > 3).Count())); Value($"impure-call-where-count-log-{length}", TakeLog());
            n = 0; Outcome($"impure-increment-count-{length}", () => Show(a.Count(x => ++n > 2 && x > 0))); Value($"impure-increment-count-n-{length}", n);
            n = 0; Outcome($"impure-increment-any-{length}", () => Show(a.Any(x => n++ > 3))); Value($"impure-increment-any-n-{length}", n);
            n = 0; Outcome($"impure-assignment-count-{length}", () => Show(a.Count(x => (n = x) > 3))); Value($"impure-assignment-count-n-{length}", n);
            n = 0; m = 0; Outcome($"impure-compound-first-{length}", () => Show(a.FirstOrDefault(x => (m += x) > 8))); Value($"impure-compound-first-m-{length}", m);
            Outcome($"impure-division-count-{length}", () => Show(a.Count(x => 100 / (x - 5) > 3)));
            Outcome($"impure-division-any-{length}", () => Show(a.Any(x => 100 / (x - 5) > 30)));
            Outcome($"impure-division-all-{length}", () => Show(a.All(x => 100 / (x - 6) < 90)));
            Outcome($"impure-remainder-first-{length}", () => Show(a.First(x => x % (x - 7) == 1)));
            Outcome($"impure-checked-count-{length}", () => Show(tail.Count(x => checked(x + 1) > 4)));
            Outcome($"impure-checked-any-{length}", () => Show(tail.Any(x => checked(x * 2) > 100)));
            Outcome($"impure-checked-all-{length}", () => Show(tail.All(x => checked(x + 1) > 0)));
            Outcome($"impure-conversion-count-{length}", () => Show(a.Count(x => (long)x * 3000000000L > 5000000000L)));
            Outcome($"impure-conversion-any-{length}", () => Show(a.Any(x => (short)x > 3)));
            Outcome($"impure-conversion-first-{length}", () => Show(a.FirstOrDefault(x => (byte)x > 3)));
        }
    }
}
