#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 7: OfType over sources whose static type is a non-generic collection (OfType.cs, v10.0.0: for a reference type it is always OfTypeIterator, which takes the non-generic enumerator,
// skips what is not a TResult and disposes the enumerator when it is IDisposable). Baseline against Soft is the only claim.
internal sealed class NonGenericA7 : IEnumerable
{
    private readonly object?[] items;
    internal NonGenericA7(params object?[] items) { this.items = items; }
    public IEnumerator GetEnumerator() { FamilyLog.Log.Add("get"); return new WalkerA7(items); }
    private sealed class WalkerA7 : IEnumerator, IDisposable
    {
        private readonly object?[] items; private int index = -1;
        internal WalkerA7(object?[] items) { this.items = items; }
        public bool MoveNext() { FamilyLog.Log.Add("next"); return ++index < items.Length; }
        public object? Current => items[index];
        public void Reset() { index = -1; }
        public void Dispose() { FamilyLog.Log.Add("dispose"); }
    }
}

internal static partial class Program
{
    [CorpusEntry] static void BatchA7()
    {
        var al = new ArrayList { "x", 1, "yy", null, 2.5, "zzz", 7 };
        IEnumerable boxed = new ArrayList { "b", 2, "a" };
        var traced = new NonGenericA7("p", 1, "q", null, "r");
        IEnumerable? none = null;
        Outcome("bA7-toarray", () => Show(al.OfType<string>().ToArray()));
        Outcome("bA7-tolist", () => Show(boxed.OfType<string>().ToList()));
        Outcome("bA7-count", () => Show(al.OfType<string>().Count()));
        Outcome("bA7-any", () => Show(al.OfType<string>().Any()));
        Outcome("bA7-any-none", () => Show(al.OfType<Uri>().Any()));
        Outcome("bA7-first", () => Show(al.OfType<string>().First()));
        Outcome("bA7-last", () => Show(al.OfType<string>().Last()));
        Outcome("bA7-first-none", () => Show(al.OfType<Uri>().First()));
        Outcome("bA7-firstordefault-none", () => Show(al.OfType<Uri>().FirstOrDefault() == null));
        Outcome("bA7-elementat", () => Show(al.OfType<string>().ElementAt(1)));
        Outcome("bA7-elementat-out", () => Show(al.OfType<string>().ElementAt(9)));
        Outcome("bA7-object-skips-null", () => Show(al.OfType<object>().Count()));
        Outcome("bA7-where", () => Show(al.OfType<string>().Where(s => s.Length > 1).ToArray()));
        Outcome("bA7-select", () => Show(al.OfType<string>().Select(s => s.Length).ToArray()));
        Outcome("bA7-select-list", () => Show(boxed.OfType<string>().Select(s => s + "!").ToList()));
        Outcome("bA7-skip-take", () => Show(al.OfType<string>().Skip(1).Take(1).ToArray()));
        Outcome("bA7-take", () => Show(al.OfType<string>().Take(2).ToList()));
        Outcome("bA7-sum", () => Show(al.OfType<string>().Sum(s => s.Length)));
        Outcome("bA7-contains", () => Show(al.OfType<string>().Contains("yy")));
        Outcome("bA7-null-source", () => Show(none!.OfType<string>().ToArray()));
        Outcome("bA7-null-list", () => Show(((ArrayList)null!).OfType<string>().Count()));
        Outcome("bA7-traced-toarray", () => Show(traced.OfType<string>().ToArray())); Value("bA7-traced-toarray-log", TakeLog());
        Outcome("bA7-traced-first", () => Show(traced.OfType<string>().First())); Value("bA7-traced-first-log", TakeLog());
        Outcome("bA7-traced-any", () => Show(traced.OfType<int>().Any())); Value("bA7-traced-any-log", TakeLog());
        Outcome("bA7-traced-take", () => Show(traced.OfType<string>().Take(2).ToArray())); Value("bA7-traced-take-log", TakeLog());
        Outcome("bA7-traced-count", () => Show(traced.OfType<string>().Count())); Value("bA7-traced-count-log", TakeLog());
        Outcome("bA7-traced-throws", () => Show(traced.OfType<string>().Select(s => 1 / (s.Length - 1)).ToArray())); Value("bA7-traced-throws-log", TakeLog());
        Outcome("bA7-deferred", () => { var q = traced.OfType<string>().Select(s => s + "?"); FamilyLog.Log.Add("created"); return Show(q.ToArray()); }); Value("bA7-deferred-log", TakeLog());
        // Value types and Cast keep the BCL: the runtime type of the source decides (it may already be an IEnumerable<T>).
        Outcome("bA7-int", () => Show(al.OfType<int>().ToArray()));
        Outcome("bA7-cast", () => Show(boxed.Cast<object>().Count()));
        Outcome("bA7-cast-invalid", () => Show(al.Cast<string>().ToArray()));
    }
}
