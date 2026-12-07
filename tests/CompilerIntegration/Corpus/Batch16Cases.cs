using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Batch 16 (section 803 disposition of batch 14): ToDictionary behind Select and from a struct source, floating-point edge cases of Average and Min, partitions read by
// index, and the compiled-form rows (selector forms) that the earlier numeric edge rows only covered as BCL fallbacks.

// The count getter changes what the enumerator yields: only a source shared by the count probe and the enumeration sees the change.
internal struct CountAwareSource : ICollection<int>
{
    private bool countRead;
    private int Item => countRead ? 7 : 9;
    public int Count { get { countRead = true; return 1; } }
    public bool IsReadOnly => true;
    public IEnumerator<int> GetEnumerator() => ((IEnumerable<int>)new[] { Item }).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public void CopyTo(int[] array, int index) => array[index] = Item;
    public bool Contains(int item) => item == Item;
    public void Add(int item) => throw new NotSupportedException();
    public void Clear() => throw new NotSupportedException();
    public bool Remove(int item) => throw new NotSupportedException();
}

internal static partial class Program
{
    static void Batch16()
    {
        // A projection over a list: the BCL asks the source for its count before it enumerates (and does not enumerate an empty one)
        var traced = new TracedList<int>("sel", 1, 2, 3);
        Value("select-list-dictionary", Pairs(traced.Select(x => x + 5).ToDictionary(x => x))); Value("select-list-dictionary-log", FamilyLog.Take());
        Value("select-list-dictionary-element", Pairs(traced.Select(x => x + 5).ToDictionary(x => x, x => x * 2))); Value("select-list-dictionary-element-log", FamilyLog.Take());
        Value("select-select-list-dictionary", Pairs(traced.Select(x => x + 5).Select(x => x * 2).ToDictionary(x => x))); Value("select-select-list-dictionary-log", FamilyLog.Take());
        Value("where-list-dictionary", Pairs(traced.Where(x => x > 1).ToDictionary(x => x))); Value("where-list-dictionary-log", FamilyLog.Take());
        Value("select-where-list-dictionary", Pairs(traced.Select(x => x + 5).Where(x => x > 6).ToDictionary(x => x))); Value("select-where-list-dictionary-log", FamilyLog.Take());
        var tracedNone = new TracedList<int>("none");
        Value("select-empty-list-dictionary", Pairs(tracedNone.Select(x => x + 5).ToDictionary(x => x))); Value("select-empty-list-dictionary-log", FamilyLog.Take());
        var capacityList = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 };
        var capacityArray = new[] { 0, 1, 2, 3, 4, 5, 6, 7 };
        IEnumerable<int> capacityView = capacityList;
        IEnumerable<int> capacityQueue = new Queue<int>(capacityList);
        Value("select-list-dictionary-capacity", capacityList.Select(x => x).ToDictionary(x => x).EnsureCapacity(0));
        Value("select-array-dictionary-capacity", capacityArray.Select(x => x).ToDictionary(x => x).EnsureCapacity(0));
        Value("select-view-dictionary-capacity", capacityView.Select(x => x).ToDictionary(x => x).EnsureCapacity(0));
        Value("select-queue-dictionary-capacity", capacityQueue.Select(x => x).ToDictionary(x => x).EnsureCapacity(0));
        Value("where-list-dictionary-capacity", capacityList.Where(x => true).ToDictionary(x => x).EnsureCapacity(0));
        Value("direct-list-dictionary-capacity", capacityList.ToDictionary(x => x).EnsureCapacity(0));
        Value("direct-array-dictionary-capacity", capacityArray.ToDictionary(x => x, x => x).EnsureCapacity(0));
        Value("skip-array-dictionary-capacity", capacityArray.Skip(2).ToDictionary(x => x).EnsureCapacity(0)); // fallback

        // A struct source is boxed once by the BCL; the count probe and the enumeration see the same copy
        var countAware = new CountAwareSource();
        Value("struct-source-dictionary", Pairs(countAware.ToDictionary(x => x)));
        Value("struct-source-dictionary-element", Pairs(new CountAwareSource().ToDictionary(x => x, x => x + 1)));

        // The empty traced collection is not enumerated; element and key selectors run key first
        var emptyTraced = new TracedCollection<int>("empty");
        Value("dictionary-empty-traced", emptyTraced.ToDictionary(x => x).Count); Value("dictionary-empty-traced-log", FamilyLog.Take());
        var selectorOrder = new[] { 1, 2 }.ToDictionary(x => { FamilyLog.Log.Add("key:" + x); return x; }, x => { FamilyLog.Log.Add("element:" + x); return x + 10; });
        Value("dictionary-selector-order", Pairs(selectorOrder)); Value("dictionary-selector-order-log", FamilyLog.Take());
        var selectorOrderList = new List<int> { 1, 2 }.ToDictionary(x => { FamilyLog.Log.Add("key:" + x); return x; }, x => { FamilyLog.Log.Add("element:" + x); return x + 10; });
        Value("dictionary-selector-order-list", Pairs(selectorOrderList)); Value("dictionary-selector-order-list-log", FamilyLog.Take());

