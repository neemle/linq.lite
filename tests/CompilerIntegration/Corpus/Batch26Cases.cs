#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

// Batch 26 (section 803 round 9 of the lambda inlining): the shapes the review reproduced as silent miscompiles, each with the plain System.Linq result as the oracle (Baseline against Soft), and the
// shape that must still be inlined next to it. A trailing lambdas marker comment (the word lambdas, a colon, then inlined or delegate) states what the report field `lambdas` of the site must say (inlined: every lambda of the site moved into the helper,
// delegate: every lambda kept as a delegate); the corpus gate fails when the report says something else, so a lost inlining, or an inlining that should not happen, cannot hide behind equal output.
internal static class Probe26
{
    internal static string Overload(byte value) => "byte" + value;
    internal static string Overload(int value) => "int" + value;
    internal static string Inspect(int value, [CallerArgumentExpression("value")] string expression = "") => expression;
    internal static string Origin(int value, [CallerMemberName] string member = "", [CallerLineNumber] int line = 0) => member + ":" + line + ":" + value;
    internal static string OriginExplicit(int value, string member, int line) => member + ":" + line + ":" + value;
    internal static IEqualityComparer<bool>? Refresh(ref bool permitted) { FamilyLog.Log.Add("refresh"); permitted = false; return null; }
    internal static int[] Fresh(ref int value) { FamilyLog.Log.Add("fresh"); value = 2; return new[] { 1, 2, 3 }; }
    internal static ref int Writable(in int value) => ref Unsafe.AsRef(in value);
    internal static void Bump(this ref int value) => value++;
    [Obsolete("use something else")] internal static bool Legacy(int value) => value > 0;
}

internal sealed class Counter26(int limit)
{
    private IEnumerable<int> Gen() { for (var i = 0; i < 6; i++) { limit++; yield return i * 2; } }
    internal int Count() => Gen().Count(x => x > limit * 2); // lambdas:delegate
    internal string List() => string.Join(",", Gen().Where(x => x >= limit * 2).ToArray()); // lambdas:delegate
}

internal static partial class Program
{
    // A captured variable that a later argument of the same call writes: the BCL reads it when a lambda runs, after every argument was evaluated.
    static string Later26(int[] requests) { bool permitted = true; var decision = requests.GroupBy(x => permitted, (key, group) => key, Probe26.Refresh(ref permitted)).ToArray()[0]; return FamilyLog.Take() + ":" + (decision ? "allow" : "deny"); } // lambdas:inlined
    static string LaterJoin26(int[] outer) { int t = 1; var rows = outer.Join(Probe26.Fresh(ref t), x => x + t, y => y, (x, y) => x * 10 + y).ToArray(); return FamilyLog.Take() + ":" + Show(rows) + " t=" + t; } // lambdas:inlined

    // A variable another lambda writes through a reference the lambda of the query never sees: explicit in, implicit in, a ref extension receiver.
    static string InAlias26(int[] input) { int cutoff = 0; Func<int> update = () => { Unsafe.AsRef(in cutoff) = 2; return 0; }; int count = input.Count(x => x + update() > cutoff); return count + "/" + cutoff; } // lambdas:delegate
    static string InImplicit26(int[] input) { int cutoff = 0; Func<int> update = () => { Probe26.Writable(cutoff) = 2; return 0; }; int count = input.Count(x => x + update() > cutoff); return count + "/" + cutoff; } // lambdas:delegate
    static string RefReceiver26(int[] input) { int cutoff = 0; Func<int> update = () => { cutoff.Bump(); cutoff.Bump(); return 0; }; int count = input.Count(x => x + update() > cutoff); return count + "/" + cutoff; } // lambdas:delegate

    // The calls of an obsolete member inside an obsolete member do not warn; the generated helper is not obsolete.
    [Obsolete("old")] static int ObsoleteContext26(int[] values) => values.Count(x => Probe26.Legacy(x)); // lambdas:delegate

