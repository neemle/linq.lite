using System;
using System.Collections.Generic;
using System.Linq;

// Numeric Min, Max, Sum and Average (batch 14): every overload family (int, long, float, double, decimal and their nullable forms; plain and selector forms)
// over an array, a List<T> and an IEnumerable<T> that is not a list, then the edge cases where a BCL result depends on how the BCL reads the source
// (overflow, floating-point order, NaN, signed zero, empty sequences, exception parameter names, a list changed by the selector).
internal sealed record Num(int I, long L, float F, double D, decimal M, int? NI, long? NL, float? NF, double? ND, decimal? NM);

internal static partial class Program
{
    static void Outcome(string name, Func<object> action)
    {
        try { Console.WriteLine(name + ":" + Convert.ToString(action(), System.Globalization.CultureInfo.InvariantCulture)); }
        catch (Exception e)
        {
            var kind = e is ArgumentNullException ? "ArgumentNullException" : e is ArgumentException ? "ArgumentException" : e is OverflowException ? "OverflowException" : e is InvalidOperationException ? "InvalidOperationException" : "Exception";
            Console.WriteLine(name + ":" + kind + (e is ArgumentException argument ? "(" + argument.ParamName + ")" : ""));
        }
    }

    static void Numeric()
    {
        int[] intArray = { 5, -3, 8, 0, 2 }; List<int> intList = new List<int>(intArray); IEnumerable<int> intQueue = new Queue<int>(intArray);
        long[] longArray = { 5L, -3L, 8000000000L, 0L, 2L }; List<long> longList = new List<long>(longArray); IEnumerable<long> longQueue = new Queue<long>(longArray);
        float[] floatArray = { 1.5f, 16777216f, 1f, -0.25f, 3.3f }; List<float> floatList = new List<float>(floatArray); IEnumerable<float> floatQueue = new Queue<float>(floatArray);
        double[] doubleArray = { 1e16, 1.0, -1e16, 0.1, 3.3 }; List<double> doubleList = new List<double>(doubleArray); IEnumerable<double> doubleQueue = new Queue<double>(doubleArray);
        decimal[] decimalArray = { 1.5m, 2.25m, -0.75m, 10m, 0.1m }; List<decimal> decimalList = new List<decimal>(decimalArray); IEnumerable<decimal> decimalQueue = new Queue<decimal>(decimalArray);
        int?[] nintArray = { 5, null, -3, null, 8 }; List<int?> nintList = new List<int?>(nintArray); IEnumerable<int?> nintQueue = new Queue<int?>(nintArray);
        long?[] nlongArray = { 5L, null, 8000000000L, null, 2L }; List<long?> nlongList = new List<long?>(nlongArray); IEnumerable<long?> nlongQueue = new Queue<long?>(nlongArray);
        float?[] nfloatArray = { 1.5f, null, 16777216f, 1f, null }; List<float?> nfloatList = new List<float?>(nfloatArray); IEnumerable<float?> nfloatQueue = new Queue<float?>(nfloatArray);
        double?[] ndoubleArray = { 1e16, null, 1.0, -1e16, 0.1 }; List<double?> ndoubleList = new List<double?>(ndoubleArray); IEnumerable<double?> ndoubleQueue = new Queue<double?>(ndoubleArray);
        decimal?[] ndecimalArray = { 1.5m, null, 2.25m, -0.75m, null }; List<decimal?> ndecimalList = new List<decimal?>(ndecimalArray); IEnumerable<decimal?> ndecimalQueue = new Queue<decimal?>(ndecimalArray);

        var nums = new Num[5];
        for (var i = 0; i < nums.Length; i++)
            nums[i] = new Num(intArray[i], longArray[i], floatArray[i], doubleArray[i], decimalArray[i], nintArray[i], nlongArray[i], nfloatArray[i], ndoubleArray[i], ndecimalArray[i]);
        var numList = new List<Num>(nums);
        IEnumerable<Num> numQueue = new Queue<Num>(nums);

        Value("sum-int-array", intArray.Sum()); // fallback
        Value("sum-int-list", intList.Sum()); // fallback
        Value("sum-int-enumerable", intQueue.Sum()); // fallback
        Value("sum-long-array", longArray.Sum()); // fallback
        Value("sum-long-list", longList.Sum()); // fallback
        Value("sum-long-enumerable", longQueue.Sum()); // fallback
        Value("sum-float-array", floatArray.Sum()); // fallback
        Value("sum-float-list", floatList.Sum()); // fallback
        Value("sum-float-enumerable", floatQueue.Sum()); // fallback
        Value("sum-double-array", doubleArray.Sum()); // fallback
        Value("sum-double-list", doubleList.Sum()); // fallback
        Value("sum-double-enumerable", doubleQueue.Sum()); // fallback
        Value("sum-decimal-array", decimalArray.Sum()); // fallback
        Value("sum-decimal-list", decimalList.Sum()); // fallback
        Value("sum-decimal-enumerable", decimalQueue.Sum()); // fallback
        Value("sum-nint-array", nintArray.Sum()); // fallback
        Value("sum-nint-list", nintList.Sum()); // fallback
        Value("sum-nint-enumerable", nintQueue.Sum()); // fallback
        Value("sum-nlong-array", nlongArray.Sum()); // fallback
        Value("sum-nlong-list", nlongList.Sum()); // fallback
        Value("sum-nlong-enumerable", nlongQueue.Sum()); // fallback
        Value("sum-nfloat-array", nfloatArray.Sum()); // fallback
        Value("sum-nfloat-list", nfloatList.Sum()); // fallback
        Value("sum-nfloat-enumerable", nfloatQueue.Sum()); // fallback
        Value("sum-ndouble-array", ndoubleArray.Sum()); // fallback
        Value("sum-ndouble-list", ndoubleList.Sum()); // fallback
        Value("sum-ndouble-enumerable", ndoubleQueue.Sum()); // fallback
        Value("sum-ndecimal-array", ndecimalArray.Sum()); // fallback
        Value("sum-ndecimal-list", ndecimalList.Sum()); // fallback
        Value("sum-ndecimal-enumerable", ndecimalQueue.Sum()); // fallback
        Value("average-int-array", intArray.Average()); // fallback
        Value("average-int-list", intList.Average()); // fallback
        Value("average-int-enumerable", intQueue.Average()); // fallback
        Value("average-long-array", longArray.Average()); // fallback
        Value("average-long-list", longList.Average()); // fallback
        Value("average-long-enumerable", longQueue.Average()); // fallback
        Value("average-float-array", floatArray.Average()); // fallback
        Value("average-float-list", floatList.Average()); // fallback
        Value("average-float-enumerable", floatQueue.Average()); // fallback
        Value("average-double-array", doubleArray.Average()); // fallback
        Value("average-double-list", doubleList.Average()); // fallback
        Value("average-double-enumerable", doubleQueue.Average()); // fallback
        Value("average-decimal-array", decimalArray.Average()); // fallback
        Value("average-decimal-list", decimalList.Average()); // fallback
        Value("average-decimal-enumerable", decimalQueue.Average()); // fallback
        Value("average-nint-array", nintArray.Average()); // fallback
        Value("average-nint-list", nintList.Average()); // fallback
        Value("average-nint-enumerable", nintQueue.Average()); // fallback
        Value("average-nlong-array", nlongArray.Average()); // fallback
        Value("average-nlong-list", nlongList.Average()); // fallback
        Value("average-nlong-enumerable", nlongQueue.Average()); // fallback
        Value("average-nfloat-array", nfloatArray.Average()); // fallback
        Value("average-nfloat-list", nfloatList.Average()); // fallback
        Value("average-nfloat-enumerable", nfloatQueue.Average()); // fallback
        Value("average-ndouble-array", ndoubleArray.Average()); // fallback
        Value("average-ndouble-list", ndoubleList.Average()); // fallback
        Value("average-ndouble-enumerable", ndoubleQueue.Average()); // fallback
        Value("average-ndecimal-array", ndecimalArray.Average()); // fallback
        Value("average-ndecimal-list", ndecimalList.Average()); // fallback
        Value("average-ndecimal-enumerable", ndecimalQueue.Average()); // fallback
        Value("min-int-array", intArray.Min()); // fallback
        Value("min-int-list", intList.Min()); // fallback
        Value("min-int-enumerable", intQueue.Min()); // fallback
        Value("min-long-array", longArray.Min()); // fallback
        Value("min-long-list", longList.Min()); // fallback
        Value("min-long-enumerable", longQueue.Min()); // fallback
        Value("min-float-array", floatArray.Min()); // fallback
        Value("min-float-list", floatList.Min()); // fallback
        Value("min-float-enumerable", floatQueue.Min()); // fallback
        Value("min-double-array", doubleArray.Min()); // fallback
        Value("min-double-list", doubleList.Min()); // fallback
        Value("min-double-enumerable", doubleQueue.Min()); // fallback
        Value("min-decimal-array", decimalArray.Min()); // fallback
        Value("min-decimal-list", decimalList.Min()); // fallback
        Value("min-decimal-enumerable", decimalQueue.Min()); // fallback
        Value("min-nint-array", nintArray.Min()); // fallback
        Value("min-nint-list", nintList.Min()); // fallback
        Value("min-nint-enumerable", nintQueue.Min()); // fallback
        Value("min-nlong-array", nlongArray.Min()); // fallback
        Value("min-nlong-list", nlongList.Min()); // fallback
        Value("min-nlong-enumerable", nlongQueue.Min()); // fallback
        Value("min-nfloat-array", nfloatArray.Min()); // fallback
        Value("min-nfloat-list", nfloatList.Min()); // fallback
        Value("min-nfloat-enumerable", nfloatQueue.Min()); // fallback
        Value("min-ndouble-array", ndoubleArray.Min()); // fallback
        Value("min-ndouble-list", ndoubleList.Min()); // fallback
        Value("min-ndouble-enumerable", ndoubleQueue.Min()); // fallback
        Value("min-ndecimal-array", ndecimalArray.Min()); // fallback
        Value("min-ndecimal-list", ndecimalList.Min()); // fallback
        Value("min-ndecimal-enumerable", ndecimalQueue.Min()); // fallback
        Value("max-int-array", intArray.Max()); // fallback
        Value("max-int-list", intList.Max()); // fallback
        Value("max-int-enumerable", intQueue.Max()); // fallback
        Value("max-long-array", longArray.Max()); // fallback
        Value("max-long-list", longList.Max()); // fallback
        Value("max-long-enumerable", longQueue.Max()); // fallback
        Value("max-float-array", floatArray.Max()); // fallback
        Value("max-float-list", floatList.Max()); // fallback
        Value("max-float-enumerable", floatQueue.Max()); // fallback
        Value("max-double-array", doubleArray.Max()); // fallback
        Value("max-double-list", doubleList.Max()); // fallback
        Value("max-double-enumerable", doubleQueue.Max()); // fallback
        Value("max-decimal-array", decimalArray.Max()); // fallback
        Value("max-decimal-list", decimalList.Max()); // fallback
        Value("max-decimal-enumerable", decimalQueue.Max()); // fallback
        Value("max-nint-array", nintArray.Max()); // fallback
        Value("max-nint-list", nintList.Max()); // fallback
        Value("max-nint-enumerable", nintQueue.Max()); // fallback
        Value("max-nlong-array", nlongArray.Max()); // fallback
        Value("max-nlong-list", nlongList.Max()); // fallback
        Value("max-nlong-enumerable", nlongQueue.Max()); // fallback
        Value("max-nfloat-array", nfloatArray.Max()); // fallback
        Value("max-nfloat-list", nfloatList.Max()); // fallback
        Value("max-nfloat-enumerable", nfloatQueue.Max()); // fallback
        Value("max-ndouble-array", ndoubleArray.Max()); // fallback
        Value("max-ndouble-list", ndoubleList.Max()); // fallback
        Value("max-ndouble-enumerable", ndoubleQueue.Max()); // fallback
        Value("max-ndecimal-array", ndecimalArray.Max()); // fallback
        Value("max-ndecimal-list", ndecimalList.Max()); // fallback
        Value("max-ndecimal-enumerable", ndecimalQueue.Max()); // fallback

        Value("sum-int-selector-array", nums.Sum(x => x.I));
        Value("sum-int-selector-list", numList.Sum(x => x.I));
        Value("sum-int-selector-enumerable", numQueue.Sum(x => x.I));
        Value("sum-long-selector-array", nums.Sum(x => x.L));
        Value("sum-long-selector-list", numList.Sum(x => x.L));
        Value("sum-long-selector-enumerable", numQueue.Sum(x => x.L));
        Value("sum-float-selector-array", nums.Sum(x => x.F));
        Value("sum-float-selector-list", numList.Sum(x => x.F));
        Value("sum-float-selector-enumerable", numQueue.Sum(x => x.F));
        Value("sum-double-selector-array", nums.Sum(x => x.D));
        Value("sum-double-selector-list", numList.Sum(x => x.D));
        Value("sum-double-selector-enumerable", numQueue.Sum(x => x.D));
        Value("sum-decimal-selector-array", nums.Sum(x => x.M));
        Value("sum-decimal-selector-list", numList.Sum(x => x.M));
        Value("sum-decimal-selector-enumerable", numQueue.Sum(x => x.M));
        Value("sum-nint-selector-array", nums.Sum(x => x.NI));
        Value("sum-nint-selector-list", numList.Sum(x => x.NI));
        Value("sum-nint-selector-enumerable", numQueue.Sum(x => x.NI));
        Value("sum-nlong-selector-array", nums.Sum(x => x.NL));
        Value("sum-nlong-selector-list", numList.Sum(x => x.NL));
        Value("sum-nlong-selector-enumerable", numQueue.Sum(x => x.NL));
        Value("sum-nfloat-selector-array", nums.Sum(x => x.NF));
        Value("sum-nfloat-selector-list", numList.Sum(x => x.NF));
        Value("sum-nfloat-selector-enumerable", numQueue.Sum(x => x.NF));
        Value("sum-ndouble-selector-array", nums.Sum(x => x.ND));
        Value("sum-ndouble-selector-list", numList.Sum(x => x.ND));
        Value("sum-ndouble-selector-enumerable", numQueue.Sum(x => x.ND));
        Value("sum-ndecimal-selector-array", nums.Sum(x => x.NM));
        Value("sum-ndecimal-selector-list", numList.Sum(x => x.NM));
        Value("sum-ndecimal-selector-enumerable", numQueue.Sum(x => x.NM));
        Value("average-int-selector-array", nums.Average(x => x.I));
        Value("average-int-selector-list", numList.Average(x => x.I));
        Value("average-int-selector-enumerable", numQueue.Average(x => x.I));
        Value("average-long-selector-array", nums.Average(x => x.L));
        Value("average-long-selector-list", numList.Average(x => x.L));
        Value("average-long-selector-enumerable", numQueue.Average(x => x.L));
        Value("average-float-selector-array", nums.Average(x => x.F));
        Value("average-float-selector-list", numList.Average(x => x.F));
        Value("average-float-selector-enumerable", numQueue.Average(x => x.F));
        Value("average-double-selector-array", nums.Average(x => x.D));
        Value("average-double-selector-list", numList.Average(x => x.D));
        Value("average-double-selector-enumerable", numQueue.Average(x => x.D));
        Value("average-decimal-selector-array", nums.Average(x => x.M));
        Value("average-decimal-selector-list", numList.Average(x => x.M));
        Value("average-decimal-selector-enumerable", numQueue.Average(x => x.M));
        Value("average-nint-selector-array", nums.Average(x => x.NI));
        Value("average-nint-selector-list", numList.Average(x => x.NI));
        Value("average-nint-selector-enumerable", numQueue.Average(x => x.NI));
        Value("average-nlong-selector-array", nums.Average(x => x.NL));
        Value("average-nlong-selector-list", numList.Average(x => x.NL));
        Value("average-nlong-selector-enumerable", numQueue.Average(x => x.NL));
        Value("average-nfloat-selector-array", nums.Average(x => x.NF));
        Value("average-nfloat-selector-list", numList.Average(x => x.NF));
        Value("average-nfloat-selector-enumerable", numQueue.Average(x => x.NF));
        Value("average-ndouble-selector-array", nums.Average(x => x.ND));
        Value("average-ndouble-selector-list", numList.Average(x => x.ND));
        Value("average-ndouble-selector-enumerable", numQueue.Average(x => x.ND));
        Value("average-ndecimal-selector-array", nums.Average(x => x.NM));
        Value("average-ndecimal-selector-list", numList.Average(x => x.NM));
        Value("average-ndecimal-selector-enumerable", numQueue.Average(x => x.NM));
        Value("min-int-selector-array", nums.Min(x => x.I));
        Value("min-int-selector-list", numList.Min(x => x.I));
        Value("min-int-selector-enumerable", numQueue.Min(x => x.I));
        Value("min-long-selector-array", nums.Min(x => x.L));
        Value("min-long-selector-list", numList.Min(x => x.L));
        Value("min-long-selector-enumerable", numQueue.Min(x => x.L));
        Value("min-float-selector-array", nums.Min(x => x.F));
        Value("min-float-selector-list", numList.Min(x => x.F));
        Value("min-float-selector-enumerable", numQueue.Min(x => x.F));
        Value("min-double-selector-array", nums.Min(x => x.D));
        Value("min-double-selector-list", numList.Min(x => x.D));
        Value("min-double-selector-enumerable", numQueue.Min(x => x.D));
        Value("min-decimal-selector-array", nums.Min(x => x.M));
        Value("min-decimal-selector-list", numList.Min(x => x.M));
        Value("min-decimal-selector-enumerable", numQueue.Min(x => x.M));
        Value("min-nint-selector-array", nums.Min(x => x.NI));
        Value("min-nint-selector-list", numList.Min(x => x.NI));
        Value("min-nint-selector-enumerable", numQueue.Min(x => x.NI));
        Value("min-nlong-selector-array", nums.Min(x => x.NL));
        Value("min-nlong-selector-list", numList.Min(x => x.NL));
        Value("min-nlong-selector-enumerable", numQueue.Min(x => x.NL));
        Value("min-nfloat-selector-array", nums.Min(x => x.NF));
        Value("min-nfloat-selector-list", numList.Min(x => x.NF));
        Value("min-nfloat-selector-enumerable", numQueue.Min(x => x.NF));
        Value("min-ndouble-selector-array", nums.Min(x => x.ND));
        Value("min-ndouble-selector-list", numList.Min(x => x.ND));
        Value("min-ndouble-selector-enumerable", numQueue.Min(x => x.ND));
        Value("min-ndecimal-selector-array", nums.Min(x => x.NM));
        Value("min-ndecimal-selector-list", numList.Min(x => x.NM));
        Value("min-ndecimal-selector-enumerable", numQueue.Min(x => x.NM));
        Value("max-int-selector-array", nums.Max(x => x.I));
        Value("max-int-selector-list", numList.Max(x => x.I));
        Value("max-int-selector-enumerable", numQueue.Max(x => x.I));
        Value("max-long-selector-array", nums.Max(x => x.L));
        Value("max-long-selector-list", numList.Max(x => x.L));
        Value("max-long-selector-enumerable", numQueue.Max(x => x.L));
        Value("max-float-selector-array", nums.Max(x => x.F));
        Value("max-float-selector-list", numList.Max(x => x.F));
        Value("max-float-selector-enumerable", numQueue.Max(x => x.F));
        Value("max-double-selector-array", nums.Max(x => x.D));
        Value("max-double-selector-list", numList.Max(x => x.D));
        Value("max-double-selector-enumerable", numQueue.Max(x => x.D));
        Value("max-decimal-selector-array", nums.Max(x => x.M));
        Value("max-decimal-selector-list", numList.Max(x => x.M));
        Value("max-decimal-selector-enumerable", numQueue.Max(x => x.M));
        Value("max-nint-selector-array", nums.Max(x => x.NI));
        Value("max-nint-selector-list", numList.Max(x => x.NI));
        Value("max-nint-selector-enumerable", numQueue.Max(x => x.NI));
        Value("max-nlong-selector-array", nums.Max(x => x.NL));
        Value("max-nlong-selector-list", numList.Max(x => x.NL));
        Value("max-nlong-selector-enumerable", numQueue.Max(x => x.NL));
        Value("max-nfloat-selector-array", nums.Max(x => x.NF));
        Value("max-nfloat-selector-list", numList.Max(x => x.NF));
        Value("max-nfloat-selector-enumerable", numQueue.Max(x => x.NF));
        Value("max-ndouble-selector-array", nums.Max(x => x.ND));
        Value("max-ndouble-selector-list", numList.Max(x => x.ND));
        Value("max-ndouble-selector-enumerable", numQueue.Max(x => x.ND));
        Value("max-ndecimal-selector-array", nums.Max(x => x.NM));
        Value("max-ndecimal-selector-list", numList.Max(x => x.NM));
        Value("max-ndecimal-selector-enumerable", numQueue.Max(x => x.NM));

        // Overflow: checked accumulation (the BCL vectorizes integral sums of arrays and lists; transient overflow is where that can differ from a plain loop)
        var transientInts = new int[64]; transientInts[0] = int.MaxValue; transientInts[1] = 1; transientInts[2] = -1;
        var transientLongs = new long[64]; transientLongs[0] = long.MaxValue; transientLongs[1] = 1; transientLongs[2] = -1;
        var transientIntList = new List<int>(transientInts);
        var transientShort = new[] { int.MaxValue, 1, -1 };
        var overflowInts = new[] { int.MaxValue, 1 };
        var overflowLongs = new[] { long.MaxValue, 1L };
        var overflowDecimals = new[] { decimal.MaxValue, 1m };
        var bigInts = new[] { int.MaxValue, int.MaxValue, int.MaxValue };
        Outcome("sum-int-overflow", () => overflowInts.Sum()); // fallback
        Outcome("sum-long-overflow", () => overflowLongs.Sum()); // fallback
        Outcome("sum-decimal-overflow", () => overflowDecimals.Sum()); // fallback
        Outcome("sum-int-transient-short", () => transientShort.Sum()); // fallback
        Outcome("sum-int-transient-array", () => transientInts.Sum()); // fallback
        Outcome("sum-int-transient-list", () => transientIntList.Sum()); // fallback
        Outcome("sum-long-transient-array", () => transientLongs.Sum()); // fallback
        Outcome("sum-int-transient-selector", () => transientInts.Sum(x => x));
        Outcome("average-int-large", () => bigInts.Average()); // fallback
        Outcome("average-long-overflow", () => overflowLongs.Average()); // fallback
        Outcome("average-long-transient", () => transientLongs.Average()); // fallback
        Outcome("sum-nint-overflow", () => new int?[] { int.MaxValue, null, 1 }.Sum()); // fallback
        Outcome("sum-int-selector-overflow", () => nums.Sum(x => x.I == 5 ? int.MaxValue : x.I == 8 ? 8 : x.I));

        // Floating point: sequential accumulation (float sums accumulate in double), NaN and signed zero in short and vector-length arrays
        var floatSum = new[] { 16777216f, 1f, 1f, 1f };
        var doubleOrder = new double[64];
        for (var i = 0; i < doubleOrder.Length; i++) doubleOrder[i] = i % 4 == 0 ? 1e16 : i % 4 == 1 ? 1.0 : i % 4 == 2 ? -1e16 : 0.1;
        var floatOrder = new float[64];
        for (var i = 0; i < floatOrder.Length; i++) floatOrder[i] = i % 4 == 0 ? 1e8f : i % 4 == 1 ? 1.1f : i % 4 == 2 ? -1e8f : 0.3f;
        Value("sum-float-double-accumulator", floatSum.Sum()); // fallback
        Value("sum-double-order-vector-length", doubleOrder.Sum()); // fallback
        Value("sum-float-order-vector-length", floatOrder.Sum()); // fallback
        Value("average-double-order-vector-length", doubleOrder.Average()); // fallback
        Value("average-float-order-vector-length", floatOrder.Average()); // fallback
        Value("sum-double-order-list", new List<double>(doubleOrder).Sum()); // fallback
        Value("sum-double-order-selector", doubleOrder.Sum(x => x));
        double[] zerosAB = { 0.0, -0.0 }, zerosBA = { -0.0, 0.0 }, nanFirst = { double.NaN, 1, 2 }, nanMiddle = { 1, double.NaN, 2 }, nanLast = { 1, 2, double.NaN };
        float[] fZerosAB = { 0f, -0f }, fZerosBA = { -0f, 0f }, fNanFirst = { float.NaN, 1, 2 }, fNanMiddle = { 1, float.NaN, 2 }, fNanLast = { 1, 2, float.NaN };
        var zerosLong = new double[64]; var nanLong = new double[64]; var fZerosLong = new float[64]; var fNanLong = new float[64];
        for (var i = 0; i < zerosLong.Length; i++) { zerosLong[i] = i == 9 ? -0.0 : i == 40 ? 0.0 : i + 1; nanLong[i] = i == 33 ? double.NaN : i - 20; fZerosLong[i] = i == 9 ? -0f : i == 40 ? 0f : i + 1; fNanLong[i] = i == 33 ? float.NaN : i - 20; }
        var zerosFirstLong = new double[64]; var zerosOnlyLong = new double[64];
        for (var i = 0; i < zerosFirstLong.Length; i++) { zerosFirstLong[i] = i == 0 ? 0.0 : i == 50 ? -0.0 : 5; zerosOnlyLong[i] = i % 2 == 0 ? 0.0 : -0.0; }
        Value("min-double-zeros-ab", zerosAB.Min()); Value("min-double-zeros-ba", zerosBA.Min()); Value("max-double-zeros-ab", zerosAB.Max()); Value("max-double-zeros-ba", zerosBA.Max()); // fallback
        Value("min-float-zeros-ab", fZerosAB.Min()); Value("min-float-zeros-ba", fZerosBA.Min()); Value("max-float-zeros-ab", fZerosAB.Max()); Value("max-float-zeros-ba", fZerosBA.Max()); // fallback
        Value("min-double-nan-first", nanFirst.Min()); Value("min-double-nan-middle", nanMiddle.Min()); Value("min-double-nan-last", nanLast.Min()); // fallback
        Value("max-double-nan-first", nanFirst.Max()); Value("max-double-nan-middle", nanMiddle.Max()); Value("max-double-nan-last", nanLast.Max()); // fallback
        Value("min-float-nan-first", fNanFirst.Min()); Value("min-float-nan-middle", fNanMiddle.Min()); Value("min-float-nan-last", fNanLast.Min()); // fallback
        Value("max-float-nan-first", fNanFirst.Max()); Value("max-float-nan-middle", fNanMiddle.Max()); Value("max-float-nan-last", fNanLast.Max()); // fallback
        Value("min-double-zeros-long", zerosLong.Min()); Value("max-double-zeros-long", zerosLong.Max()); Value("min-float-zeros-long", fZerosLong.Min()); Value("max-float-zeros-long", fZerosLong.Max()); // fallback
        Value("min-double-zeros-first-long", zerosFirstLong.Min()); Value("max-double-zeros-first-long", zerosFirstLong.Max()); Value("min-double-zeros-only-long", zerosOnlyLong.Min()); Value("max-double-zeros-only-long", zerosOnlyLong.Max()); // fallback
        Value("min-double-nan-long", nanLong.Min()); Value("max-double-nan-long", nanLong.Max()); Value("min-float-nan-long", fNanLong.Min()); Value("max-float-nan-long", fNanLong.Max()); // fallback
        Value("min-double-zeros-long-list", new List<double>(zerosLong).Min()); Value("max-double-zeros-long-list", new List<double>(zerosLong).Max()); // fallback
        Value("min-double-nan-long-list", new List<double>(nanLong).Min()); Value("max-double-nan-long-list", new List<double>(nanLong).Max()); // fallback
        Value("min-double-zeros-where", zerosAB.Where(x => true).Min()); Value("max-double-zeros-where", zerosBA.Where(x => true).Max());
        Value("min-double-zeros-long-where", zerosLong.Where(x => true).Min()); Value("max-double-zeros-long-where", zerosLong.Where(x => true).Max());
        Value("min-double-nan-long-where", nanLong.Where(x => true).Min()); Value("max-double-nan-long-where", nanLong.Where(x => true).Max());
        Value("min-double-zeros-selector", zerosLong.Min(x => x)); Value("max-double-zeros-selector", zerosLong.Max(x => x));
        Value("sum-double-infinity", new[] { double.PositiveInfinity, double.NegativeInfinity, 1.0 }.Sum()); // fallback
        Value("average-double-nan", nanMiddle.Average()); // fallback
        Value("min-ndouble-nan", new double?[] { 1, double.NaN, null }.Min()); Value("max-ndouble-nan", new double?[] { double.NaN, 1, null }.Max()); // fallback

        // Empty sequences and nulls
        var noInts = new int[0]; var noLongs = new long[0]; var noFloats = new float[0]; var noDoubles = new double[0]; var noDecimals = new decimal[0];
        var noNInts = new int?[0]; var noNDoubles = new double?[0]; var noList = new List<int>(); var noNums = new Num[0]; var onlyNulls = new int?[] { null, null };
        Outcome("sum-int-empty", () => noInts.Sum()); Outcome("sum-double-empty", () => noDoubles.Sum()); Outcome("sum-decimal-empty", () => noDecimals.Sum()); Outcome("sum-nint-empty", () => noNInts.Sum()); // fallback
        Outcome("average-int-empty", () => noInts.Average()); Outcome("average-long-empty", () => noLongs.Average()); Outcome("average-float-empty", () => noFloats.Average()); // fallback
        Outcome("average-double-empty", () => noDoubles.Average()); Outcome("average-decimal-empty", () => noDecimals.Average()); Outcome("average-nint-empty", () => noNInts.Average() == null); // fallback
        Outcome("min-int-empty", () => noInts.Min()); Outcome("max-int-empty", () => noInts.Max()); Outcome("min-long-empty", () => noLongs.Min()); Outcome("max-long-empty", () => noLongs.Max()); // fallback
        Outcome("min-float-empty", () => noFloats.Min()); Outcome("max-float-empty", () => noFloats.Max()); Outcome("min-double-empty", () => noDoubles.Min()); Outcome("max-double-empty", () => noDoubles.Max()); // fallback
        Outcome("min-decimal-empty", () => noDecimals.Min()); Outcome("max-decimal-empty", () => noDecimals.Max()); // fallback
        Outcome("min-nint-empty", () => noNInts.Min() == null); Outcome("max-ndouble-empty", () => noNDoubles.Max() == null); // fallback
        Outcome("min-int-empty-list", () => noList.Min()); Outcome("average-int-empty-list", () => noList.Average()); Outcome("sum-int-empty-list", () => noList.Sum()); // fallback
        Outcome("min-selector-empty", () => noNums.Min(x => x.I)); Outcome("max-selector-empty", () => noNums.Max(x => x.D)); Outcome("average-selector-empty", () => noNums.Average(x => x.L)); Outcome("sum-selector-empty", () => noNums.Sum(x => x.M));
        Outcome("min-nselector-empty", () => noNums.Min(x => x.NI) == null); Outcome("average-nselector-empty", () => noNums.Average(x => x.ND) == null);
        Outcome("sum-nint-only-nulls", () => onlyNulls.Sum()); Outcome("average-nint-only-nulls", () => onlyNulls.Average() == null); Outcome("min-nint-only-nulls", () => onlyNulls.Min() == null); // fallback
        Outcome("sum-null-source", () => ((int[])null).Sum()); Outcome("average-null-source", () => ((long[])null).Average()); Outcome("min-null-source", () => ((double[])null).Min()); // fallback
        Outcome("max-null-source", () => ((decimal[])null).Max()); Outcome("sum-null-list", () => ((List<int>)null).Sum()); Outcome("min-null-enumerable", () => ((IEnumerable<float>)null).Min()); // fallback
        Outcome("sum-null-source-selector", () => ((Num[])null).Sum(x => x.I)); Outcome("max-null-source-selector", () => ((List<Num>)null).Max(x => x.F));
        Func<Num, int> noSelector = null;
        Outcome("sum-null-selector", () => nums.Sum(noSelector)); Outcome("min-null-selector", () => numList.Min(noSelector)); Outcome("average-null-selector", () => nums.Average(noSelector)); // fallback

        // The selector changes the list it reads (a numeric selector over a List<T> is read by the BCL through the list enumerator, so it throws InvalidOperationException exactly as the generated loop does)
        Outcome("sum-selector-list-mutation", () => { var changing = new List<int> { 1, 2, 3 }; return changing.Sum(x => { if (x == 1) changing.Add(9); return x; }); });
        Outcome("average-selector-list-mutation", () => { var changing = new List<int> { 1, 2, 3 }; return changing.Average(x => { if (x == 1) changing.Add(9); return x; }); });
        Outcome("min-selector-list-mutation", () => { var changing = new List<int> { 1, 2, 3 }; return changing.Min(x => { if (x == 1) changing.Add(9); return x; }); });
        Outcome("max-selector-list-mutation", () => { var changing = new List<int> { 1, 2, 3 }; return changing.Max(x => { if (x == 1) changing.Add(9); return x; }); });
        Outcome("sum-where-list-mutation", () => { var changing = new List<int> { 1, 2, 3 }; return changing.Where(x => { if (x == 1) changing.Add(9); return true; }).Sum(); });
        Outcome("sum-selector-enumerable-mutation", () => { var changing = new List<int> { 1, 2, 3 }; IEnumerable<int> view = changing; return view.Sum(x => { if (x == 1) changing.Add(9); return x; }); });

        // Selector and pipeline forms of the numeric terminals
        Value("sum-where-select-decimal", numList.Where(x => x.I > 0).Select(x => x.M).Sum());
        Value("average-where-long", nums.Where(x => x.L != 0).Average(x => x.L));
        Value("min-select-float", numQueue.Select(x => x.F * 2).Min());
        Value("max-where-nullable-double", numList.Where(x => x.I > 0).Max(x => x.ND));
        Value("sum-take-ndecimal", nums.Take(4).Sum(x => x.NM));
        Value("average-skip-int", intList.Skip(1).Average()); // fallback
        Value("sum-decimal-scale", new[] { 1.10m, 2.205m }.Sum()); // fallback
        Value("average-decimal-repeating", new[] { 1m, 2m, 2m }.Average()); // fallback
        Value("average-float-rounding", new[] { 1f, 2f, 2f }.Average()); // fallback
        Value("average-int-fraction", new[] { 1, 2 }.Average()); // fallback
        Value("sum-long-beyond-int", new[] { int.MaxValue, int.MaxValue }.Sum(x => (long)x));
    }
}
