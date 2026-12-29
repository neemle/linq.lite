using System.Globalization;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

// A skip-take asks a Distinct for the element at a place, and at place zero for its first, which makes no set and
// asks for no hash code; a Skip of nothing hands the Distinct on as it is. ElementAt behind a Distinct and Skips
// alone has no unit and stays on System.Linq.
public sealed class DistinctPlaceTests
{
    private const string Locals = """
        Key[] keys = { new(1), new(1), new(2), new(3), new(2) };
        List<Key> held = new(keys);
        Key[] nokeys = new Key[0];
        int zero = 0, one = 1, two = 2;

        """;

    private const string Types = """

        sealed class Key(int value)
        {
            public int Value => value;
            public override int GetHashCode() { Console.Write("h" + value + " "); return value % 2; }
            public override bool Equals(object? other)
            {
                Console.Write("e" + value + ((Key)other!).Value + " ");
                return other is Key key && key.Value == value;
            }
            public override string ToString() => "k" + value;
        }

        sealed class Logged : System.Collections.Generic.IEqualityComparer<int>
        {
            public bool Equals(int x, int y)
            {
                Console.Write("e" + x + y + " ");
                return x % 3 == y % 3;
            }

            public int GetHashCode(int value)
            {
                Console.Write("h" + value + " ");
                return value % 3;
            }
        }

        """;

    private static readonly string[] Windows =
    [
        ".Take(3)", ".Take(one)", ".Take(zero)", ".Skip(0)", ".Skip(-1)", ".Skip(zero)", ".Skip(one)", ".Skip(two)",
        ".Skip(zero).Take(3)", ".Skip(one).Take(3)", ".Take(3).Skip(zero)", ".Take(3).Skip(one)",
        ".Skip(zero).Skip(zero)", ".Skip(zero).Skip(one)", ".Take(3).Take(2)", ".Distinct().Take(two)",
        ".Distinct().Skip(zero)",
    ];

    private static readonly string[] Ends =
    [
        ".First()", ".FirstOrDefault()", ".Any()", ".ElementAt(0)", ".ElementAtOrDefault(0)", ".ElementAt(zero)",
        ".ElementAtOrDefault(one)",
    ];

    [Theory]
    [InlineData("keys.Distinct()")]
    [InlineData("held.Distinct()")]
    [InlineData("nokeys.Distinct()")]
    [InlineData("keys.Where(k => k.Value > 0).Distinct()")]
    [InlineData("held.Select(k => k).Distinct()")]
    [InlineData("keys.Skip(one).Distinct()")]
    [InlineData("a.Distinct(new Logged())")]
    [InlineData("l.Where(p).Distinct(new Logged())")]
    public void AFirstElementBehindASkipOrATakeIsReadAsSystemLinqReadsIt(string source)
    {
        var chains = Windows.SelectMany(window => Ends.Select(end => source + window + end));
        var program = LaterOperatorPrograms.Wrap(chains, Locals) + Types;

        var left = Windows.Where(window => !window.Contains("Take", StringComparison.Ordinal))
            .SelectMany(window => Ends.Where(end => end.StartsWith(".ElementAt", StringComparison.Ordinal))
                .Select(end => Parity.Left(source + window + end, "LinkOutsideUnitTable")));

        var generated = Parity.Intercepted(program, left: [.. left]);
        var optimised = Harness.Run(program, OptimizationLevel.Release);

        Parity.AssertSame(Harness.Classic(program), optimised);
        Assert.True(Parity.InterceptorCount(generated) > Windows.Length * Ends.Length);
        Assert.Equal(Parity.InterceptorCount(generated), Parity.InterceptorCount(optimised));
    }

    // DistinctIterator.Contains asks its source where it has no comparer, and a Skip of nothing is that Distinct.
    [Fact]
    public void ContainsBehindASkipOfNothingComparesAsSystemLinqDoes()
    {
        string[] chains =
        [
            "keys.Distinct().Skip(0).Contains(keys[3])", "keys.Distinct().Skip(zero).Contains(new Key(9))",
            "held.Distinct().Skip(zero).Contains(keys[3])", "keys.Distinct().Skip(two).Contains(keys[3])",
            "keys.Distinct().Skip(zero).Skip(zero).Contains(keys[3])", "keys.Distinct().Take(3).Contains(keys[3])",
            "keys.Distinct().Distinct().Skip(zero).Contains(keys[3])", "keys.Distinct().Skip(one).Contains(keys[3])",
            "a.Distinct(new Logged()).Skip(zero).Contains(5)", "a.Distinct(new Logged()).Skip(zero).Contains(9)",
            "a.Distinct(new Logged()).Skip(one).Contains(5)",
            "l.Where(p).Distinct(new Logged()).Skip(zero).Contains(4)",
        ];
        var program = LaterOperatorPrograms.Wrap(chains, Locals) + Types;

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(program, "Distinct");
    }