    static void Batch26()
    {
        int[] a = { 4, 1, 3, 1, 2, 4, 14 };
        // Constant locals keep their type and constant semantics (overload resolution, arithmetic promotion, constant folding): the delegate stays.
        const double Scale = 2; const long Big = 2; const decimal Dec = 2m; const byte Small = 5; const float Third = 0.1f; const double NotANumber = double.NaN; const char Letter = 'a'; const string Odd = "a\u0000b\n\""; const sbyte Minus = -1; const double Negative = -1;
        Outcome("b26-const-double", () => Show(a.Select(x => x / Scale).ToArray())); // lambdas:delegate
        Outcome("b26-const-long", () => Show(a.Select(x => x * Big * 1000000000).ToArray())); // lambdas:delegate
        Outcome("b26-const-decimal", () => Show(a.Select(x => x / Dec).ToArray())); // lambdas:delegate
        Outcome("b26-const-byte-overload", () => Show(a.Select(x => Probe26.Overload(Small)).ToArray())); // lambdas:delegate
        Outcome("b26-const-float", () => Show(a.Select(x => x * Third).ToArray())); // lambdas:delegate
        Outcome("b26-const-nan", () => Show(a.Select(x => x > NotANumber).ToArray())); // lambdas:delegate
        Outcome("b26-const-char", () => Show(a.Select(x => x + Letter).ToArray())); // lambdas:delegate
        Outcome("b26-const-string", () => Show(a.Select(x => Odd.Length + x).ToArray())); // lambdas:delegate
        Outcome("b26-const-sbyte", () => Show(a.Select(x => x * Minus).ToArray())); // lambdas:delegate
        Outcome("b26-const-negative-double", () => Show(a.Select(x => x - Negative).ToArray())); // lambdas:delegate
        // Controls: a variable nobody writes is inlined, also under keyword names.
        int limit = 3; int @in = 2; int bias = 2;
        Outcome("b26-control-capture", () => Show(a.Where(x => x > limit).ToArray())); // lambdas:inlined
        Outcome("b26-keyword-parameter", () => Show(a.Count(@event => @event > limit))); // lambdas:inlined
        Outcome("b26-keyword-capture", () => Show(a.Where(@class => @class > @in).Select(@namespace => @namespace * @in).ToArray())); // lambdas:inlined
        // The compiler supplies facts of the call site to a call that leaves out an optional argument: the facts of the helper would be wrong.
        Outcome("b26-caller-argument", () => Show(a.Select(x => Probe26.Inspect(x + bias)).ToArray())); // lambdas:delegate
        Outcome("b26-caller-member-line", () => Show(a.Select(x => Probe26.Origin(x)).ToArray())); // lambdas:delegate
        Outcome("b26-caller-explicit-arguments", () => Show(a.Select(x => Probe26.OriginExplicit(x, "m", 7)).ToArray())); // lambdas:inlined
        // Captures that a later argument writes.
        Value("b26-later-groupby", Later26(a));
        Value("b26-later-join", LaterJoin26(new[] { -1, 0, 1 }));
        // Captures another lambda writes through a reference.
        Value("b26-in-alias", InAlias26(new[] { 1 }));
        Value("b26-in-implicit", InImplicit26(new[] { 1 }));
        Value("b26-ref-receiver", RefReceiver26(new[] { 1 }));
        // Parameters of a primary constructor: every member of the type can write them.
        Value("b26-primary-count", new Counter26(0).Count());
        Value("b26-primary-list", new Counter26(0).List());
        // A lambda under a warning suppression or in an obsolete member keeps the delegate (the moved body would warn where the original did not).
#pragma warning disable CS0618
        Outcome("b26-obsolete-under-pragma", () => Show(a.Count(x => Probe26.Legacy(x)))); // lambdas:delegate
        Value("b26-obsolete-context", ObsoleteContext26(a));
#pragma warning restore CS0618
        Outcome("b26-after-pragma-restore", () => Show(a.Count(x => x > limit))); // lambdas:inlined
    }
}
