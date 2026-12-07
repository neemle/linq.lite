using System;
using System.Collections.Generic;
using System.Linq;

// The capture-timing fixture of the lambda inlining (LINQ-97, batch 24). Each row reads or changes a variable of the enclosing method in a way the BCL observes at each call of a lambda, so a rewrite that
// copied the variable into the generated helper (instead of keeping the delegate) prints something else. Verify.cs builds this program with the real host (Baseline and Soft must print the same lines)
// and with hosts in which one exactness rule of LambdaInliner is removed (each of them must print something else: a planted mutant of the capture rules).
internal struct Counter { public int N; public int Next() => ++N; }

internal static class Program
{
    static void Main()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        // A variable another lambda writes while the query runs.
        int bias = 1; Func<int> bump = () => ++bias;
        Console.WriteLine("other-lambda:" + string.Join(",", a.Select(x => x + bias + bump()).ToArray()) + " bias=" + bias);
        // A mutable struct: the lambda's call changes the struct the method sees afterwards.
        var counter = new Counter();
        Console.WriteLine("struct:" + string.Join(",", a.Select(x => x + counter.Next()).ToArray()) + " n=" + counter.N);
        // A variable the lambda itself writes.
        int calls = 0;
        Console.WriteLine("self:" + string.Join(",", a.Where(x => { calls++; return x > 1; }).ToArray()) + " calls=" + calls);
        // A variable the lambda writes through a compound assignment (a running total).
        int total = 0;
        Console.WriteLine("running:" + string.Join(",", a.Select(x => { total += x; return total; }).ToArray()) + " total=" + total);
        // Controls: variables nobody writes while the query runs are copied exactly; a straight-line write before the call is seen.
        int k = 3; k += 1;
        Console.WriteLine("plain:" + a.Count(x => x > k) + ":" + string.Join(",", a.Where(x => x > k).Select(x => x * k).ToArray()));
        var snapshot = new List<int>();
        for (var i = 0; i < 3; i++) snapshot.Add(a.Count(x => x > i));
        Console.WriteLine("loop:" + string.Join(",", snapshot));
    }
}
