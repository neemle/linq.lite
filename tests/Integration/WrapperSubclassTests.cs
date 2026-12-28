using Xunit;

namespace LinqLite.Integration.Tests;

// A wrapper over a window of a List<T> subclass reads the subclass as System.Linq reads it, call for call, however
// many links stand before it.
public sealed class WrapperSubclassTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var list in new List<int>[] { new() { 1, 2, 3 }, new Own { 1, 2, 3 }, new Own { Shrinks = 3 } })
        {
            list.AddRange(list.Count == 0 ? new[] { 1, 2, 3 } : Array.Empty<int>());

            Row(() => list.Skip(1).Prepend(7).ElementAt(1));
            Row(() => list.Skip(1).Prepend(7).ElementAt(2));
            Row(() => list.Skip(1).Prepend(7).ElementAtOrDefault(1));
            Row(() => list.Skip(1).Prepend(7).ElementAtOrDefault(9));
            Row(() => list.Skip(1).Prepend(7).Select(x => x * 2).ElementAt(1));
            Row(() => list.Skip(1).Append(7).Append(8).Last());
            Row(() => list.Skip(1).Append(7).Append(8).LastOrDefault());
            Row(() => list.Take(2).Prepend(1).Append(2).Last());
        }

        static void Row(Func<int> go)
        {
            try { Console.WriteLine(go()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name); }
        }

        sealed class Own : List<int>, IList<int>
        {
            private int _asked;

            public int Shrinks { get; init; }

            int ICollection<int>.Count
            {
                get
                {
                    Console.Write("count ");
                    return ++_asked == Shrinks ? 0 : Count;
                }
            }

            int IList<int>.this[int index]
            {
                get
                {
                    Console.Write("at" + index + " ");
                    return this[index];
                }
                set => this[index] = value;
            }
        }
        """;

    // Plain adds nothing; Odd enumerates other elements than its indexer reads, and says when the indexer is asked.
    private const string Subclasses = """

        sealed class Plain : List<int>
        {
        }

        sealed class Odd : List<int>, IList<int>, IEnumerable<int>
        {
            int IList<int>.this[int index]
            {
                get
                {
                    Console.Write("at" + index + " ");
                    return this[index] + 100;
                }
                set => this[index] = value;
            }

            IEnumerator<int> IEnumerable<int>.GetEnumerator()
            {
                for (var index = 0; index < Count; index++)
                {
                    yield return this[index] + 1000;
                }
            }
        }
        """;

    private const string Declared = """
            List<int> plain = new Plain();
            plain.AddRange(a);
            List<int> odd = new Odd();
            odd.AddRange(a);

        """;

    // A null lambda or operand, a null source, and a link behind an empty Take, which hands on an empty array.
    private const string Refused = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        List<int>? none = null;
        Row(() => none!.Skip(1).Take(2).Append(7).ToArray());
        foreach (var source in new List<int>[] { new() { 1, 2, 3 }, new Plain { 1, 2, 3 } })
        {
            Row(() => source.Skip(1).Where((Func<int, bool>)null!).Append(7).ToArray());
            Row(() => source.Skip(1).Select((Func<int, int>)null!).Prepend(7).ToArray());
            Row(() => source.Take(0).Where((Func<int, bool>)null!).Append(7).ToArray());
            Row(() => source.Take(0).Select((Func<int, int>)null!).Prepend(7).ToArray());
            Row(() => source.Skip(1).Take(1).Concat((IEnumerable<int>)null!).ToArray());
            Row(() => source.Take(0).Skip(1).Concat((IEnumerable<int>)null!).ToArray());
        }

        static void Row(Func<int[]> go)
        {
            try { Console.WriteLine(string.Join(",", go())); }
            catch (ArgumentException e) { Console.WriteLine(e.GetType().Name + " " + e.ParamName); }
        }

        sealed class Plain : List<int>
        {
        }
        """;

    public static TheoryData<int, char> Prefixes => new()
    {
        { 2, 'A' },
        { 2, 'P' },
        { 2, 'C' },
        { 3, 'A' },
        { 3, 'P' },
        { 3, 'C' },
    };

    [Fact]
    public void TheCountAndTheIndexerOfASubclassAreAskedAsOftenAsSystemLinqAsksThem() => Parity.Intercepted(Program);

    // Every prefix of the length from Where, Select, Skip and Take that has a Skip or a Take.
    [Theory]
    [MemberData(nameof(Prefixes))]
    public void EveryLinkOfAPrefixWithACountReadsASubclassAsSystemLinqDoes(int length, char wrapper)
    {
        var chains = Enumerable.Range(0, length)
            .Aggregate(
                (IEnumerable<string>)[string.Empty],
                (prefixes, _) => prefixes.SelectMany(prefix => "WSKT".Select(link => prefix + link)))
            .Where(prefix => prefix.AsSpan().ContainsAny('K', 'T'))
            .Select(prefix => prefix + wrapper);

        AssertParity(chains);
    }

    // Behind an empty Take the links that follow find no carrier over a List<T> of its own type either.
    [Fact]
    public void ALinkBehindAnEmptyTakeAnswersAsSystemLinqDoes() => AssertParity(
        ["ZWA", "ZSA", "ZKA", "ZTP", "WZA", "SZP", "KZC", "TZA", "ZWSA", "ZSWC", "KZSA", "KZWP"]);

    [Fact]
    public void ANullArgumentBehindACountIsRefusedAsBySystemLinq() => Parity.Intercepted(
        Refused,
        left: ["Skip.Take.Concat.ToArray LinkOutsideUnitTable", "Take.Skip.Concat.ToArray LinkOutsideUnitTable"]);

    private static void AssertParity(IEnumerable<string> chains) => Parity.Intercepted(WrapperTracePrograms.Source(
        chains,
        ["ToArray()", "Count()"],
        ["list", "plain", "odd"],
        Declared,
        Subclasses));
}
