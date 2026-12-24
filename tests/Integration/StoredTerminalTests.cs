using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class StoredTerminalTests
{
    private static readonly string[] Terminals =
    [
        "ElementAt(^1)",
        "ElementAt(^0)",
        "ElementAt(^4)",
        "ElementAt((Index)1)",
        "ElementAtOrDefault(^1)",
        "ElementAtOrDefault(^9)",
        "ElementAtOrDefault((Index)9)",
        "ToHashSet()",
        "ToHashSet(T.C)",
        "ToHashSet((IEqualityComparer<int>?)null)",
        "ToDictionary(x => T.K(x))",
        "ToDictionary(x => T.K(x), x => T.S(x))",
        "ToDictionary(x => T.K(x), T.C)",
        "ToDictionary(x => T.K(x), x => T.S(x), T.C)",
        "SequenceEqual(T.Y(values))",
        "SequenceEqual(T.Y(values), T.C)",
        "SequenceEqual(values)",
        "SequenceEqual(new List<int>(values), T.C)",
        "SequenceEqual(new HashSet<int>(values))",
        "SequenceEqual(new[] { 4 }, T.C)",
        "SequenceEqual(Array.Empty<int>())",
    ];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ABareArrayOrListAnswersAsSystemLinqDoes(bool overList)
    {
        var sites = Terminals.Select(terminal => "." + terminal).ToArray();

        var result = Parity.Intercepted(TracedSites.Source(overList, sites));

        Assert.Null(result.Failure);
        Assert.Equal(sites.Length, Parity.InterceptorCount(result));
        Assert.DoesNotContain(
            result.GeneratedSources, text => text.Contains("IsSizeOptimized", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AChainRunsThroughAsEnumerable(bool overList)
    {
        var sites = new[]
        {
            ".Where(x => T.W(x)).AsEnumerable().Select(x => T.S(x)).ToArray()",
            ".Select(x => T.S(x)).AsEnumerable().AsEnumerable().Where(x => T.W(x)).Count()",
            ".Skip(1).AsEnumerable().First()",
        };

        var result = Parity.Intercepted(TracedSites.Source(overList, sites));

        Assert.Null(result.Failure);
        Assert.Equal(8, Parity.InterceptorCount(result));
    }

    [Fact]
    public void NullArgumentsChangedListsAndOtherElementTypesAreTreatedAsSystemLinqTreatsThem()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            int[] none = null!;
            var words = new[] { "b", "a", "c" };
            var list = new List<string>(words);
            Try(() => none.SequenceEqual(new[] { 1 }));
            Try(() => words.SequenceEqual((IEnumerable<string>)null!));
            Try(() => none.ToHashSet());
            Try(() => none.ElementAt(^1));
            Try(() => words.ToDictionary((Func<string, string>)null!));
            Try(() => words.ToDictionary(x => x, (Func<string, int>)null!));
            Try(() => list.ToDictionary(x => { list.Add(x); return x; }).Count);
            Try(() => new[] { "a", "a" }.ToDictionary(x => x).Count);
            object[] viewed = new string[] { "x", "y" };
            Try(() => viewed.SequenceEqual(new object[] { "x", "y" }));
            Try(() => viewed.ToHashSet().Count);
            var pairs = new[] { new KeyValuePair<string, int>("k", 1) };
            var tuples = new List<(string, int)> { ("k", 2) };
            Try(() => pairs.ToDictionary()["k"]);
            Try(() => tuples.ToDictionary(StringComparer.OrdinalIgnoreCase)["K"]);
            Run(words, new[] { "B", "A", "C" }, StringComparer.OrdinalIgnoreCase);
            Run(new[] { 1, 2, 3 }, new[] { 1, 2, 3 }, null);

            static void Run<T>(T[] source, T[] second, IEqualityComparer<T>? comparer)
            {
                var list = new List<T>(source);
                Console.WriteLine(source.SequenceEqual(second, comparer));
                Console.WriteLine(list.SequenceEqual(second));
                Console.WriteLine(source.ToHashSet(comparer).Count + list.ToHashSet().Count);
                Console.WriteLine(source.ElementAt(^1));
                Console.WriteLine(list.ElementAtOrDefault(^9));
            }

            static void Try<TResult>(Func<TResult> call)
            {
                try { Console.WriteLine(call()); }
                catch (ArgumentException e) { Console.WriteLine(e.GetType().Name + " " + e.ParamName); }
                catch (InvalidOperationException e) { Console.WriteLine(e.GetType().Name); }
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
    }
}
