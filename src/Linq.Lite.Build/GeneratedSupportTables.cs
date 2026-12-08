// Second pass (LINQ-99): the grouping table behind Join over an int key. The BCL builds a Lookup (one group object per key, an element array per group, hash chains); a Join only ever reads the groups of the outer keys and the
// elements of a group in the order they were added, so the inner elements can be laid out group after group in one array, found through a table of int keys: a direct table over the range of the keys when they are close together,
// an open-addressing table otherwise. Nothing of it is visible to the caller (the Join result is a sequence of the result selector's values).
internal static partial class GeneratedSupport
{
    private const string IntTable = """
internal sealed class LinqLiteIntTable<T>
{
    // ends[g] is the first position of group g in placed and ends[g + 1] its end (groups are numbered by the key (direct) or by first appearance (hashed)).
    private readonly int[] ends;
    internal readonly T[] Placed;
    private readonly int groups;
    private readonly int min;
    private readonly uint span;
    private readonly int[]? slots;
    private readonly int[]? groupKeys;
    private readonly int shift;

    private LinqLiteIntTable(int[] ends, T[] placed, int groups, int min, uint span, int[]? slots, int[]? groupKeys, int shift)
    {
        this.ends = ends; Placed = placed; this.groups = groups; this.min = min; this.span = span; this.slots = slots; this.groupKeys = groupKeys; this.shift = shift;
    }

    // The number of distinct keys; zero exactly when there is no element.
    internal int Count => groups;

    internal static LinqLiteIntTable<T> Build(T[] elements, int[] keys)
    {
        int n = keys.Length;
        if (n == 0) return new LinqLiteIntTable<T>(new int[1], global::System.Array.Empty<T>(), 0, 0, 0, null, null, 0);
        int lo = int.MaxValue, hi = int.MinValue;
        for (int i = 0; i < n; i++) { int key = keys[i]; if (key < lo) lo = key; if (key > hi) hi = key; }
        if ((long)hi - lo <= 4L * n + 1024)
        {
            // Direct: the group of a key is key - lo; keys[i] becomes the group of element i.
            uint width = (uint)((long)hi - lo + 1);
            var ends = new int[width + 1];
            for (int i = 0; i < n; i++) { int g = unchecked(keys[i] - lo); keys[i] = g; ends[g]++; }
            for (int g = 1; g < width; g++) ends[g] += ends[g - 1];
            ends[width] = n;
            var placed = new T[n];
            for (int i = n - 1; i >= 0; i--) placed[--ends[keys[i]]] = elements[i];
            return new LinqLiteIntTable<T>(ends, placed, (int)width, lo, width, null, null, 0);
        }
        else
        {
            int size = 4;
            while (size < 2 * n) size <<= 1;
            int shift = 32 - global::System.Numerics.BitOperations.Log2((uint)size);
            var slots = new int[size];
            var groupKeys = new int[n];
            int groups = 0;
            for (int i = 0; i < n; i++)
            {
                int key = keys[i];
                uint slot = unchecked((uint)key * 2654435769u) >> shift;
                int g;
                while ((g = slots[slot]) != 0 && groupKeys[g - 1] != key) slot = (slot + 1) & (uint)(size - 1);
                if (g == 0) { groupKeys[groups] = key; slots[slot] = ++groups; g = groups; }
                keys[i] = g - 1;
            }
            var ends = new int[groups + 1];
            for (int i = 0; i < n; i++) ends[keys[i]]++;
            for (int g = 1; g < groups; g++) ends[g] += ends[g - 1];
            ends[groups] = n;
            var placed = new T[n];
            for (int i = n - 1; i >= 0; i--) placed[--ends[keys[i]]] = elements[i];
            return new LinqLiteIntTable<T>(ends, placed, groups, 0, 0, slots, groupKeys, shift);
        }
    }

    // The group of a key, or -1.
    [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal int Find(int key)
    {
        var table = slots;
        if (table == null)
        {
            uint offset = unchecked((uint)(key - min));
            return offset < span ? (int)offset : -1;
        }
        uint slot = unchecked((uint)key * 2654435769u) >> shift;
        int g;
        while ((g = table[slot]) != 0)
        {
            if (groupKeys![g - 1] == key) return g - 1;
            slot = (slot + 1) & (uint)(table.Length - 1);
        }
        return -1;
    }

    internal int Begin(int group) => ends[group];
    internal int End(int group) => ends[group + 1];
}
""";

    private static string TableSupport(IReadOnlyCollection<string> helpers) => helpers.Any(h => Uses(h, "global::LinqLiteIntTable<")) ? IntTable + " " : "";
}
