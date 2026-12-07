#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Batch 19 (section 803 disposition of batch 18): the group object a lambda receives, the position of Current and of the first lookup build, null tests that must not call user
// operators, enumeration through IEnumerable<T> for sources that reimplement it, list capacities, and controls for the lookup's internal arithmetic.

// Current throws, and the log shows when it is read and when the enumerator is moved or disposed.
internal sealed class CurrentProbeSource : IEnumerable<int>
{
    private readonly int moves;
    internal CurrentProbeSource(int moves) { this.moves = moves; }
    public IEnumerator<int> GetEnumerator() { FamilyLog.Log.Add("outer:get"); return new Cursor(moves); }
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class Cursor : IEnumerator<int>
    {
        private readonly int moves;
        private int taken;
        internal Cursor(int moves) { this.moves = moves; }
        public int Current { get { FamilyLog.Log.Add("outer:current"); throw new InvalidOperationException("Current was read"); } }
        object IEnumerator.Current => Current;
        public bool MoveNext() { FamilyLog.Log.Add("outer:move"); return ++taken <= moves; }
        public void Dispose() => FamilyLog.Log.Add("outer:dispose");
        public void Reset() => throw new NotSupportedException();
    }
}

// A reference key whose operators say everything is null-like and log: the BCL tests keys with a pattern, never with these operators.
internal sealed class OperatorKey : IEquatable<OperatorKey>
{
    private readonly int value;
    internal OperatorKey(int value) { this.value = value; }
    public bool Equals(OperatorKey? other) => other is not null && value == other.value;
    public override bool Equals(object? other) => Equals(other as OperatorKey);
    public override int GetHashCode() => value;
    public static bool operator ==(OperatorKey? left, OperatorKey? right) { FamilyLog.Log.Add("operator=="); return true; }
    public static bool operator !=(OperatorKey? left, OperatorKey? right) { FamilyLog.Log.Add("operator!="); return false; }
}

// A List<int> that enumerates something else through IEnumerable<int>: the BCL's GroupBy and joins enumerate through the interface.
internal sealed class SplitEnumerationList : List<int>, IEnumerable<int>
{
    IEnumerator<int> IEnumerable<int>.GetEnumerator() { FamilyLog.Log.Add("split:get"); yield return 9; }
}

// Every key hashes to the minimum int (masked to 0 by the lookup) and the comparer logs: pins the mask, the table growth walk and the equality order.
internal sealed class NegativeHashComparer : IEqualityComparer<int>
{
    public bool Equals(int x, int y) { FamilyLog.Log.Add("eq(" + x + "," + y + ")"); return x == y; }
    public int GetHashCode(int value) => int.MinValue;
}

internal sealed class ZeroHashComparer : IEqualityComparer<string?>
{
    public bool Equals(string? x, string? y) { FamilyLog.Log.Add("eq(" + (x ?? "<null>") + "," + (y ?? "<null>") + ")"); return string.Equals(x, y, StringComparison.Ordinal); }
    public int GetHashCode(string? value) { FamilyLog.Log.Add("hash(" + (value ?? "<null>") + ")"); return 0; }
}

