using Xunit;

namespace LinqLite.Integration.Tests;

// ToHashSet, ToDictionary and SequenceEqual over Range and Repeat, bare, narrowed, selected and filtered.
public sealed class GeneratedRootTerminalTests
{
    private static readonly string[] Chains =
    [
        string.Empty,
        ".Skip(1)",
        ".Skip(99)",
        ".Skip(1).Take(3)",
        ".Select(x => T.S(x))",
        ".Select(x => T.S(x)).Skip(1)",
        ".Where(x => T.W(x))",
    ];

    private static readonly string[] Terminals =
    [
        "ToHashSet()",
        "ToHashSet(T.C)",
        "ToDictionary(x => T.K(x))",
        "ToDictionary(x => x, x => T.S(x))",
        "ToDictionary(x => T.K(x), x => T.S(x), T.C)",
        "SequenceEqual(T.Y(new[] { 7 }))",
        "SequenceEqual(T.Y(new[] { 7, 7 }), T.C)",
        "SequenceEqual(new[] { 4, 5, 6 })",
        "SequenceEqual(new List<int> { -2, -1, 0, 1, 2, 3, 4, 5, 6 }, T.C)",
        "SequenceEqual(new HashSet<int> { 7 })",
        "SequenceEqual(Array.Empty<int>())",
    ];

    [Theory]
    [InlineData("Enumerable.Range(3, 0)")]
    [InlineData("Enumerable.Range(7, 1)")]
    [InlineData("Enumerable.Range(-2, 9)")]
    [InlineData("Enumerable.Repeat(7, 0)")]
    [InlineData("Enumerable.Repeat(7, 1)")]
    [InlineData("Enumerable.Repeat(7, 9)")]
    public void EveryAnswerCapacityAndCallIsTheOneOfSystemLinq(string root)
    {
        var sites = (from chain in Chains
                     from terminal in Terminals
                     select root + chain + "." + terminal).ToArray();

        var result = Parity.Intercepted(TracedSites.Calls(sites));

        Assert.Null(result.Failure);
        Assert.Equal(sites.Sum(Parity.Links), Parity.InterceptorCount(result));
    }

    [Fact]
    public void SparseSetsPairElementsRefusedArgumentsAndGenericSitesAreTheOnesOfSystemLinq()
    {
        const string source = """
            using System;
            using System.Collections;
            using System.Collections.Generic;
            using System.Linq;

            Func<int, int> none = null!;
            Show(() => Enumerable.Range(0, 200).ToHashSet(new Same()));
            Show(() => Enumerable.Repeat(1, 200).ToHashSet());
            Show(() => Enumerable.Repeat("a", 5).ToHashSet(StringComparer.OrdinalIgnoreCase));
            Show(() => Enumerable.Repeat(new KeyValuePair<string, int>("a", 1), 0).ToDictionary());
            Show(() => Enumerable.Repeat(new KeyValuePair<string, int>("a", 1), 1).ToDictionary());
            Show(() => Enumerable.Repeat(new KeyValuePair<string, int>("a", 1), 2).ToDictionary());
            Show(() => Enumerable.Repeat(("a", 1), 1).ToDictionary(StringComparer.OrdinalIgnoreCase));
            Show(() => Enumerable.Repeat(("a", 1), 2).ToDictionary());
            Show(() => Enumerable.Repeat((string)null!, 2).ToDictionary(x => x));
            Show(() => Enumerable.Range(0, 3).ToDictionary(none));
            Show(() => Enumerable.Range(0, 0).ToDictionary(x => x, none));
            Show(() => Enumerable.Range(0, 3).SequenceEqual((IEnumerable<int>)null!));
            Show(() => Enumerable.Range(0, -1).ToHashSet());
            Show(() => Enumerable.Repeat("b", -1).SequenceEqual((IEnumerable<string>)null!));
            Show(() => Enumerable.Range(0, 3).SequenceEqual(new Read(new[] { 0, 1, 2 })));
            Show(() => Enumerable.Range(0, 3).SequenceEqual(new Read(new[] { 0, 9, 2 })));
            Show(() => Enumerable.Repeat(4, 2).SequenceEqual(new Read(new[] { 4, 4, 4 })));
            Run("c");
            Run(5);

            void Run<TValue>(TValue value)
                where TValue : notnull
            {
                Show(() => Enumerable.Repeat(value, 3).ToHashSet());
                Show(() => Enumerable.Repeat(value, 1).ToDictionary(x => x));
                Show(() => Enumerable.Repeat(value, 2).SequenceEqual(new[] { value, value }));
            }

            static void Show<TResult>(Func<TResult> make)
            {
                try
                {
                    Console.WriteLine(Text(make()!));
                }
                catch (ArgumentException e)
                {
                    Console.WriteLine(e.GetType().Name + " " + e.ParamName);
                }
            }

            static string Text(object value) => value switch
            {
                HashSet<int> set => string.Join(",", set) + " of " + set.EnsureCapacity(0),
                HashSet<string> set => string.Join(",", set) + " of " + set.EnsureCapacity(0),
                Dictionary<string, int> map => string.Join(",", map) + " of " + map.EnsureCapacity(0),
                _ => value.ToString()!,
            };

            sealed class Same : IEqualityComparer<int>
            {
                public bool Equals(int x, int y) => true;

                public int GetHashCode(int x) => 0;
            }

            sealed class Read(int[] items) : IList<int>
            {
                public int Count
                {
                    get
                    {
                        Console.WriteLine("count");
                        return items.Length;
                    }
                }

                public bool IsReadOnly => true;

                public int this[int index]
                {
                    get
                    {
                        Console.WriteLine("at " + index);
                        return items[index];
                    }
                    set => throw new NotSupportedException();
                }

                public int IndexOf(int item) => throw new NotSupportedException();

                public bool Contains(int item) => throw new NotSupportedException();

                public void CopyTo(int[] array, int arrayIndex) => throw new NotSupportedException();

                public IEnumerator<int> GetEnumerator() => throw new NotSupportedException();

                IEnumerator IEnumerable.GetEnumerator() => throw new NotSupportedException();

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
