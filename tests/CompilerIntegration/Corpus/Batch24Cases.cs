#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Batch 24 (lambda bodies inlined into the generated helpers): the lambdas below are the shapes the rewriter moves into a local function of the helper (expression bodies and simple blocks over their
// parameters, literals, operators, accessible static members, and variables of the enclosing method that no lambda or local function writes), and the shapes it must keep as delegates (a captured
// variable written by a lambda or a local function, a captured mutable struct, members of the enclosing class, private helpers). Every row prints the result and the trace of the traced lambdas, so
// Baseline and Soft must agree on values, call order, call counts, exceptions and the state captured variables are left in.
internal static class Probe24
{
    internal static int Counter;
    internal static int Tick() => ++Counter;
    internal static int Sq(int x) => x * x;
    internal static int Trace(string tag, int value) { FamilyLog.Log.Add(tag + value); return value; }
    internal static bool TraceIf(string tag, int value, bool result) { FamilyLog.Log.Add(tag + value); return result; }
    internal const int Limit = 3;
    internal static readonly int[] Table = { 10, 20, 30, 40, 50, 60, 70 };
}

internal sealed class Box24 { public int Offset; public string Name = "box"; }

internal struct Counter24 { public int N; public int Next() => ++N; }

internal readonly struct Pair24 { public readonly int A; public readonly int B; public Pair24(int a, int b) { A = a; B = b; } }

internal static partial class Program
{
    static int Count24(int[] source, int limit)
    {
        limit += 1;
        return source.Count(x => x > limit);
    }

    static int Mutated24(int[] source, int limit)
    {
        int Raise() { limit++; return limit; }
        return source.Select(x => x + limit + Raise()).Sum();
    }

