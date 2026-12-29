using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// ToDictionary behind Append, Prepend and Concat makes the calls System.Linq makes on a collection, in its order:
// Count before the enumeration, and what Count throws, throws (LINQ-655).
public sealed class WrappedDictionaryCountTests
{
    private const string Program = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        internal sealed class Watched : IList<int>
        {
            private readonly List<int> _held;
            private readonly string _name;

            public Watched(string name, params int[] held)
            {
                _name = name;
                _held = new List<int>(held);
            }

            public static bool Throws { get; set; }

            public int Count
            {
                get
                {
                    Console.Write(_name + ".Count ");
                    return Throws ? throw new FormatException() : _held.Count;
                }
            }

            public bool IsReadOnly => true;

            public int this[int index]
            {
                get
                {
                    Console.Write(_name + "[" + index + "] ");
                    return _held[index];
                }

                set => _held[index] = value;
            }

            public IEnumerator<int> GetEnumerator()
            {
                Console.Write(_name + ".GetEnumerator ");
                return _held.GetEnumerator();
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            public void CopyTo(int[] array, int arrayIndex)
            {
                Console.Write(_name + ".CopyTo ");
                _held.CopyTo(array, arrayIndex);
            }

            public void Add(int item) => _held.Add(item);

            public void Clear() => _held.Clear();

            public bool Contains(int item) => _held.Contains(item);

            public int IndexOf(int item) => _held.IndexOf(item);

            public void Insert(int index, int item) => _held.Insert(index, item);

            public bool Remove(int item) => _held.Remove(item);

            public void RemoveAt(int index) => _held.RemoveAt(index);
        }

        internal static class Program
        {
            private static void Main()
            {
                foreach (var throws in new[] { false, true })
                {
                    Run(new Watched("v", 1, 2, 3), new Watched("w", 4, 5), throws);
                    Run(new Watched("v"), new Watched("w"), throws);
                }
            }

            private static void Run(Watched own, Watched other, bool throws)
            {
                Watched.Throws = throws;
                IList<int> listed = own;
                ICollection<int> collected = own;
                IList<int> second = other;
                int[] array = { 7, 8 };
                var list = new List<int> { 6 };

                Show(() => listed.Append(9).ToDictionary(x => x));
                Show(() => listed.Prepend(9).ToDictionary(x => x));
                Show(() => listed.Concat(array).ToDictionary(x => x));
                Show(() => listed.Concat(list).ToDictionary(x => x));
                Show(() => listed.Concat(second).ToDictionary(x => x));
                Show(() => listed.Concat(Lazy()).ToDictionary(x => x));
                Show(() => listed.Append(9).ToDictionary(x => 0));
                Show(() => listed.Concat(second).ToDictionary(x => 0, x => x + 1));

                Show(() => collected.Append(9).ToDictionary(x => x));
                Show(() => collected.Prepend(9).ToDictionary(x => x, x => x + 1));
                Show(() => collected.Concat(array).ToDictionary(x => x));
                Show(() => collected.Concat(second).ToDictionary(x => x));

                Show(() => own.Append(9).ToDictionary(x => x));
                Show(() => own.Prepend(9).ToDictionary(x => x));
                Show(() => own.Concat(array).ToDictionary(x => x));
                Show(() => own.Concat(other).ToDictionary(x => x));

                // A Queue is no ICollection<int>: beside an item its Count is not asked, so nothing is presized.
                var queue = new Queue<int>(array);
                var set = new HashSet<int>(array);
                Show(() => queue.Append(9).ToDictionary(x => x));
                Show(() => queue.Concat(second).ToDictionary(x => x));
                Show(() => set.Prepend(9).ToDictionary(x => x));
                Show(() => "ab".Append('c').ToDictionary(x => (int)x, x => (int)x));
                Show(() => Generic(listed, 9));
            }

            private static Dictionary<T, T> Generic<T>(IList<T> source, T item)
                where T : notnull => source.Append(item).ToDictionary(x => x);

            private static IEnumerable<int> Lazy()
            {
                Console.Write("lazy ");
                yield return 4;
            }

            private static void Show(Func<Dictionary<int, int>> chain)
            {
                try
                {
                    var map = chain();
                    var text = string.Join(",", map.Keys) + " = " + string.Join(",", map.Values);
                    Console.WriteLine(": " + text + " capacity " + map.EnsureCapacity(0));
                }
                catch (FormatException)
                {
                    Console.WriteLine(": FormatException");
                }
                catch (ArgumentException e)
                {
                    Console.WriteLine(": " + e.GetType().Name);
                }
            }
        }
        """;

    private static readonly string Intercepted = "\"ruleId\": \"" + ReportDescriptors.InterceptedId + "\"";

    [Theory]
    [InlineData("false")]
    [InlineData("true")]
    public void ToDictionaryReadsCountAsSystemLinqReadsIt(string sizeOptimised)
    {
        var result = OffAndOn.Run(Program, "-p:UseSizeOptimizedLinq=" + sizeOptimised);

        Assert.InRange(OffAndOn.Lines(result, Intercepted), 21, int.MaxValue);
    }
}
