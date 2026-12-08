#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 17: Cast and OfType to a value type over a source whose static type is a non-generic collection. Both return the source itself when it already is an IEnumerable<T> at run time (Cast always, OfType for a
// type that cannot be null), and the operators after them work on that object; otherwise they are iterators over the non-generic enumerator (Cast.cs, OfType.cs). The same call site sees both kinds of source.
// Baseline against Soft is the only claim.
internal sealed class NonGenericA17 : IEnumerable
{
    private readonly object?[] items;
    internal NonGenericA17(params object?[] items) { this.items = items; }
    public IEnumerator GetEnumerator() { FamilyLog.Log.Add("get"); return new WalkerA17(items); }
    private sealed class WalkerA17 : IEnumerator, IDisposable
    {
        private readonly object?[] items; private int index = -1;
        internal WalkerA17(object?[] items) { this.items = items; }
        public bool MoveNext() { FamilyLog.Log.Add("next"); return ++index < items.Length; }
        public object? Current => items[index];
        public void Reset() { index = -1; }
        public void Dispose() { FamilyLog.Log.Add("dispose"); }
    }
}

internal static partial class Program
{
    [CorpusEntry] static void BatchA17()
    {
        IEnumerable arrayList = new ArrayList { 1, 2, 3, 4 };
        IEnumerable typedList = new List<int> { 5, 6, 7, 8 };
        IEnumerable typedArray = new[] { 9, 10, 11 };
        IEnumerable typedWhere = new[] { 1, 2, 3, 4, 5 }.Where(x => x > 2);
        IEnumerable mixed = new ArrayList { 1, "x", 2, null, 3.5 };
        IEnumerable bad = new ArrayList { 1, "x" };
        var traced = new NonGenericA17(1, 2, 3, 4);
        IEnumerable? none = null;
        var concrete = new ArrayList { 1, 2, 3 };
        Outcome("bA17-cast-where-arraylist", () => Show(arrayList.Cast<int>().Where(x => x > 1).ToArray()));
        Outcome("bA17-cast-where-list", () => Show(typedList.Cast<int>().Where(x => x > 5).ToArray()));
        Outcome("bA17-cast-where-array", () => Show(typedArray.Cast<int>().Where(x => x > 9).ToList()));
        Outcome("bA17-cast-where-iterator", () => Show(typedWhere.Cast<int>().Where(x => x > 3).ToArray()));
        Outcome("bA17-cast-select-arraylist", () => Show(arrayList.Cast<int>().Select(x => x * 2).ToList()));
        Outcome("bA17-cast-select-list", () => Show(typedList.Cast<int>().Select(x => x * 2).ToArray()));
        Outcome("bA17-cast-sum", () => Show(arrayList.Cast<int>().Sum()));
        Outcome("bA17-cast-sum-typed", () => Show(typedList.Cast<int>().Sum()));
        Outcome("bA17-cast-max", () => Show(arrayList.Cast<int>().Max()));
        Outcome("bA17-cast-aggregate", () => Show(arrayList.Cast<int>().Aggregate(0, (a, b) => a * 10 + b)));
        Outcome("bA17-cast-aggregate-typed", () => Show(typedArray.Cast<int>().Aggregate(0, (a, b) => a * 10 + b)));
        Outcome("bA17-cast-first-pred", () => Show(arrayList.Cast<int>().First(x => x > 2)));
        Outcome("bA17-cast-any-pred", () => Show(typedList.Cast<int>().Any(x => x > 7)));
        Outcome("bA17-cast-all", () => Show(arrayList.Cast<int>().All(x => x > 0)));
        Outcome("bA17-cast-count-pred", () => Show(typedWhere.Cast<int>().Count(x => x != 4)));
        Outcome("bA17-cast-skip-take", () => Show(arrayList.Cast<int>().Where(x => true).Skip(1).Take(2).ToArray()));
        Outcome("bA17-cast-invalid", () => Show(bad.Cast<int>().Where(x => true).ToArray()));
        Outcome("bA17-cast-invalid-late", () => Show(bad.Cast<int>().Select(x => x).Take(1).ToArray()));
        Outcome("bA17-cast-null-element", () => Show(new ArrayList { 1, null }.Cast<int>().Where(x => true).ToArray()));
        Outcome("bA17-cast-null-source", () => Show(none!.Cast<int>().Where(x => true).ToArray()));
        Outcome("bA17-cast-concrete", () => Show(concrete.Cast<int>().Where(x => x > 1).ToArray()));
        Outcome("bA17-cast-string", () => Show(new ArrayList { "a", "b" }.Cast<string>().Where(x => x != "a").ToArray()));
        Outcome("bA17-oftype-int-where", () => Show(mixed.OfType<int>().Where(x => x > 0).ToArray()));
        Outcome("bA17-oftype-int-select", () => Show(mixed.OfType<int>().Select(x => x + 1).ToList()));
        Outcome("bA17-oftype-int-typed-list", () => Show(typedList.OfType<int>().Where(x => x > 5).ToArray()));
        Outcome("bA17-oftype-int-typed-array", () => Show(typedArray.OfType<int>().Select(x => x * 2).ToArray()));
        Outcome("bA17-oftype-int-sum", () => Show(mixed.OfType<int>().Sum()));
        Outcome("bA17-oftype-int-count", () => Show(mixed.OfType<int>().Count()));
        Outcome("bA17-oftype-int-count-typed", () => Show(typedList.OfType<int>().Count()));
        Outcome("bA17-oftype-int-first", () => Show(mixed.OfType<int>().First()));
        Outcome("bA17-oftype-int-toarray", () => Show(mixed.OfType<int>().ToArray()));
        Outcome("bA17-oftype-double", () => Show(mixed.OfType<double>().Where(x => true).ToArray()));
        Outcome("bA17-oftype-int-none", () => Show(new ArrayList { "a" }.OfType<int>().Where(x => true).ToArray()));
        Outcome("bA17-oftype-int-null-source", () => Show(none!.OfType<int>().Where(x => true).ToArray()));
        Outcome("bA17-cast-traced", () => Show(traced.Cast<int>().Where(x => x > 1).ToArray())); Value("bA17-cast-traced-log", TakeLog());
        Outcome("bA17-cast-traced-take", () => Show(traced.Cast<int>().Select(x => x).Take(2).ToArray())); Value("bA17-cast-traced-take-log", TakeLog());
        Outcome("bA17-oftype-traced", () => Show(traced.OfType<int>().Where(x => x > 1).ToList())); Value("bA17-oftype-traced-log", TakeLog());
        Outcome("bA17-oftype-traced-sum", () => Show(traced.OfType<int>().Select(x => x * 2).Sum())); Value("bA17-oftype-traced-sum-log", TakeLog());
        Outcome("bA17-cast-deferred", () => { var q = arrayList.Cast<int>().Where(x => x > 2); FamilyLog.Log.Add("created"); var r = Show(q.ToArray()); return r + "|" + TakeLog(); });
    }
}