        // Floating-point Average starts from the first value: a lone -0.0 stays -0.0
        double negativeZero = BitConverter.Int64BitsToDouble(long.MinValue);
        double[] singleZero = { negativeZero };
        double[] twoZeros = { negativeZero, negativeZero };
        float[] floatZero = { -0f };
        double?[] nullableZero = { null, negativeZero, null };
        Value("average-negative-zero-bits", BitConverter.DoubleToInt64Bits(singleZero.Average(x => x)));
        Value("average-negative-zeros-bits", BitConverter.DoubleToInt64Bits(twoZeros.Average(x => x)));
        Value("average-negative-zero-float-bits", BitConverter.SingleToInt32Bits(floatZero.Average(x => x)));
        Value("average-negative-zero-nullable-bits", BitConverter.DoubleToInt64Bits(nullableZero.Average(x => x).Value));
        Value("average-negative-zero-then-positive-bits", BitConverter.DoubleToInt64Bits(new[] { negativeZero, 0.0 }.Average(x => x)));
        Value("sum-negative-zero-bits", BitConverter.DoubleToInt64Bits(singleZero.Sum(x => x)));
        Value("sum-negative-zeros-bits", BitConverter.DoubleToInt64Bits(twoZeros.Sum(x => x)));

        // Floating-point Min returns at the first NaN, the first value included: the selector is not called again after it (the second value throws in the probes)
        int[] twoItems = { 0, 1 };
        Outcome("min-first-nan-selector", () => twoItems.Min(x => x == 0 ? double.NaN : throw new ReviewProbe()));
        Outcome("min-first-nan-float-selector", () => twoItems.Min(x => x == 0 ? float.NaN : throw new ReviewProbe()));
        Outcome("min-first-nan-nullable-selector", () => twoItems.Min(x => x == 0 ? (double?)double.NaN : throw new ReviewProbe()));
        Outcome("min-first-nan-then-values", () => twoItems.Min(x => x == 0 ? double.NaN : 5.0));
        Outcome("min-second-nan-stops", () => new[] { 0, 1, 2 }.Min(x => x == 1 ? double.NaN : x == 2 ? throw new ReviewProbe() : 3.0));
        Outcome("max-first-nan-selector", () => twoItems.Max(x => x == 0 ? double.NaN : throw new ReviewProbe()));
        Outcome("max-second-nan-selector", () => new[] { 0, 1, 2 }.Max(x => x == 1 ? double.NaN : x == 2 ? throw new ReviewProbe() : 3.0));
        double[] nanThenProbe = { 1.0, double.NaN, 2.0 };
        Outcome("min-nan-stops-pipeline", () => nanThenProbe.Where(x => x == 2.0 ? throw new ReviewProbe() : true).Min());

        // Skip and Take before a numeric terminal over a collection whose partition the BCL reads by index
        var skipSource = new TracedList<int>("skip", 1, 2, 4);
        Value("average-skip-traced", skipSource.Skip(1).Average()); Value("average-skip-traced-log", FamilyLog.Take()); // fallback
        Value("sum-take-traced", skipSource.Take(2).Sum()); Value("sum-take-traced-log", FamilyLog.Take()); // fallback
        Value("max-skip-take-traced", skipSource.Skip(1).Take(1).Max()); Value("max-skip-take-traced-log", FamilyLog.Take()); // fallback
        var skipList = new List<int> { 1, 2, 4 };
        Value("average-skip-list", skipList.Skip(1).Average()); // fallback
        Value("average-skip-array", new[] { 1, 2, 4 }.Skip(1).Average());

        // Compiled forms (selector forms) of the numeric edges the bare rows only covered on the BCL: only-null, decimal scale, repeating decimals, long overflow
        var onlyNulls = new[] { new Num(0, 0, 0, 0, 0, null, null, null, null, null), new Num(0, 0, 0, 0, 0, null, null, null, null, null) };
        Value("sum-nint-only-null-selector", onlyNulls.Sum(x => x.NI)); Value("sum-nlong-only-null-selector", onlyNulls.Sum(x => x.NL)); Value("sum-ndecimal-only-null-selector", onlyNulls.Sum(x => x.NM));
        Value("average-nint-only-null-selector", onlyNulls.Average(x => x.NI) == null); Value("average-ndouble-only-null-selector", onlyNulls.Average(x => x.ND) == null);
        Value("min-nint-only-null-selector", onlyNulls.Min(x => x.NI) == null); Value("max-ndecimal-only-null-selector", onlyNulls.Max(x => x.NM) == null);
        var scaled = new[] { new Num(0, 0, 0, 0, 1.10m, null, null, null, null, 1.10m), new Num(0, 0, 0, 0, 2.205m, null, null, null, null, 2.205m) };
        Value("sum-decimal-scale-selector", scaled.Sum(x => x.M)); Value("sum-ndecimal-scale-selector", scaled.Sum(x => x.NM));
        Value("max-decimal-scale-selector", scaled.Max(x => x.M)); Value("min-decimal-scale-selector", scaled.Min(x => x.M));
        var repeating = new[] { new Num(0, 0, 0, 0, 1m, null, null, null, null, 1m), new Num(0, 0, 0, 0, 2m, null, null, null, null, 2m), new Num(0, 0, 0, 0, 2m, null, null, null, null, 2m) };
        Value("average-decimal-repeating-selector", repeating.Average(x => x.M)); Value("average-ndecimal-repeating-selector", repeating.Average(x => x.NM));
        var big = new[] { new Num(int.MaxValue, long.MaxValue, 0, 0, 0, null, null, null, null, null), new Num(1, 1L, 0, 0, 0, null, null, null, null, null) };
        Outcome("average-long-overflow-selector", () => big.Average(x => x.L));
        Outcome("sum-long-overflow-selector", () => big.Sum(x => x.L));
        Outcome("sum-int-overflow-selector", () => big.Sum(x => x.I));
        Outcome("average-int-wide-selector", () => big.Average(x => x.I));
    }
}
