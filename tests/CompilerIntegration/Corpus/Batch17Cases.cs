using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Batch 17 (section 803 disposition of batches 15 and 16): a mutable struct IList<T> behind Select, a List<T> subclass that reimplements the interface members the BCL reads,
// partitions followed by Count, First and ToArray, ranges behind Select, and the sign of a decimal negative zero.

// Reading Count changes what the enumerator, the indexer and CopyTo yield: only one shared boxed copy sees the change.
internal struct CountAwareList : IList<int>
{
    private bool countRead;
    private int Current => countRead ? 7 : 9;
    public int Count { get { countRead = true; return 1; } }
    public bool IsReadOnly => true;
    public int this[int index] { get => index == 0 ? Current : throw new ArgumentOutOfRangeException(nameof(index)); set => throw new NotSupportedException(); }
    public IEnumerator<int> GetEnumerator() => ((IEnumerable<int>)new[] { Current }).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public bool Contains(int item) => item == Current;
    public int IndexOf(int item) => item == Current ? 0 : -1;
    public void CopyTo(int[] array, int index) => array[index] = Current;
    public void Add(int item) => throw new NotSupportedException();
    public void Clear() => throw new NotSupportedException();
    public void Insert(int index, int item) => throw new NotSupportedException();
    public bool Remove(int item) => throw new NotSupportedException();
    public void RemoveAt(int index) => throw new NotSupportedException();
}

// A List<int> that reimplements the interface Count and indexer: the BCL reads a runtime List<T> through the concrete Count in a projection and through the interface members in a partition.
internal sealed class DispatchList : List<int>, IList<int>
{
    int ICollection<int>.Count { get { FamilyLog.Log.Add("dispatch:count"); return base.Count; } }
    int IList<int>.this[int index] { get { FamilyLog.Log.Add("dispatch:item" + index); return base[index]; } set => base[index] = value; }
}