internal static partial class Program
{
    static void Batch19()
    {
        int[] one = { 7 };
        int[] values = { 1, 2, 3 };

        // The group object: only overloads that consume it as IEnumerable<T> keep the query compiled
        Line("group-object-concat", one.GroupBy(x => x).Select(g => string.Concat(g, "!")).ToArray()); // fallback
        Line("group-object-concat-cast", values.GroupBy(x => x).Select(g => string.Concat(g, (object)"")).ToArray()); // fallback
        Line("group-object-join-ienumerable", values.GroupBy(x => x % 2).Select(g => string.Join(",", g)).ToArray());
        Line("group-object-concat-ienumerable", values.GroupBy(x => x % 2).Select(g => string.Concat(g)).ToArray());
        Line("groupjoin-object-concat", one.GroupJoin(one, x => x, y => y, (x, g) => string.Concat(g, "!")).ToArray()); // fallback
        Line("groupjoin-object-join", values.GroupJoin(values, x => x % 2, y => y % 2, (x, g) => string.Join("+", g)).ToArray());
        // A GroupBy result selector gets the trimmed element array in the BCL, and the generated code passes the same
        Line("groupby-result-object", one.GroupBy(x => x, (key, g) => string.Concat(g, "!")).ToArray());
        Line("groupby-result-object-cast", values.GroupBy(x => x, (key, g) => string.Concat(g, (object)"")).ToArray());
        Line("groupby-result-length", values.GroupBy(x => x % 2, (key, g) => key + ":" + string.Join("+", g)).ToArray());
        Line("groupby-result-members", values.GroupBy(x => x % 2, (key, g) => g.ToString()!.Length > 0).ToArray());
        Line("groupby-result-is", values.GroupBy(x => x % 2, (key, g) => g is int[]).ToArray());

        // Join: the first MoveNext of the driving sequence, then the lookup, and only then Current
        Outcome("join-current-empty-inner", () => Show(new CurrentProbeSource(1).Join(new TracedSource<int>("inner"), x => x, y => y, (x, y) => x + y).ToArray())); Value("join-current-empty-inner-log", TakeLog());
        Outcome("join-current-nonempty-inner", () => Show(new CurrentProbeSource(1).Join(new TracedSource<int>("inner", 1), x => x, y => y, (x, y) => x + y).ToArray())); Value("join-current-nonempty-inner-log", TakeLog());
        Outcome("leftjoin-current", () => Show(new CurrentProbeSource(1).LeftJoin(new TracedSource<int>("inner"), x => x, y => y, (x, y) => x + y).ToArray())); Value("leftjoin-current-log", TakeLog());
        Outcome("groupjoin-current", () => Show(new CurrentProbeSource(1).GroupJoin(new TracedSource<int>("inner"), x => x, y => y, (x, g) => x).ToArray())); Value("groupjoin-current-log", TakeLog());
        Outcome("rightjoin-current", () => Show(new TracedSource<int>("outer").RightJoin(new CurrentProbeSource(1), x => x, y => y, (x, y) => x + y).ToArray())); Value("rightjoin-current-log", TakeLog());
        Outcome("join-current-no-move", () => Show(new CurrentProbeSource(0).Join(new TracedSource<int>("inner", 1), x => x, y => y, (x, y) => x + y).ToArray())); Value("join-current-no-move-log", TakeLog());

        // Null tests are patterns: a key whose == and != say otherwise is still a key
        OperatorKey[] operatorKeys = { new(1) };
        Line("join-operator-key", operatorKeys.Join(operatorKeys, x => x, y => y, (x, y) => 42).ToArray()); Value("join-operator-key-log", TakeLog());
        Line("leftjoin-operator-key", operatorKeys.LeftJoin(operatorKeys, x => x, y => y, (x, y) => 42).ToArray()); Value("leftjoin-operator-key-log", TakeLog());
        Line("groupby-operator-key", operatorKeys.GroupBy(x => x).Select(g => 1).ToArray()); Value("groupby-operator-key-log", TakeLog());

        // A List<int> that reimplements IEnumerable<int>: the BCL enumerates through the interface
        List<int> split = new SplitEnumerationList { 1, 2 };
        Line("groupby-split-list", split.GroupBy(x => x).Select(g => g.Key).ToArray()); Value("groupby-split-list-log", TakeLog());
        Line("join-split-outer", split.Join(new[] { 9 }, x => x, y => y, (x, y) => x + y).ToArray()); Value("join-split-outer-log", TakeLog());
        Line("rightjoin-split-outer", split.RightJoin(new[] { 9 }, x => x, y => y, (x, y) => x + y).ToArray()); Value("rightjoin-split-outer-log", TakeLog());
        Line("leftjoin-split-outer", split.LeftJoin(new[] { 9 }, x => x, y => y, (x, y) => x + y).ToArray()); Value("leftjoin-split-outer-log", TakeLog());
        Line("groupjoin-split-outer", split.GroupJoin(new[] { 9 }, x => x, y => y, (x, g) => x).ToArray()); Value("groupjoin-split-outer-log", TakeLog());

        // The capacity the BCL leaves in a list it builds
        Value("groupby-result-tolist-capacity", values.GroupBy(x => x, (k, g) => k).ToList().Capacity);
        Value("groupby-select-tolist-capacity", values.GroupBy(x => x).Select(g => g.Key).ToList().Capacity);
        Value("join-tolist-capacity", values.Join(values, x => x, y => y, (x, y) => x + y).ToList().Capacity);
        Value("leftjoin-tolist-capacity", values.LeftJoin(values, x => x, y => y, (x, y) => x + y).ToList().Capacity);
        Value("groupjoin-tolist-capacity", values.GroupJoin(values, x => x, y => y, (x, g) => x).ToList().Capacity);

        // Controls for the lookup arithmetic: the hash mask, the order in which a grown table re-buckets equal hashes, the ninth element of a group, the null probe in bucket 0
        int[] keys = { 1, 2, 3, 4, 5, 6, 7, 8, 2 };
        Line("rebucket", keys.GroupBy(x => x, new NegativeHashComparer()).Select(g => g.Key).ToArray()); Value("rebucket-log", TakeLog());
        string?[] outer = { null, "hit" };
        string?[] inner = { null, "hit" };
        Line("zero-hash-probe", outer.Join(inner, x => x, y => y, (x, y) => x + "/" + y, new ZeroHashComparer()).ToArray()); Value("zero-hash-probe-log", TakeLog());
        Line("zero-hash-leftjoin", outer.LeftJoin(inner, x => x, y => y, (x, y) => x + "/" + y, new ZeroHashComparer()).ToArray()); Value("zero-hash-leftjoin-log", TakeLog());
        int[] nine = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        Line("ninth-element", nine.GroupBy(x => 0).Select(g => string.Join("+", g)).ToArray());
        Line("many-in-one-group-result", nine.GroupBy(x => 0, (k, g) => string.Join("+", g)).ToArray());
        int[] sixteen = new int[40]; for (var i = 0; i < sixteen.Length; i++) sixteen[i] = i;
        Line("forty-keys-one-hash", sixteen.GroupBy(x => x, new NegativeHashComparer()).Select(g => g.Key).ToArray()); Value("forty-keys-one-hash-log", TakeLog());

        // Operand and group guards (fallbacks that must stay)
        Line("linq-operand", one.Join(Enumerable.Range(7, 1), x => x, y => y, (x, y) => x + y).ToArray()); // fallback
        Line("group-member", one.GroupBy(x => x).Select(g => g.ToString()).ToArray()); // fallback
        Line("group-member-key-tostring", one.GroupBy(x => x).Select(g => g.Key.ToString()).ToArray());

        // Group enumeration inside a result selector: the BCL hands an array, which string.Join walks without an enumerator
        string[] letters = { "a", "b" };
        for (var i = 0; i < 32; i++) _ = MeasureGroupEnumeration(letters);
        Line("group-enumeration-bytes", MeasureGroupEnumeration(letters));
    }

    private static long[] MeasureGroupEnumeration(string[] source) =>
        source.GroupBy(value => value, (key, group) =>
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            string text = string.Join("", group);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            return text == key ? allocated : -1;
        }).ToArray();
}
