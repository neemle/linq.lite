using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SequenceEqualTerminalTests
{
    private static readonly string[] Terminals =
    [
        "SequenceEqual(T.Y(values))",
        "SequenceEqual(T.Y(values), T.C)",
        "SequenceEqual(values)",
        "SequenceEqual(new List<int>(values))",
        "SequenceEqual(new HashSet<int>(values))",
        "SequenceEqual(new[] { 4 }, T.C)",
        "SequenceEqual(Array.Empty<int>())",
    ];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryComparisonPullsAndCallsAsSystemLinqDoes(bool overList)
    {
        var sites = (from chain in TracedSites.Chains
                     from terminal in Terminals
                     select chain + "." + terminal).ToArray();

        var result = Parity.Intercepted(TracedSites.Source(overList, sites));

        Assert.Null(result.Failure);
        Assert.Equal(sites.Sum(site => Parity.Links("a" + site)), Parity.InterceptorCount(result));
    }

    [Fact]
    public void ANullSecondSequenceIsRejectedByItsNameAndGenericSitesCompareTheirElements()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var words = new[] { "b", "a", "c" };
            var list = new List<string>(words);
            IEnumerable<string> none = null!;
            try { Console.WriteLine(words.Where(x => true).SequenceEqual(none)); }
            catch (ArgumentNullException e) { Console.WriteLine(e.ParamName); }
            try { Console.WriteLine(list.Skip(1).SequenceEqual(none)); }
            catch (ArgumentNullException e) { Console.WriteLine(e.ParamName); }
            try { Console.WriteLine(Array.Empty<string>().Where(x => true).SequenceEqual(none)); }
            catch (ArgumentNullException e) { Console.WriteLine(e.ParamName); }
            Console.WriteLine(list.Skip(1).SequenceEqual(new[] { "A", "C" }, StringComparer.OrdinalIgnoreCase));
            Console.WriteLine(words.Take(2).SequenceEqual(new HashSet<string>(words)));
            Run(words, words, x => x != "c", x => x + "!", null);
            Run(words, new[] { "B!", "A!" }, x => x != "c", x => x + "!", StringComparer.OrdinalIgnoreCase);
            Run(new[] { 1, 2, 3 }, new[] { 2, 3 }, x => x > 1, x => x, null);

            static void Run<T>(T[] source, T[] second, Func<T, bool> where, Func<T, T> select,
                IEqualityComparer<T>? comparer)
            {
                var list = new List<T>(source);
                Console.WriteLine(source.Where(where).SequenceEqual(second));
                Console.WriteLine(source.Where(where).Select(select).SequenceEqual(second, comparer));
                Console.WriteLine(list.Select(select).SequenceEqual(second, comparer));
                Console.WriteLine(list.Skip(1).SequenceEqual(second, comparer));
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
    }

    [Fact]
    public void AnEarlyExitDisposesTheSecondEnumeratorBeforeTheOneItWalksWith()
    {
        const string source = """
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Linq;

            foreach (var second in new[] { new[] { 1, 2, 3 }, new[] { 1, 9, 3 }, new[] { 1 }, new[] { 1, 2, 3, 4 } })
            {
                Show(() => new Logged(1, 2, 3).Where(x => x > 0).SequenceEqual(Traced(second)));
                Show(() => new Logged(1, 2, 3).Select(x => x).SequenceEqual(Traced(second), new Failing()));
                Show(() => new Logged(1, 2, 3).Where(x => x < 3 || Fail()).SequenceEqual(Traced(second)));
                Show(() => new[] { 1 }.Concat(new Logged(2, 3)).SequenceEqual(Traced(second)));
            }

            static bool Fail() => throw new InvalidOperationException();

            static IEnumerable<int> Traced(int[] values)
            {
                try
                {
                    foreach (var value in values)
                    {
                        yield return value;
                    }
                }
                finally
                {
                    Console.Write("second ");
                }
            }

            static void Show(Func<bool> compare)
            {
                try { Console.WriteLine(compare()); }
                catch (InvalidOperationException) { Console.WriteLine("failed"); }
            }

            sealed class Logged(params int[] values) : IEnumerable<int>
            {
                public IEnumerator<int> GetEnumerator()
                {
                    try
                    {
                        foreach (var value in values)
                        {
                            yield return value;
                        }
                    }
                    finally
                    {
                        Console.Write("first ");
                    }
                }

                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            }

            sealed class Failing : IEqualityComparer<int>
            {
                public bool Equals(int x, int y) => y == 9 ? throw new InvalidOperationException() : x == y;

                public int GetHashCode(int x) => x;
            }
            """;

        var result = Parity.Intercepted(source, left: ["Concat.SequenceEqual LinkOutsideUnitTable"]);

        Assert.Null(result.Failure);
    }

    [Fact]
    public void ASecondListThatShortensTheFirstWhenCountedIsComparedOverTheCountReadAgain()
    {
        const string source = """
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Collections.ObjectModel;
            using System.Linq;

            foreach (var left in new[] { 0, 1, 2, 3 })
            {
                var list = new List<int> { 1, 2, 3 };
                var second = new Shortening(list, left, new List<int> { 2, 3 });
                try { Console.WriteLine(list.Skip(1).SequenceEqual(second)); }
                catch (ArgumentOutOfRangeException e) { Console.WriteLine(e.ParamName); }
                try { Console.WriteLine(list.Skip(1).Take(2).SequenceEqual(second, EqualityComparer<int>.Default)); }
                catch (ArgumentOutOfRangeException e) { Console.WriteLine(e.ParamName); }
                Console.WriteLine(list.Count);
                var own = new Collection<int> { 1, 2, 3 };
                try { Console.WriteLine(own.Skip(1).SequenceEqual(new Shortening(own, left, new List<int> { 2, 3 }))); }
                catch (ArgumentOutOfRangeException e) { Console.WriteLine(e.ParamName); }
                Console.WriteLine(own.Count);
            }

            sealed class Shortening(IList<int> first, int left, List<int> items) : IList<int>
            {
                public int Count
                {
                    get
                    {
                        while (first.Count > left)
                        {
                            first.RemoveAt(first.Count - 1);
                        }

                        return items.Count;
                    }
                }

                public bool IsReadOnly => true;

                public int this[int index] { get => items[index]; set => throw new NotSupportedException(); }

                public int IndexOf(int item) => items.IndexOf(item);

                public bool Contains(int item) => items.Contains(item);

                public void CopyTo(int[] array, int arrayIndex) => items.CopyTo(array, arrayIndex);

                public IEnumerator<int> GetEnumerator() => items.GetEnumerator();

                IEnumerator IEnumerable.GetEnumerator() => items.GetEnumerator();

                public void Add(int item) => throw new NotSupportedException();

                public void Clear() => throw new NotSupportedException();

                public void Insert(int index, int item) => throw new NotSupportedException();

                public bool Remove(int item) => throw new NotSupportedException();

                public void RemoveAt(int index) => throw new NotSupportedException();
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
    }
}
