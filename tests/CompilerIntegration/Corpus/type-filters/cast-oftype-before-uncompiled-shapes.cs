#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Stream A, batch 33: Cast and OfType over a non-generic source before shapes whose chain over an IEnumerable<T> is not compiled (bare Sum, Min, Max, Average, Skip and Take over the object Cast hands back). Cast returns the source
// itself when it already is an IEnumerable<T> (OfType too, for a value type) and every operator after it runs on that object; otherwise it is an iterator over the non-generic enumerator. The query is compiled for the second case and
// the first one is the query itself over that object. Skip and Take after an OfType or Cast iterator are the base iterator's IEnumerable partition over it. Baseline against Soft is the only claim.
internal sealed class MixedA33 : IEnumerable
{
    private readonly object?[] items;
    internal MixedA33(params object?[] items) { this.items = items; }
    public IEnumerator GetEnumerator() { FamilyLog.Log.Add("get"); foreach (var item in items) { FamilyLog.Log.Add("next"); yield return item; } FamilyLog.Log.Add("end"); }
}

internal static partial class Program
{
    static string CallsA33(Func<object?> action)
    {
        try { var value = action(); return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) + "|" + TakeLog(); }
        catch (Exception e) { return (e is InvalidOperationException ? "InvalidOperationException" : e is InvalidCastException ? "InvalidCastException" : e is ArgumentNullException ? "ArgumentNullException" : "Exception") + "|" + TakeLog(); }
    }
    static string Join33<T>(IEnumerable<T> items) => string.Join(",", items.Select(i => i?.ToString()));

    [CorpusEntry] static void BatchA33()
    {
        var ints = new MixedA33(3, 1, 2, 4, 5);
        var mixed = new MixedA33(3, "x", 2, "yy", 5);
        var arrayList = new ArrayList { 3, 1, 2, 4 };
        IEnumerable typedInts = new List<int> { 3, 1, 2, 4 };
        IEnumerable typedArray = new[] { 7, 8, 9 };
        IEnumerable typedStrings = new List<string> { "a", "bb", "ccc" };
        Value("bA33-sum-nongeneric", CallsA33(() => ints.Cast<int>().Sum()));
        Value("bA33-sum-typed", CallsA33(() => typedInts.Cast<int>().Sum()));
        Value("bA33-sum-array", CallsA33(() => typedArray.Cast<int>().Sum()));
        Value("bA33-max-nongeneric", CallsA33(() => arrayList.Cast<int>().Max()));
        Value("bA33-min-typed", CallsA33(() => typedInts.Cast<int>().Min()));
        Value("bA33-average-nongeneric", CallsA33(() => ints.Cast<int>().Average()));
        Value("bA33-sum-invalid", CallsA33(() => mixed.Cast<int>().Sum()));
        Value("bA33-sum-oftype", CallsA33(() => mixed.OfType<int>().Sum()));
        Value("bA33-sum-oftype-typed", CallsA33(() => typedInts.OfType<int>().Sum()));
        Value("bA33-skip-take-nongeneric", CallsA33(() => Join33(ints.Cast<int>().Skip(1).Take(2).ToArray())));
        Value("bA33-skip-take-typed", CallsA33(() => Join33(typedInts.Cast<int>().Skip(1).Take(2).ToArray())));
        Value("bA33-take-arraylist", CallsA33(() => Join33(arrayList.Cast<int>().Take(3).ToList())));
        Value("bA33-take-count", CallsA33(() => ints.Cast<int>().Take(3).Count()));
        Value("bA33-skip-first", CallsA33(() => ints.Cast<int>().Skip(2).First()));
        Value("bA33-skip-sum", CallsA33(() => ints.Cast<int>().Skip(2).Sum()));
        Value("bA33-skip-last", CallsA33(() => typedInts.Cast<int>().Skip(1).Last()));
        Value("bA33-take-invalid-late", CallsA33(() => Join33(mixed.Cast<int>().Take(1).ToArray())));
        Value("bA33-take-invalid-reached", CallsA33(() => Join33(mixed.Cast<int>().Take(2).ToArray())));
        Value("bA33-oftype-string-skip-take", CallsA33(() => Join33(mixed.OfType<string>().Skip(1).Take(1).ToArray())));
        Value("bA33-oftype-string-take", CallsA33(() => Join33(mixed.OfType<string>().Take(1).ToList())));
        Value("bA33-oftype-string-skip-count", CallsA33(() => mixed.OfType<string>().Skip(1).Count()));
        Value("bA33-oftype-string-take-first", CallsA33(() => mixed.OfType<string>().Take(2).First()));
        Value("bA33-oftype-string-skip-typed", CallsA33(() => Join33(typedStrings.OfType<string>().Skip(1).ToArray())));
        Value("bA33-oftype-int-skip-take", CallsA33(() => Join33(mixed.OfType<int>().Skip(1).Take(1).ToArray())));
        Value("bA33-oftype-int-take-typed", CallsA33(() => Join33(typedInts.OfType<int>().Take(2).ToArray())));
        Value("bA33-oftype-string-skip0", CallsA33(() => Join33(mixed.OfType<string>().Skip(0).ToArray())));
        Value("bA33-oftype-string-take0", CallsA33(() => Join33(mixed.OfType<string>().Take(0).ToArray())));
        Value("bA33-null-source", CallsA33(() => ((IEnumerable)null!).Cast<int>().Sum()));
    }
}
