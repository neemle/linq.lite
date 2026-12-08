// Second pass (LINQ-99): the set of int keys behind Union, Intersect and Except over an int array. The result order of these operators is the order of the first sequence (the set is only asked "was it there"), so the set
// itself is free to be anything that answers Add and Remove like HashSet<int> does: a bitmap over the range of the keys when they are close together (one word test per element, no hashing, no entries), the BCL's own
// HashSet<int> otherwise (a wide range, a second sequence that is neither an array nor a List<int>, or a key that shows up outside the range because the array changed while the query ran).
internal static partial class GeneratedSupport
{
    private const string IntSet = """
internal sealed class LinqLiteIntSet
{
    private ulong[]? bits;
    private readonly int min;
    private readonly uint span;
    private global::System.Collections.Generic.HashSet<int>? set;

    private LinqLiteIntSet(int min, uint span) { this.min = min; this.span = span; bits = new ulong[(int)((span + 63) >> 6)]; }
    private LinqLiteIntSet(global::System.Collections.Generic.HashSet<int> set) { this.set = set; }

    private static void Scan(global::System.ReadOnlySpan<int> values, ref int lo, ref int hi)
    {
        foreach (int value in values) { if (value < lo) lo = value; if (value > hi) hi = value; }
    }

    // The keys are close together: the bitmap is smaller than the table the BCL would build for them.
    private static bool Fits(int lo, int hi, long elements) => hi < lo || (long)hi - lo <= 64L * elements + 4096;

    private static global::System.ReadOnlySpan<int> Span(global::System.Collections.Generic.IEnumerable<int> second, out bool ok)
    {
        ok = true;
        if (second is int[] array) return array;
        if (second is global::System.Collections.Generic.List<int> list) return global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list);
        ok = false;
        return default;
    }

    private static LinqLiteIntSet Create(int lo, int hi) => hi < lo ? new LinqLiteIntSet(0, 0) : new LinqLiteIntSet(lo, (uint)((long)hi - lo + 1));

    // GroupBy keys only: an empty set for keys in the range [lo, hi] that the caller found in a first pass over the elements (the key selector is pure, so the second pass sees the same keys).
    internal static LinqLiteIntSet ForKeys(int lo, int hi, int elements) => Fits(lo, hi, elements) ? Create(lo, hi) : new LinqLiteIntSet(new global::System.Collections.Generic.HashSet<int>());

    // Distinct: an empty set that will see the keys of the array.
    internal static LinqLiteIntSet ForDistinct(int[] first)
    {
        int lo = int.MaxValue, hi = int.MinValue;
        Scan(first, ref lo, ref hi);
        return Fits(lo, hi, first.Length) ? Create(lo, hi) : new LinqLiteIntSet(new global::System.Collections.Generic.HashSet<int>());
    }

    // Union: an empty set that will see the keys of both arrays.
    internal static LinqLiteIntSet ForUnion(int[] first, int[] second)
    {
        int lo = int.MaxValue, hi = int.MinValue;
        Scan(first, ref lo, ref hi); Scan(second, ref lo, ref hi);
        return Fits(lo, hi, (long)first.Length + second.Length) ? Create(lo, hi) : new LinqLiteIntSet(new global::System.Collections.Generic.HashSet<int>());
    }

    // Intersect: the set holds the keys of the second sequence; the first one only asks Remove.
    internal static LinqLiteIntSet ForIntersect(global::System.Collections.Generic.IEnumerable<int> second)
    {
        var values = Span(second, out bool ok);
        if (ok)
        {
            int lo = int.MaxValue, hi = int.MinValue;
            Scan(values, ref lo, ref hi);
            if (Fits(lo, hi, values.Length))
            {
                var result = Create(lo, hi);
                foreach (int value in values) result.Add(value);
                return result;
            }
        }
        return new LinqLiteIntSet(new global::System.Collections.Generic.HashSet<int>(second));
    }

    // Except: the set holds the keys of the second sequence and takes the keys of the first one as they are read.
    internal static LinqLiteIntSet ForExcept(int[] first, global::System.Collections.Generic.IEnumerable<int> second)
    {
        var values = Span(second, out bool ok);
        if (ok)
        {
            int lo = int.MaxValue, hi = int.MinValue;
            Scan(values, ref lo, ref hi); Scan(first, ref lo, ref hi);
            if (Fits(lo, hi, (long)values.Length + first.Length))
            {
                var result = Create(lo, hi);
                foreach (int value in values) result.Add(value);
                return result;
            }
        }
        return new LinqLiteIntSet(new global::System.Collections.Generic.HashSet<int>(second));
    }

    [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal bool Add(int key)
    {
        var words = bits;
        if (words != null)
        {
            uint offset = unchecked((uint)(key - min));
            if (offset < span)
            {
                ulong mask = 1UL << (int)(offset & 63);
                ref ulong word = ref words[offset >> 6];
                if ((word & mask) != 0) return false;
                word |= mask;
                return true;
            }
            Spill();
        }
        return set!.Add(key);
    }

    [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal bool Remove(int key)
    {
        var words = bits;
        if (words != null)
        {
            uint offset = unchecked((uint)(key - min));
            if (offset >= span) return false;
            ulong mask = 1UL << (int)(offset & 63);
            ref ulong word = ref words[offset >> 6];
            if ((word & mask) == 0) return false;
            word &= ~mask;
            return true;
        }
        return set!.Remove(key);
    }

    // A key outside the range of the bitmap (the array was changed while the query ran): the keys so far move to a HashSet, which takes any key.
    private void Spill()
    {
        var all = new global::System.Collections.Generic.HashSet<int>();
        var words = bits!;
        for (int w = 0; w < words.Length; w++)
        {
            ulong word = words[w];
            while (word != 0)
            {
                int bit = global::System.Numerics.BitOperations.TrailingZeroCount(word);
                all.Add(unchecked(min + (w << 6) + bit));
                word &= word - 1;
            }
        }
        set = all;
        bits = null;
    }
}
""";

    private static string SetSupport(IReadOnlyCollection<string> helpers) => helpers.Any(h => Uses(h, "global::LinqLiteIntSet")) ? IntSet + " " : "";
}
