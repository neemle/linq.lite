#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// LINQ-100 PR 2, && and || in the structured predicate fact (docs/design-stage-composition.md, 3.6). A predicate whose operands are plain int arithmetic and comparison is read a vector at a time whichever of & && | || joins them: the operands have no effect and cannot throw, so
// the short circuit is not observable. A predicate with an operand that is a call, an increment, an assignment, a division, checked arithmetic or a conversion has no fact and keeps the BCL's loop, where the right operand runs only when the left does not decide.
// Every row prints the answer and the log of what the predicate did, so a vector loop that skipped a call, ran one twice, ran the right operand of a decided && or let a division by zero or an overflow go unseen prints something else than plain LINQ does.
internal static partial class Program
{
    private static int ScTraced(int x) { FamilyLog.Log.Add("c" + x); return x; }

    private static bool ScSide(int x) { FamilyLog.Log.Add("s" + x); return x % 2 == 0; }

    private static int[] ScArray(int length) { var a = new int[length]; for (var i = 0; i < length; i++) a[i] = (i * 7 + 3) % 13 - 4; return a; }

    [CorpusEntry] static void ShortCircuitPredicates()
    {
        var low = -2; var high = 6; const int Cap = 3;
        foreach (var length in new[] { 0, 1, 7, 9, 17, 33 })
        {
            var a = ScArray(length);
            // The operands are pure: the vector loop reads them a vector at a time, and the answer is the one plain LINQ gives.
            Outcome($"sc-pure-and-count-{length}", () => Show(a.Count(x => x > low && x < high)));
            Outcome($"sc-pure-and-any-{length}", () => Show(a.Any(x => x > low && x < high)));
            Outcome($"sc-pure-and-all-{length}", () => Show(a.All(x => x > low && x < high)));
            Outcome($"sc-pure-and-first-{length}", () => Show(a.First(x => x > low && x < high)));
            Outcome($"sc-pure-and-firstordefault-{length}", () => Show(a.FirstOrDefault(x => x > 4 && x < high)));
            Outcome($"sc-pure-or-count-{length}", () => Show(a.Count(x => x < low || x > high)));
            Outcome($"sc-pure-or-any-{length}", () => Show(a.Any(x => x < low || x > high)));
            Outcome($"sc-pure-or-all-{length}", () => Show(a.All(x => x >= low || x == high)));
            Outcome($"sc-pure-or-first-{length}", () => Show(a.First(x => x < low || x > 7)));
            Outcome($"sc-pure-or-firstordefault-{length}", () => Show(a.FirstOrDefault(x => x == Cap || x == high)));
            Outcome($"sc-pure-mixed-count-{length}", () => Show(a.Count(x => (x > low && x < high) || x == Cap && x != 0)));
            Outcome($"sc-pure-not-count-{length}", () => Show(a.Count(x => !(x > low && x < high) || (x & 1) == 0)));
            Outcome($"sc-pure-where-count-{length}", () => Show(a.Where(x => x > low && (x & 1) == 1 || x == 0).Count()));
            Outcome($"sc-pure-where-any-{length}", () => Show(a.Where(x => x > 5 || x < -3 && x != -4).Any()));
            Outcome($"sc-pure-where-first-{length}", () => Show(a.Where(x => x > low && x * 2 < high).First()));
            Outcome($"sc-pure-where-firstordefault-{length}", () => Show(a.Where(x => x > 9 || x < -4).FirstOrDefault()));
            Outcome($"sc-pure-edge-count-{length}", () => Show(a.Select(x => x * 1000003).ToArray().Count(x => x > int.MinValue + 1 && x < int.MaxValue || x == 0)));

            // A call on either side: the predicate has no fact, the BCL's loop calls the right operand only when the left does not decide, and the log shows it.
            Outcome($"sc-call-right-and-count-{length}", () => Show(a.Count(x => x > 0 && ScTraced(x) > 3))); Value($"sc-call-right-and-count-log-{length}", TakeLog());
            Outcome($"sc-call-left-and-count-{length}", () => Show(a.Count(x => ScTraced(x) > 0 && x < 6))); Value($"sc-call-left-and-count-log-{length}", TakeLog());
            Outcome($"sc-call-right-or-any-{length}", () => Show(a.Any(x => x < -3 || ScTraced(x) > 8))); Value($"sc-call-right-or-any-log-{length}", TakeLog());
            Outcome($"sc-call-right-or-all-{length}", () => Show(a.All(x => x > -5 || ScTraced(x) < 0))); Value($"sc-call-right-or-all-log-{length}", TakeLog());
            Outcome($"sc-call-right-and-first-{length}", () => Show(a.First(x => x > 1 && ScSide(x)))); Value($"sc-call-right-and-first-log-{length}", TakeLog());
            Outcome($"sc-call-right-or-firstordefault-{length}", () => Show(a.FirstOrDefault(x => x == 5 || ScSide(x)))); Value($"sc-call-right-or-firstordefault-log-{length}", TakeLog());
            Outcome($"sc-call-chain-and-count-{length}", () => Show(a.Count(x => x > low && x < high && ScTraced(x) != 1))); Value($"sc-call-chain-and-count-log-{length}", TakeLog());
            Outcome($"sc-call-nested-or-count-{length}", () => Show(a.Count(x => (x > high || x < low) && ScTraced(x) != 0 || x == Cap))); Value($"sc-call-nested-or-count-log-{length}", TakeLog());
            Outcome($"sc-call-where-and-count-{length}", () => Show(a.Where(x => x > 0 && ScTraced(x) > 2).Count())); Value($"sc-call-where-and-count-log-{length}", TakeLog());
            Outcome($"sc-call-where-or-first-{length}", () => Show(a.Where(x => x > 8 || ScSide(x)).First())); Value($"sc-call-where-or-first-log-{length}", TakeLog());
            Outcome($"sc-call-nonshort-and-count-{length}", () => Show(a.Count(x => x > 0 & ScTraced(x) > 3))); Value($"sc-call-nonshort-and-count-log-{length}", TakeLog());
            Outcome($"sc-call-nonshort-or-any-{length}", () => Show(a.Any(x => x < -3 | ScTraced(x) > 8))); Value($"sc-call-nonshort-or-any-log-{length}", TakeLog());

            // An increment or an assignment on the right: it runs for exactly the elements the left does not decide.
            var n = 0;
            n = 0; Outcome($"sc-increment-right-and-count-{length}", () => Show(a.Count(x => x > 0 && ++n > 2))); Value($"sc-increment-right-and-count-n-{length}", n);
            n = 0; Outcome($"sc-increment-right-or-any-{length}", () => Show(a.Any(x => x > 7 || n++ > 4))); Value($"sc-increment-right-or-any-n-{length}", n);
            n = 0; Outcome($"sc-increment-right-or-all-{length}", () => Show(a.All(x => x > -9 || n-- > 0))); Value($"sc-increment-right-or-all-n-{length}", n);
            n = 0; Outcome($"sc-assignment-right-and-first-{length}", () => Show(a.FirstOrDefault(x => x > 2 && (n = x) > 3))); Value($"sc-assignment-right-and-first-n-{length}", n);
            n = 0; Outcome($"sc-compound-right-or-count-{length}", () => Show(a.Count(x => x == 0 || (n += x) > 6))); Value($"sc-compound-right-or-count-n-{length}", n);
            n = 0; Outcome($"sc-increment-left-and-count-{length}", () => Show(a.Count(x => n++ > 1 && x > 0))); Value($"sc-increment-left-and-count-n-{length}", n);

            // A division or a remainder that the left operand guards: the guard is what keeps it from throwing, so the right operand must not run for the elements the left decides.
            var zero = 0;
            Outcome($"sc-guarded-division-and-count-{length}", () => Show(a.Count(x => x != 0 && 100 / x > 3)));
            Outcome($"sc-guarded-division-or-any-{length}", () => Show(a.Any(x => x == 0 || 100 / x > 20)));
            Outcome($"sc-guarded-division-and-all-{length}", () => Show(a.All(x => x != zero && 12 / x != 5)));
            Outcome($"sc-guarded-remainder-and-first-{length}", () => Show(a.FirstOrDefault(x => x != 0 && 12 % x == 0)));
            Outcome($"sc-unguarded-division-or-any-{length}", () => Show(a.Any(x => x > 100 || 100 / (x - 5) > 3)));
            Outcome($"sc-guarded-division-where-count-{length}", () => Show(a.Where(x => x != 0 && 24 / x > 3).Count()));

            // Checked arithmetic and a conversion on the right.
            var big = new[] { 1, int.MaxValue, 3, int.MaxValue - 1, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18 };
            var tail = new int[Math.Min(length, big.Length)];
            Array.Copy(big, tail, tail.Length);
            Outcome($"sc-checked-right-and-count-{length}", () => Show(tail.Count(x => x > 0 && checked(x + 1) > 4)));
            Outcome($"sc-checked-right-or-any-{length}", () => Show(tail.Any(x => x < 0 || checked(x * 2) > 100)));
            Outcome($"sc-conversion-right-and-all-{length}", () => Show(tail.All(x => x > 0 && (long)x * 3 > 2)));
            Outcome($"sc-conversion-right-or-first-{length}", () => Show(tail.FirstOrDefault(x => x == 7 || (short)x > 3)));
        }
    }
}