    static void Batch24()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        int[] b = { 1, 4, 7, 2, 4 };
        int[] n = { 5, -3, int.MaxValue, 0, 7, -3 };
        string?[] s = { "b", null, "a", "bb", null };
        var items = new[] { new Item("p", 3, 200), new Item("q", 1, 5), new Item("r", 3, 7), new Item("s", 0, 200) };
        // Captured variables nobody writes while the query runs: inlined, by value.
        int limit = 3; string word = "b"; var box = new Box24 { Offset = 2 };
        Outcome("b24-capture-int", () => Show(a.Where(x => x > limit).ToArray())); // lambdas:inlined
        Outcome("b24-capture-count", () => Show(a.Count(x => x > limit))); // lambdas:inlined
        Outcome("b24-capture-string", () => Show(s.Where(x => x != null && x.StartsWith(word, StringComparison.Ordinal)).ToArray()));
        Outcome("b24-capture-reference", () => Show(a.Select(x => x + box.Offset).ToArray()));
        Outcome("b24-capture-two", () => Show(a.Select(x => x * limit + box.Offset).Sum()));
        // A straight-line write of the enclosing method between two queries: each query sees the value of its own call.
        int moving = 1;
        Outcome("b24-moving-first", () => Show(a.Count(x => x > moving)));
        moving = 4;
        Outcome("b24-moving-second", () => Show(a.Count(x => x > moving)));
        for (var i = 0; i < 3; i++) Value("b24-loop-" + i, a.Count(x => x > i));
        Value("b24-parameter-written-first", Count24(a, 2));
        Value("b24-mutated-by-local-function", Mutated24(a, 1));
        // A variable another lambda writes while the query runs: the BCL reads it at each call, so the delegate stays.
        int bias = 1; Func<int> bump = () => ++bias;
        Outcome("b24-written-by-other-lambda", () => Show(a.Select(x => x + bias + bump()).ToArray())); Value("b24-bias-after", bias); // lambdas:delegate
        int calls = 0;
        Outcome("b24-written-by-itself", () => Show(a.Where(x => { calls++; return x > 1; }).ToArray())); Value("b24-calls-after", calls); // lambdas:delegate
        int total = 0;
        Outcome("b24-compound-assignment", () => Show(a.Select(x => { total += x; return total; }).ToArray())); Value("b24-total-after", total); // lambdas:delegate
        var counter = new Counter24();
        Outcome("b24-mutable-struct", () => Show(a.Select(x => x + counter.Next()).ToArray())); Value("b24-struct-after", counter.N); // lambdas:delegate
        var pair = new Pair24(2, 5);
        Outcome("b24-readonly-struct", () => Show(a.Select(x => x * pair.A + pair.B).ToArray()));
        // Static members read and called inside the lambda, with their effects in order.
        Probe24.Counter = 0;
        Outcome("b24-static-tick", () => Show(a.Select(x => x + Probe24.Tick()).ToArray())); Value("b24-static-counter", Probe24.Counter);
        Outcome("b24-static-read-after-tick", () => Show(a.Select(x => Probe24.Counter * 100 + Probe24.Tick()).ToArray()));
        Outcome("b24-static-const-and-table", () => Show(a.Select(x => Probe24.Table[x % Probe24.Table.Length] + Probe24.Limit).ToArray()));
        Outcome("b24-static-sq", () => Show(a.Select(x => Probe24.Sq(x)).Sum())); // lambdas:inlined
        Outcome("b24-math", () => Show(n.Where(x => x != int.MaxValue).Select(x => Math.Abs(x) + Math.Max(x, 2)).ToArray()));
        // Order, count and exceptions of the calls.
        Outcome("b24-trace-where-select", () => Show(a.Where(x => Probe24.Trace("w", x) > 1).Select(x => Probe24.Trace("s", x * 2)).ToArray())); Value("b24-trace-where-select-log", TakeLog());
        Outcome("b24-trace-count", () => Show(a.Count(x => Probe24.TraceIf("c", x, x > 2)))); Value("b24-trace-count-log", TakeLog());
        Outcome("b24-trace-any", () => Show(a.Any(x => Probe24.TraceIf("a", x, x > 2)))); Value("b24-trace-any-log", TakeLog());
        Outcome("b24-trace-first", () => Show(a.First(x => Probe24.TraceIf("f", x, x > 2)))); Value("b24-trace-first-log", TakeLog());
        Outcome("b24-trace-orderby", () => Show(a.OrderBy(x => Probe24.Trace("k", x % 3)).ToArray())); Value("b24-trace-orderby-log", TakeLog());
        Outcome("b24-trace-sum", () => Show(a.Sum(x => Probe24.Trace("m", x)))); Value("b24-trace-sum-log", TakeLog());
        Outcome("b24-trace-join", () => Show(a.Join(b, x => Probe24.Trace("o", x % 3), y => Probe24.Trace("i", y % 3), (x, y) => Probe24.Trace("r", x * 10 + y)).ToArray())); Value("b24-trace-join-log", TakeLog());
        Outcome("b24-trace-groupby-count", () => Show(a.GroupBy(x => Probe24.Trace("g", x % 2)).Count())); Value("b24-trace-groupby-count-log", TakeLog());
        Outcome("b24-trace-todictionary", () => Show(a.Distinct().ToDictionary(x => Probe24.Trace("dk", x), x => Probe24.Trace("dv", x * 2)).Count)); Value("b24-trace-todictionary-log", TakeLog());
        Outcome("b24-throws-mid-way", () => Show(a.Select(x => Probe24.Trace("t", 12 / (x - 3))).ToArray())); Value("b24-throws-mid-way-log", TakeLog());
        Outcome("b24-throws-in-predicate", () => Show(a.Count(x => 12 / (x - 4) > 0))); Value("b24-throws-in-predicate-log", TakeLog());
        Outcome("b24-throws-explicit", () => Show(a.Where(x => x < 3 ? true : throw new InvalidOperationException("big " + x)).ToArray()));
        Outcome("b24-overflow-wraps", () => Show(n.Select(x => x + 1).ToArray()));
        Outcome("b24-index-lambda", () => Show(a.Where((x, i) => x > i).Select((x, i) => x * 10 + i).ToArray()));
        // Bodies: conditionals, null tests, blocks with locals, string and member reads.
        Outcome("b24-conditional", () => Show(a.Select(x => x > 2 ? x * 2 : -x).ToArray()));
        Outcome("b24-null-tests", () => Show(s.Where(x => x is not null).Select(x => x!.Length).Sum()));
        Outcome("b24-coalesce", () => Show(s.Select(x => x ?? "none").ToArray()));
        Outcome("b24-block-locals", () => Show(a.Select(x => { var y = x * 2; if (y > 5) return y; y = -y; return y; }).ToArray()));
        Outcome("b24-members", () => Show(items.Where(x => x.Group == 3).Select(x => x.Name + x.Value).ToArray()));
        Outcome("b24-new-object", () => Show(a.Select(x => new Item("n", x, x * 2).Value).Sum()));
        Outcome("b24-bool-ops", () => Show(a.Count(x => x > 1 && x < 10 || x == 14)));
        // Keys of ordering, join, grouping, set operators and dictionaries, with a captured modulus.
        int mod = 3;
        Outcome("b24-orderby-captured", () => Show(a.OrderBy(x => x % mod).ToArray()));
        Outcome("b24-orderbydesc-members", () => Show(items.OrderByDescending(x => x.Value).Select(x => x.Name).ToArray()));
        Outcome("b24-join-captured", () => Show(a.Join(b, x => x % mod, y => y % mod, (x, y) => x * 10 + y).ToArray()));
        Outcome("b24-groupby-captured", () => Show(a.GroupBy(x => x % mod).Count()));
        Outcome("b24-distinctby-captured", () => Show(a.DistinctBy(x => x % mod).ToArray()));
        Outcome("b24-todictionary-captured", () => Show(a.Distinct().ToDictionary(x => x, x => x * mod).Count));
        Outcome("b24-aggregate", () => Show(a.Aggregate(0L, (acc, x) => acc * 3 + x)));
        Outcome("b24-minby-maxby", () => Show(items.MinBy(x => x.Value)!.Name + items.MaxBy(x => x.Value)!.Name));
        // A query inside a lambda reads the parameter of that lambda.
        Func<int, int> countAbove = lim => a.Count(x => x > lim);
        Outcome("b24-nested-lambda-parameter", () => Show(countAbove(2) * 10 + countAbove(4)));
    }
}