// A List<T> of the project's own (not the framework's): its name and namespace look like the framework class.
namespace Local.Generic
{
    internal sealed class List<T> : IEnumerable<T>
    {
        private readonly T[] items;
        internal List(params T[] items) { this.items = items; }
        public IEnumerator<T> GetEnumerator() { FamilyLog.Log.Add("own:get"); return ((IEnumerable<T>)items).GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}

internal static partial class Program
{
    static void Batch17()
    {
        // A mutable struct IList<T>: the BCL boxes it once for the whole projection
        Value("select-struct-list-dictionary", Pairs(new CountAwareList().Select(x => x).ToDictionary(x => x)));
        Value("select-struct-list-dictionary-element", Pairs(new CountAwareList().Select(x => x + 1).ToDictionary(x => x, x => x)));
        Value("direct-struct-list-dictionary", Pairs(new CountAwareList().ToDictionary(x => x)));

        // A List<int> variable holding a subclass: the projection reads the concrete Count, the direct ToDictionary and the partitions the interface members
        var dispatch = new DispatchList { 1, 2, 4 };
        List<int> view = dispatch;
        Value("subclass-select-dictionary", Pairs(view.Select(x => x).ToDictionary(x => x))); Value("subclass-select-dictionary-log", FamilyLog.Take());
        Value("subclass-direct-dictionary", Pairs(view.ToDictionary(x => x))); Value("subclass-direct-dictionary-log", FamilyLog.Take());
        Value("subclass-skip-average", view.Skip(1).Average()); Value("subclass-skip-average-log", FamilyLog.Take()); // fallback
        Value("subclass-skip-count", view.Skip(1).Count()); Value("subclass-skip-count-log", FamilyLog.Take()); // fallback
        Value("subclass-skip-first", view.Skip(1).First()); Value("subclass-skip-first-log", FamilyLog.Take()); // fallback
        Value("subclass-take-toarray", view.Take(2).ToArray().Length); Value("subclass-take-toarray-log", FamilyLog.Take()); // fallback
        IList<int> listView = dispatch;
        IEnumerable<int> sequenceView = dispatch;
        Value("ilist-skip-sum", listView.Skip(1).Sum()); Value("ilist-skip-sum-log", FamilyLog.Take()); // fallback
        Value("ienumerable-skip-sum", sequenceView.Skip(1).Sum()); Value("ienumerable-skip-sum-log", FamilyLog.Take()); // fallback

        // Partitions followed by Count, First and the copying terminals read the partition's count, indexer or CopyTo
        var skipSource = new TracedList<int>("part", 1, 2, 4);
        Value("skip-count-traced", skipSource.Skip(1).Count()); Value("skip-count-traced-log", FamilyLog.Take()); // fallback
        Value("skip-first-traced", skipSource.Skip(1).First()); Value("skip-first-traced-log", FamilyLog.Take()); // fallback
        Value("skip-toarray-traced", skipSource.Skip(1).ToArray().Length); Value("skip-toarray-traced-log", FamilyLog.Take()); // fallback
        Value("take-tolist-traced", skipSource.Take(2).ToList().Count); Value("take-tolist-traced-log", FamilyLog.Take()); // fallback
        Value("skip-any-traced", skipSource.Skip(1).Any()); Value("skip-any-traced-log", FamilyLog.Take()); // fallback
        Value("skip-select-count-traced", skipSource.Skip(1).Select(x => x * 2).Count()); Value("skip-select-count-traced-log", FamilyLog.Take()); // fallback
        // The project's own List<T> is not the framework class
        var own = new Local.Generic.List<int>(1, 2, 4);
        Value("own-list-skip-average", own.Skip(1).Average()); Value("own-list-skip-average-log", FamilyLog.Take()); // fallback
        // Plain arrays and a list the generated code built itself keep compiling
        Value("array-skip-count", new[] { 1, 2, 4 }.Skip(1).Count());
        Value("array-take-toarray", new[] { 1, 2, 4 }.Take(2).ToArray().Length);

        // Ranges behind Select: the BCL sizes the table with the known count
        Value("range-select-dictionary-capacity", Enumerable.Range(0, 8).Select(x => x).ToDictionary(x => x).EnsureCapacity(0));
        Value("range-select-dictionary-element-capacity", Enumerable.Range(0, 8).Select(x => x + 1).ToDictionary(x => x, x => x).EnsureCapacity(0));
        Value("range-dictionary-capacity", Enumerable.Range(0, 8).ToDictionary(x => x).EnsureCapacity(0));
        Value("range-select-empty-dictionary-capacity", Enumerable.Range(0, 0).Select(x => x).ToDictionary(x => x).EnsureCapacity(0));
        Value("repeat-select-dictionary", Pairs(Enumerable.Repeat(3, 1).Select(x => x + 1).ToDictionary(x => x)));
        Value("repeat-select-dictionary-capacity", Enumerable.Repeat(3, 1).Select(x => x + 1).ToDictionary(x => x).EnsureCapacity(0));

        // A decimal negative zero: the BCL starts the average from the first value
        var negativeZeroDecimal = new decimal(0, 0, 0, true, 0);
        decimal[] decimalZero = { negativeZeroDecimal };
        decimal?[] nullableDecimalZero = { null, negativeZeroDecimal, null };
        Value("average-decimal-negative-zero-bits", decimal.GetBits(decimalZero.Average(x => x))[3]);
        Value("average-decimal-negative-zero-nullable-bits", decimal.GetBits(nullableDecimalZero.Average(x => x).Value)[3]);
        Value("average-decimal-negative-zeros-bits", decimal.GetBits(new[] { negativeZeroDecimal, negativeZeroDecimal }.Average(x => x))[3]);
        Value("average-decimal-negative-zero-then-positive-bits", decimal.GetBits(new[] { negativeZeroDecimal, 0m }.Average(x => x))[3]);
        Value("sum-decimal-negative-zero-bits", decimal.GetBits(decimalZero.Sum(x => x))[3]);
        Value("sum-decimal-negative-zeros-bits", decimal.GetBits(new[] { negativeZeroDecimal, negativeZeroDecimal }.Sum(x => x))[3]);
    }
}
