using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

// The capture-timing fixture of the lambda inlining (LINQ-97, batch 24). Each row reads or changes a variable of the enclosing method in a way the BCL observes at each call of a lambda, so a rewrite that
// copied the variable into the generated helper (instead of keeping the delegate) prints something else. Verify.cs builds this program with the real host (Baseline and Soft must print the same lines)
// and with hosts in which one exactness rule of LambdaInliner is removed (each of them must print something else, or report something else in the `lambdas` field of the row, which a trailing row marker comment
// names: a planted mutant of the capture rules; the witnesses of each mutant are listed in Verify.cs).
internal struct Counter { public int N; public int Next() => ++N; }

internal static class Support
{
    internal static string Inspect(int value, [CallerArgumentExpression("value")] string expression = "") => expression;
    internal static IEqualityComparer<bool>? Refresh(ref bool permitted) { permitted = false; return null; }
    internal static ref int Writable(in int value) => ref Unsafe.AsRef(in value);
    internal static void Bump(this ref int value) => value++;
    [Obsolete("old")] internal static bool Legacy(int value) => value > 0;
}

internal sealed class Gate(int limit)
{
    private IEnumerable<int> Gen() { for (var i = 0; i < 6; i++) { limit++; yield return i * 2; } }
    internal int Count() => Gen().Count(x => x > limit * 2); // row:primary
}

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
        Console.WriteLine("plain:" + a.Count(x => x > k) + ":" + string.Join(",", a.Where(x => x > k).Select(x => x * k).ToArray())); // row:plain
        // A variable that two sites of one member read, each inside a lambda of its own: the call of a rewritten site passes it by value, which is no write, so both sites inline it (whichever the host plans first). A write by the lambda of one site is still seen by the other.
        int shared = 4;
        Func<string> readA = () => string.Join(",", a.Select(x => x + shared).ToArray()); Console.WriteLine("earlier-read:" + readA()); // row:earlier-read-a
        Func<string> readB = () => string.Join(",", a.Where(x => x > shared).Select(x => x * 2).ToArray()); Console.WriteLine("earlier-read:" + readB()); // row:earlier-read-b
        int written = 0;
        Func<string> writeA = () => string.Join(",", a.Select(x => x + written).ToArray()); Console.WriteLine("earlier-write:" + writeA()); // row:earlier-write-a
        Func<string> writeB = () => string.Join(",", a.Select(x => { written++; return x * written; }).ToArray()); Console.WriteLine("earlier-write:" + writeB() + " written=" + written); // row:earlier-write-b
        var snapshot = new List<int>();
        for (var i = 0; i < 3; i++) snapshot.Add(a.Count(x => x > i));
        Console.WriteLine("loop:" + string.Join(",", snapshot));
        // A constant keeps its type: the double division and the byte overload are not those of a bare literal.
        const double scale = 2;
        Console.WriteLine("const:" + string.Join(",", a.Select(x => x / scale).ToArray())); // row:const
        // A variable that a later argument of the same call writes is read after every argument was evaluated.
        Console.WriteLine("later:" + Later(a));
        // A call that leaves out an argument the compiler fills in from the call site.
        int bias2 = 2; Console.WriteLine("caller:" + string.Join(",", a.Select(x => Support.Inspect(x + bias2)).ToArray())); // row:caller
        // A parameter of a primary constructor that another member writes.
        Console.WriteLine("primary:" + new Gate(0).Count());
        // Storage that another lambda reaches through an in alias, an implicit in argument or a ref extension receiver.
        Console.WriteLine("in-alias:" + InAlias(a));
        Console.WriteLine("in-implicit:" + InImplicit(a));
        Console.WriteLine("ref-ext:" + RefReceiver(a));
        // A private helper is not reachable from the generated class: the delegate stays (a helper that binds it fails to compile, which the report would show as retried).
        Console.WriteLine("private:" + a.Count(x => Hidden(x))); // row:private
        // A lambda under a warning suppression, or in an obsolete member, keeps the delegate.
#pragma warning disable CS0618
        Console.WriteLine("pragma:" + a.Count(x => Support.Legacy(x))); // row:pragma
        Console.WriteLine("obsolete:" + ObsoleteContext(a));
#pragma warning restore CS0618
    }

    static bool Hidden(int x) => x > 2;
    static string Later(int[] r) { bool permitted = true; var d = r.GroupBy(x => permitted, (key, group) => key, Support.Refresh(ref permitted)).ToArray()[0]; return d ? "allow" : "deny"; } // row:later
    static string InAlias(int[] r) { int cutoff = 0; Func<int> update = () => { Unsafe.AsRef(in cutoff) = 2; return 0; }; int count = r.Count(x => x + update() > cutoff); return count + "/" + cutoff; } // row:in-alias
    static string InImplicit(int[] r) { int cutoff = 0; Func<int> update = () => { Support.Writable(cutoff) = 2; return 0; }; int count = r.Count(x => x + update() > cutoff); return count + "/" + cutoff; } // row:in-implicit
    static string RefReceiver(int[] r) { int cutoff = 0; Func<int> update = () => { cutoff.Bump(); cutoff.Bump(); return 0; }; int count = r.Count(x => x + update() > cutoff); return count + "/" + cutoff; } // row:ref-ext
    [Obsolete("old")] static int ObsoleteContext(int[] r) => r.Count(x => Support.Legacy(x)); // row:obsolete
}
