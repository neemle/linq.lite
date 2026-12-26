using Xunit;

namespace LinqLite.Integration.Tests;

// The limit exit, the dead Skip, the empty collapse and the overflow of the two indices of a skip-take, with every
// lambda call traced and compared with System.Linq.
public sealed class SkipTakeEdgeTests
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n"
        + "using System.Text;\n\n";

    private const string Runner = """
        static class T
        {
            public static readonly StringBuilder Trace = new();

            public static void Write<R>(Func<R> go)
            {
                Trace.Clear();
                string outcome;
                try { outcome = "= " + go(); }
                catch (Exception e) { outcome = "! " + e.GetType().Name + " " + (e as ArgumentException)?.ParamName; }
                Console.WriteLine(outcome + Trace);
            }
        }
        """;

    // Every lambda throws once the element that fills the limit has passed, and the later Where refuses that one.
    private const string Limit = Header + """
        int[] array = { 1, 2, 3, 4, 5, 6 };
        List<int> list = new(array);

        T.Write(() => array.Where(W.Upto).Take(3).Count());
        T.Write(() => array.Where(W.Upto).Take(3).Sum());
        T.Write(() => array.Where(W.Upto).Take(3).Last());
        T.Write(() => array.Where(W.Upto).Take(3).Last(x => x > 0));
        T.Write(() => array.Where(W.Upto).Take(3).Single(x => x > 9));
        T.Write(() => array.Where(W.Upto).Take(3).All(x => x > 0));
        T.Write(() => array.Where(W.Upto).Take(3).Max());
        T.Write(() => array.Where(W.Upto).Take(3).Contains(9));
        T.Write(() => array.Where(W.Upto).Take(3).Aggregate((t, x) => t * 10 + x));
        T.Write(() => string.Join(",", array.Where(W.Upto).Skip(1).Take(2).ToArray()));
        T.Write(() => string.Join(",", list.Where(W.Upto).Take(3).ToList()));
        T.Write(() => list.Where(W.Upto).Skip(2).Take(1).Count());
        T.Write(() => list.Where(W.Upto).Take(3).Where(x => x < 3).Count());
        T.Write(() => list.Where(W.Upto).Take(3).Where(x => x < 3).Last());
        T.Write(() => array.Where(W.Upto).Take(3).Where(x => x < 3).Sum());
        T.Write(() => array.Where(x => x > 0).Select(W.Shown).Take(3).Sum());
        T.Write(() => string.Join(",", list.Where(x => x > 0).Select(W.Shown).Take(3).Where(x => x < 30).ToList()));
        T.Write(() => list.Where(x => x > 0).Select(W.Shown).Skip(2).Take(1).Count());
        T.Write(() => array.Where(W.Upto).Take(3).First());
        T.Write(() => array.Where(W.Upto).Skip(1).Take(2).ElementAt(1));
        T.Write(() => array.Where(W.Upto).Skip(1).Take(2).ElementAt(2));
        T.Write(() => list.Where(W.Upto).Take(3).Any());
        T.Write(() => list.Where(x => x > 0).Select(W.Shown).Skip(1).Take(2).ElementAtOrDefault(1));
        T.Write(() => array.Where(W.Upto).Take(3).Where(x => x > 0).Take(9).Sum());
        T.Write(() => array.Where(x => x > 0).Take(9).Where(W.Upto).Take(3).Sum());
        T.Write(() => list.Where(W.Upto).Take(3).Where(x => x > 1).Skip(1).Take(5).Last());
        T.Write(() => list.Where(x => x > 0).Take(9).Where(W.Upto).Take(3).Count());
        T.Write(() => string.Join(",", array.Where(x => x > 0).Take(9).Where(W.Upto).Take(3).ToArray()));
        T.Write(() => string.Join(",", list.Where(W.Upto).Take(3).Where(x => x > 0).Take(9).ToArray()));
        T.Write(() => array.Where(W.Upto).Take(3).Where(x => x > 0).Take(9).ElementAt(2));
        T.Write(() => list.Where(x => x > 0).Take(9).Where(W.Upto).Take(3).First());
        T.Write(() => array.Select(W.Shown).Where(x => x > 0).Take(3).Sum());
        T.Write(() => string.Join(",", list.Select(W.Shown).Where(x => x > 0).Skip(1).Take(2).ToList()));
        T.Write(() => array.Skip(0).Where(W.Upto).Take(3).Count());
        T.Write(() => list.Select(x => x).Skip(0).Where(W.Upto).Take(3).Max());

        static class W
        {
            public static bool Upto(int x)
            {
                T.Trace.Append(" w").Append(x);
                return x <= 3 ? true : throw new NotSupportedException("read past the limit at " + x);
            }

            public static int Shown(int x)
            {
                T.Trace.Append(" s").Append(x);
                return x <= 3 ? x * 10 : throw new NotSupportedException("shown past the limit at " + x);
            }
        }


        """ + Runner;

    // A Skip of zero or less is no link: Last scans from the end, a trailing selector runs once, as without it.
    private const string Dead = Header + """
        int[] array = { 1, 2, 3, 4 };
        List<int> list = new(array);

        foreach (var skip in new[] { int.MinValue, -1, 0, 1, 2, 9 })
        {
            foreach (var again in new[] { -1, 0, 1 })
            {
                T.Write(() => array.Where(W.P).Skip(skip).Last());
                T.Write(() => list.Where(W.P).Skip(skip).LastOrDefault());
                T.Write(() => array.Where(W.P).Select(W.S).Skip(skip).Last());
                T.Write(() => list.Where(W.P).Select(W.S).Skip(skip).Skip(again).Last());
                T.Write(() => list.Where(W.P).Skip(skip).Skip(again).Count());
                T.Write(() => list.Where(W.P).Select(W.S).Skip(skip).Skip(again).Count());
                T.Write(() => list.Where(W.P).Skip(skip).Skip(again).First());
                T.Write(() => array.Where(W.P).Skip(skip).Skip(again).Any());
                T.Write(() => string.Join(",", list.Where(W.P).Select(W.S).Skip(skip).ToArray()));
                T.Write(() => string.Join(",", array.Where(W.P).Skip(skip).Where(W.Q).ToList()));
                T.Write(() => list.Where(W.P).Skip(skip).Where(W.Q).Skip(0).Count());
            }
        }

        static class W
        {
            public static bool P(int x)
            {
                T.Trace.Append(" p").Append(x);
                return true;
            }

            public static bool Q(int x)
            {
                T.Trace.Append(" q").Append(x);
                return x > 1;
            }

            public static int S(int x)
            {
                T.Trace.Append(" s").Append(x);
                return x * 10;
            }
        }


        """;

    private const string Twice = Header + """
        int[] array = { 1, 2, 3, 4 };
        List<int> list = new(array);
        var counts = new[] { int.MinValue, -1, 0, 1, 9 };

        foreach (var a in counts)
        {
            foreach (var b in counts)
            {
                T.Write(() => array.Where(W.P).Skip(a).Where(W.Q).Skip(b).Count());
                T.Write(() => list.Where(W.P).Skip(a).Where(W.Q).Skip(b).Last());
                T.Write(() => list.Where(W.P).Skip(a).Where(W.Q).Skip(b).First());
                T.Write(() => array.Where(W.P).Skip(a).Where(W.Q).Skip(b).ElementAt(1));
                T.Write(() => string.Join(",", list.Where(W.P).Skip(a).Where(W.Q).Skip(b).ToArray()));
                T.Write(() => array.Where(W.P).Skip(a).Where(W.Q).Skip(b).Any(W.Q));
                T.Write(() => list.Select(W.S).Skip(a).Where(W.Q).Skip(b).Count());
                T.Write(() => list.Select(W.S).Skip(a).Where(W.Q).Skip(b).Last());
                T.Write(() => list.Select(W.S).Skip(a).Where(W.Q).Skip(b).First());
                T.Write(() => list.Select(W.S).Skip(a).Where(W.Q).Skip(b).ElementAt(1));
                T.Write(() => string.Join(",", list.Select(W.S).Skip(a).Where(W.Q).Skip(b).ToArray()));
                T.Write(() => list.Select(W.S).Skip(a).Where(W.Q).Skip(b).Any(W.Q));
                T.Write(() => list.Select(W.S).Skip(a).Where(W.Q).Take(b).Sum());
                T.Write(() => array.Select(W.S).Skip(a).Where(W.Q).Skip(b).Max());
                T.Write(() => array.Skip(a).Where(W.Q).Skip(b).LastOrDefault());
                T.Write(() => array.Where(W.P).Take(b).Where(W.Q).Skip(a).ElementAtOrDefault(0));
                T.Write(() => G.Counted(array, W.Q, a, b));
                T.Write(() => G.Last(list, a, b));
            }
        }

        static class G
        {
            public static int Counted<T>(T[] s, Func<T, bool> q, int a, int b) => s.Where(q).Skip(a).Where(q)
                .Skip(b).Count();

            public static T? Last<T>(List<T> s, int a, int b) => s.Select(x => x).Skip(a).Where(x => x != null)
                .Take(b).LastOrDefault();
        }

        static class W
        {
            public static bool P(int x)
            {
                T.Trace.Append(" p").Append(x);
                return true;
            }

            public static bool Q(int x)
            {
                T.Trace.Append(" q").Append(x);
                return x > 1 && x != 20;
            }

            public static int S(int x)
            {
                T.Trace.Append(" s").Append(x);
                return x * 10;
            }
        }


        """ + Runner;

    // Take of zero or less, and a Skip past a bounded end, read nothing: each lambda throws if it is reached.
    private const string Collapsed = Header + """
        int[] array = { 1, 2, 3 };
        List<int> list = new(array);

        foreach (var none in new[] { int.MinValue, -1, 0 })
        {
            T.Write(() => array.Where(W.Never).Take(none).Count());
            T.Write(() => list.Where(W.Never).Take(none).First());
            T.Write(() => list.Where(W.Never).Take(2).Take(none).Sum());
            T.Write(() => array.Where(W.Never).Take(none).Skip(1).Last());
            T.Write(() => list.Where(W.Never).Take(none).Where(W.Never).Single());
            T.Write(() => string.Join(",", list.Where(W.Never).Skip(1).Take(none).Select(x => x).ToList()));
            T.Write(() => array.Where(W.Never).Select(W.Shown).Take(none).ElementAt(0));
            T.Write(() => array.Where(x => x > 0).Take(2).Where(W.Never).Take(none).Sum());
            T.Write(() => list.Select(x => x).Where(W.Never).Take(none).Count());
            T.Write(() => list.Skip(1).Where(W.Never).Take(none).Last());
        }

        foreach (var past in new[] { 2, 3, int.MaxValue })
        {
            T.Write(() => array.Where(W.Never).Take(2).Skip(past).Count());
            T.Write(() => list.Where(W.Never).Take(2).Skip(past).Last());
            T.Write(() => list.Where(W.Never).Skip(1).Take(2).Skip(past).Max());
            T.Write(() => string.Join(",", array.Where(W.Never).Select(W.Shown).Take(2).Skip(past).ToArray()));
            T.Write(() => list.Where(W.Never).Take(1).Skip(past).Take(1).Where(W.Never).FirstOrDefault());
            T.Write(() => list.Where(x => x > 0).Where(x => x > 0).Take(2).Where(W.Never).Take(2).Skip(past).Count());
            T.Write(() => array.Select(x => x).Where(W.Never).Take(2).Skip(past).Sum());
        }

        foreach (var source in new[] { new int[0], new[] { 1, 2, 3 } })
        {
            foreach (var count in new[] { -1, 0, 1, 9 })
            {
                T.Write(() => source.Where((Func<int, bool>)null!).Skip(count).Count());
                T.Write(() => source.Where(x => x > 0).Skip(count).Where((Func<int, bool>)null!).Count());
                T.Write(() => source.Where(x => x > 0).Take(count).Count((Func<int, bool>)null!));
                T.Write(() => source.Where(x => x > 0).Take(count).Skip(count).First((Func<int, bool>)null!));
                T.Write(() => new List<int>(source).Where(x => x > 0).Select((Func<int, int>)null!).Skip(count).Sum());
                T.Write(() => new List<int>(source).Where(x => x > 0).Skip(count).Last((Func<int, bool>)null!));
                T.Write(() => source.Where(x => x > 0).Skip(count).Aggregate((Func<int, int, int>)null!));
                T.Write(() => source.Where(x => x > 0).Take(count).Where(x => x > 0).Skip(count)
                    .Count((Func<int, bool>)null!));
                T.Write(() => source.Select(x => x).Where(x => x > 0).Skip(count).Where((Func<int, bool>)null!).Sum());
            }
        }

        T.Write(() => ((int[])null!).Where(x => x > 0).Skip(1).Count());
        T.Write(() => ((List<int>)null!).Where(x => x > 0).Take(0).ToList());

        static class W
        {
            public static bool Never(int x) => throw new NotSupportedException("read " + x);

            public static int Shown(int x) => throw new NotSupportedException("shown " + x);
        }


        """ + Runner;

    // Sums of counts above int.MaxValue: the reference nests a second iterator, the two long indices do not wrap.
    private const string Overflow = Header + """
        int[] array = { 1, 2, 3, 4 };
        List<int> list = new(array);
        const int Most = int.MaxValue;

        foreach (var (a, b) in new[] { (Most, Most), (Most, 1), (1, Most), (50, Most), (Most, Most - 1) })
        {
            T.Write(() => array.Where(W.P).Skip(a).Skip(b).Count());
            T.Write(() => list.Where(W.P).Skip(a).Skip(b).First());
            T.Write(() => array.Where(W.P).Skip(a).Skip(b).ElementAt(1));
            T.Write(() => list.Where(W.P).Skip(a).Skip(b).Skip(a).Any());
            T.Write(() => array.Where(W.P).Skip(a).Take(b).Count());
            T.Write(() => list.Where(W.P).Skip(a).Take(b).FirstOrDefault());
            T.Write(() => list.Where(W.P).Skip(a).Take(b).ElementAtOrDefault(Most));
            T.Write(() => array.Where(W.P).Skip(a).Take(b).ElementAt(0));
            T.Write(() => array.Where(W.P).Skip(a).Take(b).ElementAt(1));
            T.Write(() => list.Where(W.P).Skip(a).Skip(b).Take(3).ElementAt(2));
            T.Write(() => list.Where(W.P).Skip(a).Skip(b).Take(3).Count());
            T.Write(() => array.Where(W.P).Skip(a).Take(b).Skip(a).Sum());
            T.Write(() => array.Where(W.P).Take(b).Skip(a).Take(b).Last());
            T.Write(() => string.Join(",", list.Where(W.P).Skip(a).Take(b).Skip(1).Take(b).ToList()));
            T.Write(() => list.Where(W.P).Skip(a).Take(b).Where(W.P).Count());
            T.Write(() => array.Select(x => x).Where(W.P).Skip(a).Skip(b).Count());
            T.Write(() => list.Select(x => x).Where(W.P).Skip(a).Take(b).ElementAt(0));
            T.Write(() => list.Select(x => x).Where(W.P).Take(b).Skip(a).Take(b).Count());
            T.Write(() => array.Skip(1).Where(W.P).Skip(a).Skip(b).First());
            T.Write(() => list.Where(W.P).Skip(1).Where(W.P).Skip(a).Skip(b).Count());
            T.Write(() => list.Where(W.P).Skip(1).Where(W.P).Skip(a).Take(b).ElementAt(0));
            T.Write(() => array.Select(x => x).Skip(1).Where(W.P).Take(b).Skip(a).Sum());
            T.Write(() => list.Where(W.P).Select(x => x).Skip(a).Take(b).Where(W.P).Skip(a).Take(b).LastOrDefault());
        }

        static class W
        {
            public static bool P(int x)
            {
                T.Trace.Append(" p").Append(x);
                return true;
            }
        }


        """ + Runner;

    // System.Linq enumerates this collection, so it skips the whole long sum, for an indexed terminal as well.
    private const string Enumerated = Header + """
        using System.Collections;

        int[] array = { 1, 2, 3, 4 };
        var three = new Three();
        const int Most = int.MaxValue;

        foreach (var (a, b) in new[] { (Most, Most), (Most, 1), (50, Most), (2, Most - 1), (1, 1) })
        {
            T.Write(() => three.Skip(a).Skip(b).Any());
            T.Write(() => three.Skip(a).Skip(b).First());
            T.Write(() => three.Skip(a).Skip(b).FirstOrDefault());
            T.Write(() => three.Skip(a).Skip(b).ElementAt(0));
            T.Write(() => three.Skip(a).Skip(b).ElementAtOrDefault(5));
            T.Write(() => three.Skip(a).Skip(b).Sum());
            T.Write(() => three.Skip(a).Skip(b).Count());
            T.Write(() => three.Skip(a).Skip(b).Skip(a).Any());
            T.Write(() => three.Skip(a).Skip(b).Skip(a).ElementAtOrDefault(1));
            T.Write(() => three.Skip(a).Take(b).ElementAtOrDefault(Most));
            T.Write(() => three.Skip(a).Skip(b).Take(3).ElementAt(2));
            T.Write(() => three.Skip(a).ElementAt(5));
            T.Write(() => three.Skip(a).ElementAtOrDefault(Most));
            T.Write(() => array.Where(W.P).Take(^3..).Skip(a).Skip(b).First());
            T.Write(() => array.Where(W.P).Take(^3..).Skip(a).Skip(b).Any());
            T.Write(() => array.Where(W.P).Take(^3..).Skip(a).ElementAtOrDefault(Most));
            T.Write(() => array.Where(W.P).Take(1..^1).Skip(a).Skip(b).FirstOrDefault());
            T.Write(() => array.Select(x => x).Take(^3..).Skip(a).Skip(b).Any());
            T.Write(() => three.Skip(a).Skip(b).Take(3).Last());
        }

        sealed class Three : IEnumerable<int>
        {
            public IEnumerator<int> GetEnumerator()
            {
                T.Trace.Append(" g");
                return new Walk();
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            private sealed class Walk : IEnumerator<int>
            {
                public int Current { get; private set; }

                object IEnumerator.Current => Current;

                public bool MoveNext()
                {
                    T.Trace.Append(" m");
                    if (Current == 3)
                    {
                        return false;
                    }

                    Current++;
                    return true;
                }

                public void Reset() => throw new NotSupportedException();

                public void Dispose() => T.Trace.Append(" d");
            }
        }

        static class W
        {
            public static bool P(int x)
            {
                T.Trace.Append(" p").Append(x);
                return true;
            }
        }


        """ + Runner;

    // Only a source of more than int.MaxValue elements tells a long count of skips from a clamped one.
    private const string Endless = Header + """
        using System.Collections;

        T.Write(() => new Naturals().Skip(int.MaxValue).Skip(2).Max());

        sealed class Naturals : IEnumerable<int>
        {
            public IEnumerator<int> GetEnumerator() => new Walk();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            private sealed class Walk : IEnumerator<int>
            {
                private long _position = -1;

                public int Current => unchecked((int)_position);

                object IEnumerator.Current => Current;

                public bool MoveNext() => ++_position < int.MaxValue + 5L;

                public void Reset() => throw new NotSupportedException();

                public void Dispose()
                {
                }
            }
        }


        """ + Runner;

    [Fact]
    public void ACollectionSystemLinqEnumeratesIsSkippedAsFarAsSystemLinqSkipsIt() =>
        Parity.Intercepted(Enumerated, links: 68);

    [Fact]
    public void ASkipPastIntMaxValueElementsOfASourceThatHasThemSkipsEveryOne() =>
        Parity.Intercepted(Endless, links: 3);

    [Fact]
    public void NothingIsReadOrCalledAfterTheElementThatFillsTheLimit()
    {
        var result = Parity.Intercepted(Limit, links: 142);

        Assert.DoesNotContain("NotSupportedException", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void ASkipOfZeroOrLessLeavesTheChainAsIfTheLinkWereAbsent()
    {
        var result = Parity.Intercepted(Dead + Runner, links: 45);

        Assert.Contains("= 4 p4\n", result.Output, StringComparison.Ordinal);
        Assert.Contains("= 4 p1 p2 p3 p4\n", result.Output, StringComparison.Ordinal);
        Assert.Contains("= 40 p4 s4\n", result.Output, StringComparison.Ordinal);
        Assert.Contains("= 40 p1 s1 p2 s2 p3 s3 p4 s4\n", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void EachOfTwoCountedRunsIsDeadOrLiveAsSystemLinqMakesIt() => Parity.Intercepted(Twice, links: 89);

    [Fact]
    public void ACollapsedSkipTakeAndANullArgumentCallNothingAndRaiseAsSystemLinqDoes()
    {
        var result = Parity.Intercepted(Collapsed, links: 116);

        Assert.DoesNotContain("NotSupportedException", result.Output, StringComparison.Ordinal);
        Assert.Contains("! ArgumentNullException predicate", result.Output, StringComparison.Ordinal);
        Assert.Contains("! ArgumentNullException source", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void CountsThatAddUpAboveIntMaxValueAnswerAsSystemLinqDoes() => Parity.Intercepted(Overflow, links: 115);
}
