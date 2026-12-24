using Xunit;

namespace LinqLite.Integration.Tests;

// A Select over a skip-take, and every link behind it: results, exceptions and each lambda call, traced and compared
// with System.Linq.
public sealed class IteratorSelectTests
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
                return x > 20 && x != 3000;
            }

            public static int S(int x)
            {
                T.Trace.Append(" s").Append(x);
                return x * 10;
            }

            public static int G(int x)
            {
                T.Trace.Append(" g").Append(x);
                return x * 100;
            }

            public static int H(int x)
            {
                T.Trace.Append(" h").Append(x);
                return x + 1;
            }
        }
        """;

    // Two Skips around a Select, each dropped or kept at run time, over the four where states: the trace of g shows
    // whether the second Skip landed below the Select or above it.
    private const string Skips = Header + """
        int[] array = { 1, 2, 3, 4 };
        List<int> list = new(array);
        var counts = new[] { int.MinValue, -1, 0, 1, 9 };

        foreach (var a in counts)
        {
            foreach (var b in counts)
            {
                T.Write(() => array.Where(W.P).Skip(a).Select(W.G).Skip(b).Count());
                T.Write(() => array.Where(W.P).Skip(a).Select(W.G).Skip(b).First());
                T.Write(() => array.Where(W.P).Skip(a).Select(W.G).Skip(b).Last());
                T.Write(() => array.Where(W.P).Skip(a).Select(W.G).Skip(b).ElementAt(1));
                T.Write(() => array.Where(W.P).Skip(a).Select(W.G).Skip(b).Any());
                T.Write(() => string.Join(",", array.Where(W.P).Skip(a).Select(W.G).Skip(b).ToArray()));
                T.Write(() => array.Where(W.P).Skip(a).Select(W.G).Skip(b).First(W.Q));
                T.Write(() => list.Where(W.P).Skip(a).Select(W.G).Skip(b).Count());
                T.Write(() => list.Where(W.P).Skip(a).Select(W.G).Skip(b).FirstOrDefault());
                T.Write(() => list.Where(W.P).Skip(a).Select(W.G).Skip(b).LastOrDefault());
                T.Write(() => list.Where(W.P).Skip(a).Select(W.G).Skip(b).ElementAtOrDefault(1));
                T.Write(() => list.Where(W.P).Skip(a).Select(W.G).Skip(b).Any());
                T.Write(() => string.Join(",", list.Where(W.P).Skip(a).Select(W.G).Skip(b).ToList()));
                T.Write(() => list.Where(W.P).Skip(a).Select(W.G).Skip(b).Contains(300));
                T.Write(() => array.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).Count());
                T.Write(() => array.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).First());
                T.Write(() => array.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).Last());
                T.Write(() => array.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).ElementAt(1));
                T.Write(() => array.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).Any());
                T.Write(() => string.Join(",", array.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).ToList()));
                T.Write(() => array.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).Sum());
                T.Write(() => list.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).Count());
                T.Write(() => list.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).First());
                T.Write(() => list.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).Last());
                T.Write(() => list.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).ElementAt(1));
                T.Write(() => list.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).Any());
                T.Write(() => string.Join(",", list.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).ToArray()));
                T.Write(() => list.Where(W.P).Select(W.S).Skip(a).Select(W.G).Skip(b).Max());
                T.Write(() => array.Where(W.P).Skip(a).Select(W.G).Skip(b).Select(W.H).Last());
                T.Write(() => list.Where(W.P).Skip(a).Skip(b).Select(W.G).Select(W.H).ElementAt(0));
                T.Write(() => array.Where(W.P).Skip(a).Select(W.G).Take(b).Last());
                T.Write(() => list.Where(W.P).Skip(a).Select(W.G).Take(b).Count());
                T.Write(() => array.Where(W.P).Take(b).Select(W.G).Skip(a).First());
                T.Write(() => list.Where(W.P).Take(b).Select(W.G).Skip(a).Select(W.H).Any());
                T.Write(() => G.Counted(array, a, b));
                T.Write(() => G.Joined(list, a, b));
                T.Write(() => G.Last(array, a, b));
                T.Write(() => G.Page(list, a, b));
            }
        }

        static class G
        {
            public static int Counted<TItem>(TItem[] s, int a, int b) => s.Where(x => x != null).Skip(a)
                .Select(x => x!.ToString()).Skip(b).Count();

            public static string Joined<TItem>(List<TItem> s, int a, int b) => string.Join(",",
                s.Where(x => x != null).Skip(a).Select(x => x!.ToString() + ";").Skip(b).ToArray());

            public static string? Last<TItem>(TItem[] s, int a, int b) => s.Where(x => x != null).Skip(a)
                .Select(x => x!.ToString()).Take(b).LastOrDefault();

            public static string Page<TItem>(List<TItem> s, int a, int b) => string.Join(",",
                s.Where(x => x != null).Take(b).Select(x => x).Skip(a).Where(x => x != null).Skip(a).ToList());
        }


        """ + Runner;

    // Every terminal over the state, and the Where states and the skip-takes it opens.
    private const string Terminals = Header + """
        int[] array = { 1, 2, 3, 4, 5 };
        List<int> list = new(array);

        foreach (var a in new[] { 0, 1, 2, 4, 5, 9 })
        {
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).Count());
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).Sum());
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).Min());
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).Max());
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).Any());
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).First());
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).FirstOrDefault());
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).Last());
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).LastOrDefault());
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).ElementAt(1));
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).ElementAtOrDefault(-1));
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).ElementAt(5));
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).Count(W.Q));
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).Any(W.Q));
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).All(W.Q));
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).First(W.Q));
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).FirstOrDefault(W.Q));
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).Last(W.Q));
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).LastOrDefault(W.Q));
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).Single());
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).SingleOrDefault());
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).Single(W.Q));
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).SingleOrDefault(W.Q));
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).Contains(30));
            T.Write(() => string.Join(",", list.Where(W.P).Skip(a).Select(W.S).ToList()));
            T.Write(() => string.Join(",", list.Where(W.P).Skip(a).Select(W.S).ToArray()));
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).Aggregate((t, x) => t * 10 + x));
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).Aggregate(7, (t, x) => t + x));
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).Aggregate(7, (t, x) => t + x, t => t * 2));
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).Where(W.Q).Sum());
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).Where(W.Q).Select(W.H).Last());
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).Where(W.Q).Skip(1).Count());
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).Where(W.Q).Take(2).Last());
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).Where(W.Q).Select(W.G).Skip(1).First());
            T.Write(() => array.Where(W.P).Select(W.H).Skip(a).Select(W.S).ElementAt(1));
            T.Write(() => array.Where(W.P).Where(W.P).Skip(a).Select(W.S).Last());
            T.Write(() => list.Select(x => x).Where(W.P).Skip(a).Select(W.S).Last());
            T.Write(() => array.Skip(1).Where(W.P).Skip(a).Select(W.S).First());
            T.Write(() => list.Skip(1).Where(W.P).Skip(a).Select(W.S).Count());
        }


        """ + Runner;

    // The selector after the counters throws past the limit, and every link that empties the chain calls nothing.
    private const string Limit = Header + """
        int[] array = { 1, 2, 3, 4, 5, 6 };
        List<int> list = new(array);

        T.Write(() => array.Where(W.P).Take(3).Select(Z.Upto).Count());
        T.Write(() => array.Where(W.P).Take(3).Select(Z.Upto).Sum());
        T.Write(() => array.Where(W.P).Take(3).Select(Z.Upto).Last());
        T.Write(() => array.Where(W.P).Select(W.H).Take(2).Select(Z.Upto).Max());
        T.Write(() => list.Where(W.P).Skip(1).Select(Z.Upto).Take(2).Count());
        T.Write(() => list.Where(W.P).Skip(1).Select(Z.Upto).Take(2).Contains(9));
        T.Write(() => list.Where(W.P).Skip(1).Select(Z.Upto).Take(2).ElementAt(1));
        T.Write(() => list.Where(W.P).Skip(1).Select(Z.Upto).Take(2).ElementAt(2));
        T.Write(() => string.Join(",", list.Where(W.P).Take(3).Select(Z.Upto).ToArray()));
        T.Write(() => string.Join(",", array.Where(W.P).Take(3).Select(Z.Upto).Where(x => x > 1).ToList()));
        foreach (var none in new[] { -1, 0 })
        {
            T.Write(() => array.Where(Z.Never).Skip(1).Select(Z.Refused).Take(none).Count());
            T.Write(() => list.Where(Z.Never).Take(3).Select(Z.Refused).Take(none).Last());
            T.Write(() => list.Where(Z.Never).Skip(1).Select(Z.Refused).Take(none).First());
            T.Write(() => string.Join(",", array.Where(Z.Never).Skip(1).Select(Z.Refused).Take(none).ToArray()));
        }

        foreach (var past in new[] { 2, 3, int.MaxValue })
        {
            T.Write(() => array.Where(Z.Never).Take(2).Select(Z.Refused).Skip(past).Count());
            T.Write(() => list.Where(Z.Never).Take(2).Select(Z.Refused).Skip(past).First());
            T.Write(() => list.Where(Z.Never).Take(2).Select(Z.Refused).Skip(past).Sum());
        }

        foreach (var source in new[] { new int[0], new[] { 1, 2, 3 } })
        {
            foreach (var count in new[] { -1, 0, 1 })
            {
                T.Write(() => source.Where(W.P).Skip(count).Select((Func<int, int>)null!).Count());
                T.Write(() => new List<int>(source).Where(W.P).Take(count).Select((Func<int, int>)null!).Skip(1).Sum());
                T.Write(() => source.Where(W.P).Skip(count).Select(W.S).Select((Func<int, int>)null!).Last());
                T.Write(() => source.Where(W.P).Skip(count).Select(W.S).Where((Func<int, bool>)null!).Sum());
                T.Write(() => source.Where(W.P).Skip(count).Select(W.S).Count((Func<int, bool>)null!));
                T.Write(() => ((int[])null!).Where(W.P).Skip(count).Select(W.S).Count());
                T.Write(() => source.Where(W.P).Skip(count).Select(W.S).Take(count).Count());
            }
        }

        static class Z
        {
            public static bool Never(int x) => throw new NotSupportedException();

            public static int Refused(int x) => throw new NotSupportedException();

            public static int Upto(int x) => x <= 3 ? W.S(x) : throw new NotSupportedException();
        }


        """ + Runner;

    private const string Overflow = Header + """
        int[] array = { 1, 2, 3 };
        List<int> list = new(array);
        const int Most = int.MaxValue;

        foreach (var (a, b) in new[] { (1, Most), (Most, 1), (Most, Most), (Most - 1, 2), (Most, 0), (0, Most) })
        {
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).Skip(b).Count());
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).Skip(b).First());
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).Skip(b).ElementAt(Most));
            T.Write(() => array.Where(W.P).Skip(a).Select(W.S).Take(b).Last());
            T.Write(() => string.Join(",", array.Where(W.P).Take(b).Select(W.S).Skip(a).ToArray()));
            T.Write(() => list.Where(W.P).Select(W.H).Skip(a).Select(W.S).Skip(b).ElementAtOrDefault(a));
            T.Write(() => list.Where(W.P).Skip(a).Select(W.S).Skip(b).Any());
        }


        """ + Runner;

    [Fact]
    public void ALaterSkipAboveOrBelowASelectLandsWhereSystemLinqPutsIt() => Parity.Intercepted(Skips);

    [Fact]
    public void ASkipOfZeroOrLessBeforeTheSelectRunsItOnlyWhereSystemLinqDoes()
    {
        var result = Parity.Intercepted(Skips);

        Assert.Contains("= 400 p4 g4\n", result.Output, StringComparison.Ordinal);
        Assert.Contains("= 400 p1 g1 p2 g2 p3 g3 p4 g4\n", result.Output, StringComparison.Ordinal);
        Assert.Contains("= 400 p1 p2 p3 p4 g4\n", result.Output, StringComparison.Ordinal);
        Assert.Contains("= 2 p1 p2 p3 g3 p4 g4\n", result.Output, StringComparison.Ordinal);
        Assert.Contains("= 3 p1 g1 p2 g2 p3 g3 p4 g4\n", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryTerminalAndEveryLinkBehindTheSelectAnswersAsSystemLinqDoes() => Parity.Intercepted(Terminals);

    [Fact]
    public void TheSelectorRunsOnDeliveredElementsOnlyAndAnEmptiedChainCallsNothing()
    {
        var result = Parity.Intercepted(Limit);

        Assert.DoesNotContain("NotSupportedException", result.Output, StringComparison.Ordinal);
        Assert.Contains("! ArgumentNullException selector", result.Output, StringComparison.Ordinal);
        Assert.Contains("! ArgumentNullException source", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void CountsAroundTheSelectThatAddUpAboveIntMaxValueAnswerAsSystemLinqDoes() =>
        Parity.Intercepted(Overflow);
}
