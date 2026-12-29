using Xunit;

namespace LinqLite.Integration.Tests;

// The size-optimised Contains walks in order; the default one asks appended items and the newest operand first (573).
public sealed class SizeOptContainsTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var list = new List<Item> { new(1), new(2) };
        var array = new[] { new Item(1), new Item(2) };
        var other = new[] { new Item(3) };
        var last = new[] { new Item(4) };
        var poisoned = new[] { new Item(5) };
        var numbers = new[] { 1, 2 };
        var seven = new Item(7);
        var eight = new Item(8);
        Func<Item, bool> keep = x => Log.Seen("w", x.Key) > 0;

        foreach (var key in new[] { 1, 4, 7, 9 })
        {
            var sought = new Item(key);
            Log.Run("list append", () => list.Append(seven).Contains(sought));
            Log.Run("array append", () => array.Append(seven).Contains(sought));
            Log.Run("comparer", () => list.Append(seven).Contains(sought, null));
            Log.Run("append append", () => list.Append(seven).Append(eight).Contains(sought));
            Log.Run("append prepend", () => list.Append(seven).Prepend(eight).Contains(sought));
            Log.Run("append concat", () => list.Append(seven).Concat(other).Contains(sought));
            Log.Run("concat append", () => list.Concat(other).Append(seven).Contains(sought));
            Log.Run("concat where append", () => list.Concat(other).Where(keep).Append(seven).Contains(sought));
            Log.Run("concat select append", () => list.Concat(other).Select(x => x).Append(seven).Contains(sought));
            Log.Run("append where", () => list.Append(seven).Where(keep).Contains(sought));
            Log.Run("where append", () => list.Where(keep).Append(seven).Contains(sought));
            Log.Run("generic", () => G.Find(list, other, seven, sought));
            Log.Run("array where append", () => array.Where(keep).Append(seven).Contains(sought));
            Log.Run("append where append", () => array.Append(seven).Where(keep).Append(eight).Contains(sought));
            Log.Run("one concat", () => array.Concat(other).Contains(sought));
            Log.Run("concat concat", () => array.Concat(other).Concat(last).Contains(sought));
            Log.Run("list concat concat", () => list.Concat(other).Concat(last).Contains(sought));
            Log.Run("four concats", () => list.Concat(other).Concat(last).Concat(array).Concat(other)
                .Contains(sought));
            Log.Run("prepend concat", () => array.Prepend(seven).Concat(other).Contains(sought));
            Log.Run("concat prepend", () => array.Concat(other).Prepend(seven).Contains(sought));
            Log.Run("prepend prepend", () => array.Prepend(seven).Prepend(eight).Contains(sought));
            Log.Run("prepend concat concat", () => array.Prepend(seven).Concat(other).Concat(last).Contains(sought));
            Log.Run("concat prepend concat", () => array.Concat(other).Prepend(seven).Concat(last).Contains(sought));
            Log.Run("concat concat prepend", () => array.Concat(other).Concat(last).Prepend(seven).Contains(sought));
            Log.Run("where concat concat", () => list.Where(keep).Concat(other).Concat(last).Contains(sought));
            Log.Run("concat where concat concat", () => list.Concat(other).Where(keep).Concat(last).Concat(other)
                .Contains(sought));
            Log.Run("generic concats", () => G.Join(list, other, last, sought));
            Log.Run("throwing equals", () => poisoned.Concat(other).Concat(last).Contains(sought));
            Log.Run("range", () => Enumerable.Range(1, numbers.Length).Append(Log.Seen("a", 7))
                .Contains(key));
            Log.Run("throws", () => list.Concat(other).Where(x => Log.Below(x.Key, 2)).Append(seven)
                .Contains(sought));
        }

        static class G
        {
            public static bool Find<T>(List<T> source, T[] other, T item, T sought) =>
                source.Concat(other).Append(item).Contains(sought);

            public static bool Join<T>(List<T> source, T[] other, T[] last, T sought) =>
                source.Concat(other).Concat(last).Contains(sought);
        }

        static class Log
        {
            private static readonly List<string> Calls = new();

            public static int Seen(string name, int key)
            {
                Calls.Add(name + key);
                return key;
            }

            public static bool Below(int key, int limit) =>
                Seen("b", key) < limit ? true : throw new InvalidOperationException("at " + key);

            public static void Run(string label, Func<bool> call)
            {
                Calls.Clear();
                string answer;
                try { answer = call().ToString(); }
                catch (InvalidOperationException raised) { answer = raised.Message; }

                Console.WriteLine(label + " = " + answer + " after " + string.Join(" ", Calls));
            }
        }

        sealed class Item(int key)
        {
            public int Key => key;

            public override bool Equals(object? other)
            {
                Log.Seen("e", key);
                if (key == 5)
                {
                    throw new InvalidOperationException("equals " + key);
                }

                return other is Item item && item.Key == key;
            }

            public override int GetHashCode() => key;
        }
        """;

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    public void ContainsBehindWrappersComparesInTheOrderOfSystemLinq(string sizeOptimised)
    {
        var result = OffAndOn.Run(Program, "-p:UseSizeOptimizedLinq=" + sizeOptimised);

        Assert.NotEmpty(result.GeneratedFiles);
        foreach (var chain in new[] { "Append", "Concat.Concat", "Concat.Where.Append", "Concat.Select.Append" })
        {
            Assert.True(OffAndOn.Lines(result, "Intercepted " + chain + ".Contains") > 0, result.ErrorLog);
        }
    }
}
