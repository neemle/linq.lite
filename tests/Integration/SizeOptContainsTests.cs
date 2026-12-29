using Xunit;

namespace LinqLite.Integration.Tests;

// The size-optimised Contains walks an appended item in its place, where the default one compares it first (LINQ-573).
public sealed class SizeOptContainsTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var list = new List<Item> { new(1), new(2) };
        var array = new[] { new Item(1), new Item(2) };
        var other = new[] { new Item(3) };
        var numbers = new[] { 1, 2 };
        var seven = new Item(7);
        var eight = new Item(8);
        Func<Item, bool> keep = x => Log.Seen("w", x.Key) > 0;

        foreach (var key in new[] { 1, 7, 9 })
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
            Log.Run("range", () => Enumerable.Range(1, numbers.Length).Append(Log.Seen("a", 7))
                .Contains(key));
            Log.Run("throws", () => list.Concat(other).Where(x => Log.Below(x.Key, 2)).Append(seven)
                .Contains(sought));
        }

        static class G
        {
            public static bool Find<T>(List<T> source, T[] other, T item, T sought) =>
                source.Concat(other).Append(item).Contains(sought);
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
                return other is Item item && item.Key == key;
            }

            public override int GetHashCode() => key;
        }
        """;

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    public void ContainsOverAnAppendedItemComparesInTheOrderOfSystemLinq(string sizeOptimised)
    {
        var result = OffAndOn.Run(Program, "-p:UseSizeOptimizedLinq=" + sizeOptimised);

        Assert.NotEmpty(result.GeneratedFiles);
        Assert.True(OffAndOn.Lines(result, "Intercepted Append.Contains") > 0, result.ErrorLog);
    }
}