    // A comparer that is null at run time is no comparer: DistinctIterator.Contains asks its source. One that is not
    // null makes the set, also where a Distinct in front of it has none.
    [Fact]
    public void ContainsBehindASkipOfNothingAsksTheSourceWhereTheComparerIsNullAtRunTime()
    {
        const string comparers = """
            IEqualityComparer<Key>? unset = null;
            IEqualityComparer<Key>? chosen = EqualityComparer<Key>.Default;

            """;
        string[] chains =
        [
            "keys.Distinct(unset).Skip(zero).Contains(keys[3])", "keys.Distinct(unset).Skip(0).Contains(new Key(9))",
            "held.Distinct(unset).Skip(zero).Contains(keys[3])", "keys.Distinct(unset).Skip(one).Contains(keys[3])",
            "keys.Distinct(chosen).Skip(zero).Contains(keys[3])", "keys.Distinct(unset).Skip(two).Contains(keys[3])",
            "keys.Distinct().Distinct(unset).Skip(zero).Contains(keys[3])",
            "keys.Distinct(unset).Distinct().Skip(zero).Contains(keys[3])",
            "keys.Distinct(chosen).Distinct(unset).Skip(zero).Contains(keys[3])",
            "keys.Distinct(unset).Distinct(chosen).Skip(zero).Contains(keys[3])",
            "keys.Distinct(unset).Distinct(unset).Skip(zero).Contains(keys[3])",
        ];
        var program = LaterOperatorPrograms.Wrap(chains, Locals + comparers) + Types;
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(program, "Distinct");
    }

    private const string Measured = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = new int[1000];
        for (var i = 0; i < a.Length; i++) a[i] = i;
        List<int> l = new(a);
        int zero = a[0], one = a[1];
        CHAINS

        static class M
        {
            public static void Run(Func<int> chain)
            {
                chain();
                chain();
                var before = GC.GetAllocatedBytesForCurrentThread();
                var answer = chain();
                Console.WriteLine(answer + " " + (GC.GetAllocatedBytesForCurrentThread() - before));
            }
        }
        """;

    // DistinctIterator makes its set from its source, which sizes it once where the source knows its count: an
    // array, a list or a window of one. A set that grows from seven places takes near three times the bytes.
    [Theory]
    [InlineData("a.Distinct().Skip(zero).ToArray().Length")]
    [InlineData("l.Distinct().Skip(zero).ToList().Count")]
    [InlineData("a.Distinct().Skip(zero).Count()")]
    [InlineData("a.Distinct().Skip(-1).Skip(zero).ToArray().Length")]
    [InlineData("a.Distinct().Skip(one).Count()")]
    [InlineData("l.Distinct().Skip(one).Take(5000).Count()")]
    [InlineData("a.Skip(one).Distinct().ToArray().Length")]
    [InlineData("l.Skip(one).Distinct().ToList().Count")]
    [InlineData("a.Take(500).Distinct().Count()")]
    [InlineData("l.Skip(one).Take(700).Distinct().ToArray().Length")]
    [InlineData("a.Skip(one).Distinct().Skip(zero).ToArray().Length")]
    [InlineData("a.Take(3).Skip(5).Distinct().ToArray().Length")]
    [InlineData("a.Skip(5000).Distinct().Count()")]
    [InlineData("a.Distinct((IEqualityComparer<int>?)null).Skip(zero).Contains(999) ? 1 : 0")]
    public void ASetOverASourceThatKnowsItsCountTakesNoMoreBytesThanSystemLinqs(string chain)
    {
        var program = Measured.Replace("CHAINS", "M.Run(() => " + chain + ");", StringComparison.Ordinal);

        var classic = Harness.Classic(program);
        var generated = Harness.Run(program);
        var (theirs, ours) = (classic.Output.Split(' '), generated.Output.Split(' '));

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.True(Parity.InterceptorCount(generated) > 1, chain);
        Assert.Equal(theirs[0], ours[0]);
        Assert.True(long.Parse(ours[1], Culture) <= long.Parse(theirs[1], Culture), ours[1] + " > " + theirs[1]);
    }

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
}
