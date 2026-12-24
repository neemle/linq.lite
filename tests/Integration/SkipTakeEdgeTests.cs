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
        }

        foreach (var past in new[] { 2, 3, int.MaxValue })
        {
            T.Write(() => array.Where(W.Never).Take(2).Skip(past).Count());
            T.Write(() => list.Where(W.Never).Take(2).Skip(past).Last());
            T.Write(() => list.Where(W.Never).Skip(1).Take(2).Skip(past).Max());
            T.Write(() => string.Join(",", array.Where(W.Never).Select(W.Shown).Take(2).Skip(past).ToArray()));
            T.Write(() => list.Where(W.Never).Take(1).Skip(past).Take(1).Where(W.Never).FirstOrDefault());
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

    [Fact]
    public void NothingIsReadOrCalledAfterTheElementThatFillsTheLimit()
    {
        var result = Parity.Intercepted(Limit);

        Assert.DoesNotContain("NotSupportedException", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void ASkipOfZeroOrLessLeavesTheChainAsIfTheLinkWereAbsent()
    {
        var result = Parity.Intercepted(Dead + Runner);

        Assert.Contains("= 4 p4\n", result.Output, StringComparison.Ordinal);
        Assert.Contains("= 4 p1 p2 p3 p4\n", result.Output, StringComparison.Ordinal);
        Assert.Contains("= 40 p4 s4\n", result.Output, StringComparison.Ordinal);
        Assert.Contains("= 40 p1 s1 p2 s2 p3 s3 p4 s4\n", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void ACollapsedSkipTakeAndANullArgumentCallNothingAndRaiseAsSystemLinqDoes()
    {
        var result = Parity.Intercepted(Collapsed);

        Assert.DoesNotContain("NotSupportedException", result.Output, StringComparison.Ordinal);
        Assert.Contains("! ArgumentNullException predicate", result.Output, StringComparison.Ordinal);
        Assert.Contains("! ArgumentNullException source", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void CountsThatAddUpAboveIntMaxValueAnswerAsSystemLinqDoes() => Parity.Intercepted(Overflow);
}
