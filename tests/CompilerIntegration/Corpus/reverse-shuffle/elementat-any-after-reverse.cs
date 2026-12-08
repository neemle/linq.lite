#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 28: ElementAt, ElementAtOrDefault and Any after Reverse of an array or a List<T> (ReverseIterator.TryGetElementAt reads the count and the item at count - index - 1; GetCount(true) is the count), and Cast and OfType
// over a source that is a sequence of something else (a List<object>, an IEnumerable<object>, an int array): the non-generic enumerator unless the run-time object is also an IEnumerable<T>, which a subclass or a user collection can be.
// Baseline against Soft is the only claim.
internal sealed class ObjectsAndStringsA28 : List<object>, IEnumerable<string>
{
    public ObjectsAndStringsA28(params object[] items) : base(items) { }
    IEnumerator<string> IEnumerable<string>.GetEnumerator() { FamilyLog.Log.Add("typed"); foreach (var o in this) yield return "s:" + o; }
}

internal static partial class Program
{
    static string CallsA28(Func<object?> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is ArgumentOutOfRangeException ? "ArgumentOutOfRangeException" : e is ArgumentNullException ? "ArgumentNullException" : e is InvalidCastException ? "InvalidCastException" : "Exception") + "|" + TakeLog(); }
    }
    static string Join28<T>(IEnumerable<T> items) => string.Join(",", items.Select(i => i?.ToString()));
    static string TagA28(object? x) { FamilyLog.Log.Add("t" + x); return "<" + x + ">"; }

    [CorpusEntry] static void BatchA28()
    {
        int[] a = { 3, 1, 2, 4 };
        int[] none = Array.Empty<int>();
        var la = new List<int>(a);
        Value("bA28-reverse-elementat-array", CallsA28(() => Enumerable.Reverse(a).ElementAt(1)));
        Value("bA28-reverse-elementat-first", CallsA28(() => Enumerable.Reverse(a).ElementAt(0)));
        Value("bA28-reverse-elementat-last", CallsA28(() => Enumerable.Reverse(a).ElementAt(3)));
        Value("bA28-reverse-elementat-out", CallsA28(() => Enumerable.Reverse(a).ElementAt(4)));
        Value("bA28-reverse-elementat-negative", CallsA28(() => Enumerable.Reverse(a).ElementAt(-1)));
        Value("bA28-reverse-elementat-list", CallsA28(() => Enumerable.Reverse(la).ElementAt(2)));
        Value("bA28-reverse-elementat-empty", CallsA28(() => Enumerable.Reverse(none).ElementAt(0)));
        Value("bA28-reverse-elementatordefault-out", CallsA28(() => Enumerable.Reverse(la).ElementAtOrDefault(9)));
        Value("bA28-reverse-elementatordefault-negative", CallsA28(() => Enumerable.Reverse(a).ElementAtOrDefault(-3)));
        Value("bA28-reverse-elementat-null", CallsA28(() => Enumerable.Reverse((int[])null!).ElementAt(0)));
        Value("bA28-reverse-any", CallsA28(() => Enumerable.Reverse(a).Any()));
        Value("bA28-reverse-any-empty", CallsA28(() => Enumerable.Reverse(none).Any()));
        Value("bA28-reverse-any-list", CallsA28(() => Enumerable.Reverse(la).Any()));
        Value("bA28-reverse-any-null", CallsA28(() => Enumerable.Reverse((List<int>)null!).Any()));
        var objs = new List<object> { 1, "x", 2, "yy" };
        IEnumerable<object> ie = objs;
        object[] oa = { 1, "x", 2 };
        var both = new ObjectsAndStringsA28(7, "q");
        IEnumerable<object> bothView = both;
        Value("bA28-cast-int-array-object", CallsA28(() => Join28(a.Cast<object>().Select(x => TagA28(x)).ToArray())));
        Value("bA28-cast-int-array-long", CallsA28(() => Join28(a.Cast<long>().Select(x => x * 2).ToList())));
        Value("bA28-cast-objects-string-fails", CallsA28(() => Join28(objs.Cast<string>().Select(x => x).ToArray())));
        Value("bA28-cast-objects-int-fails", CallsA28(() => Join28(objs.Cast<int>().Where(x => x > 0).ToArray())));
        Value("bA28-cast-ie-int", CallsA28(() => ie.Where(x => x is int).Cast<int>().Sum()));
        Value("bA28-cast-ie-string-first", CallsA28(() => bothView.Cast<string>().Select(x => TagA28(x)).First()));
        Value("bA28-cast-subclass-typed", CallsA28(() => Join28(both.Cast<string>().Select(x => TagA28(x)).ToArray())));
        Value("bA28-cast-empty", CallsA28(() => Join28(new List<object>().Cast<int>().Select(x => x + 1).ToArray())));
        Value("bA28-cast-null", CallsA28(() => Join28(((List<object>)null!).Cast<int>().Select(x => x + 1).ToArray())));
        Value("bA28-oftype-string-list", CallsA28(() => Join28(objs.OfType<string>().Select(x => TagA28(x)).ToArray())));
        Value("bA28-oftype-int-list", CallsA28(() => Join28(objs.OfType<int>().Select(x => x * 2).ToArray())));
        Value("bA28-oftype-string-ie-count", CallsA28(() => ie.OfType<string>().Count()));
        Value("bA28-oftype-string-first", CallsA28(() => objs.OfType<string>().First()));
        Value("bA28-oftype-string-last", CallsA28(() => objs.OfType<string>().Last()));
        Value("bA28-oftype-string-subclass", CallsA28(() => Join28(both.OfType<string>().Select(x => x).ToArray())));
        Value("bA28-oftype-int-subclass", CallsA28(() => Join28(both.OfType<int>().Select(x => x + 1).ToArray())));
        Value("bA28-oftype-int-array-int", CallsA28(() => Join28(a.OfType<int>().Select(x => x + 1).ToArray())));
        Value("bA28-oftype-string-objects-array", CallsA28(() => Join28(oa.OfType<string>().Select(x => x + "!").ToArray())));
    }
}
