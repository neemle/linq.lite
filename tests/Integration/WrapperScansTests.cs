using Xunit;

namespace LinqLite.Integration.Tests;

// The terminals no class of a wrapper overrides: they enumerate, their own lambda sees every item and operand, and an
// early answer leaves every part behind it unread.
public sealed class WrapperScansTests
{
    private static readonly string[] Deciding =
    [
        "Count(x => T.P(9, x))", "Any(x => T.P(9, x))", "All(x => T.P(9, x))", "Any(x => T.P(9, x) && x > 90)",
        "All(x => T.P(9, x) || x > 90)",
    ];

    private static readonly string[] Finding =
    [
        "First(x => T.P(9, x))", "FirstOrDefault(x => T.P(9, x) && x > 90)", "Last(x => T.P(9, x))",
        "LastOrDefault(x => T.P(9, x) && x > 300)", "Single()", "SingleOrDefault()",
        "Single(x => T.P(9, x) && x > 200)", "SingleOrDefault(x => T.P(9, x) && x > 100)",
    ];

    private static readonly string[] Folding =
    [
        "Min()", "Max()", "Aggregate((t, x) => t * 3 + T.F(9, x))", "Aggregate(7, (t, x) => t * 3 + T.F(9, x))",
        "Aggregate(7L, (t, x) => t * 3 + T.F(9, x), t => t + 1)",
    ];

    // The terminal's lambda changes a list: the one that is walked fails, one that is still to come does not.
    private const string Changed = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var which in new[] { 0, 1 })
        {
            Row(which, (a, b, go) => a.Append(7).Count(x => go(x) > 1));
            Row(which, (a, b, go) => a.Concat(b).Count(x => go(x) > 1));
            Row(which, (a, b, go) => a.Concat(b).Last(x => go(x) > 1));
            Row(which, (a, b, go) => a.Concat(b).First(x => go(x) > 1));
            Row(which, (a, b, go) => a.Prepend(7).Concat(b).Aggregate((t, x) => t + go(x)));
            Row(which, (a, b, go) => a.Concat(b).Append(7).Aggregate(1, (t, x) => t + go(x)));
            Row(which, (a, b, go) => a.Concat(b).Any(x => go(x) > 9) ? 1 : 0);
            Row(which, (a, b, go) => new[] { 1, 2 }.Concat(b).All(x => go(x) > 0) ? 1 : 0);
        }

        static void Row(int which, Func<List<int>, List<int>, Func<int, int>, int> run)
        {
            var (a, b) = (new List<int> { 1, 2, 3 }, new List<int> { 8, 9 });
            var calls = 0;
            int Go(int x)
            {
                if (++calls < 3) (which == 0 ? a : b).Add(x);
                return x;
            }

            try { Console.Write(run(a, b, Go)); }
            catch (Exception e) { Console.Write(e.GetType().Name); }
            Console.WriteLine(" " + which + " " + calls + " " + a.Count + " " + b.Count);
        }
        """;

    private const string Arguments = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var a = new[] { 1, 2 };
        var none = new List<int>();
        Func<int, bool> noPredicate = null!;
        Func<int, int, int> noFold = null!;
        Func<int, string> noResult = null!;
        for (var round = 0; round < 2; round++)
        {
            Row(() => a.Append(3).Count(noPredicate));
            Row(() => none.Concat(a).Any(noPredicate));
            Row(() => a.Concat(none).Concat(a).All(noPredicate));
            Row(() => a.Prepend(3).First(noPredicate));
            Row(() => a.Append(3).Append(4).SingleOrDefault(noPredicate));
            Row(() => a.Append(3).Aggregate(noFold));
            Row(() => a.Append(3).Aggregate(1, noFold));
            Row(() => a.Append(3).Aggregate(1, (t, x) => t + x, noResult));
            Row(() => new int[] { }.Concat(a).Aggregate(1, noFold));
            Row(() => none.Concat(none).Min());
            Row(() => none.Concat(none).Max());
            Row(() => none.Concat(none).Single());
            Row(() => none.Concat(none).SingleOrDefault());
            Row(() => none.Concat(none).Aggregate((t, x) => t + x));
            Row(() => none.Concat(none).First(x => x > 0));
            Row(() => none.Append(5).Single());
            Row(() => none.Append(5).Prepend(6).Single());
            Row(() => a.Append(3).Max());
            Row(() => a.Concat(a).Min());
            Row(() => new[] { "b" }.Append(null).Prepend("a").Last(x => x is null) is null);
            Row(() => new[] { "b" }.Append("c").Aggregate("a", (t, x) => t + x, t => t.Length));
        }

        static void Row(Func<object?> go)
        {
            try { Console.WriteLine(go()); }
            catch (Exception e)
            {
                var text = e is ArgumentException named ? named.ParamName : e.Message;
                Console.WriteLine(e.GetType().Name + " " + text);
            }
        }
        """;

    public static TheoryData<string> Chains => new(
    [
        "A,P,C,L,AP,PPA,CC,LC",
        "WA,SP,WAP,SC,WL,WCC,KA,TC,KSA,WKP,WE",
        "AW,PS,CW,LS,APW,CCS,ACW,AWS,CSW",
        "WPA,SCC,AWA,CSP,WAW,SCS,APCW,KSAW,ESW",
    ]);

    [Theory]
    [MemberData(nameof(Chains))]
    public void APredicateDecidesOverEveryPartAsInSystemLinq(string chains) => Same(chains, Deciding);

    [Theory]
    [MemberData(nameof(Chains))]
    public void AMatchAndASingleElementAreFoundAsInSystemLinq(string chains) => Same(chains, Finding);

    [Theory]
    [MemberData(nameof(Chains))]
    public void AnExtremeAndAFoldTakeEveryPartAsInSystemLinq(string chains) => Same(chains, Folding);

    [Theory]
    [InlineData(Changed)]
    [InlineData(Arguments)]
    public void AChangedListANullLambdaAndAnEmptyChainAreAnsweredAsBySystemLinq(string program) =>
        Parity.Intercepted(program);

    private static void Same(string chains, string[] terminals)
    {
        var written = chains.Split(',');
        var source = WrapperTracePrograms.Source(written, terminals);

        Parity.Intercepted(source);

        var entries = ReportReader.Chains(Harness.Report(source).Report);
        Assert.Equal(written.Length * 2 * terminals.Length, entries.Count(entry => entry.Reason.Length == 0));
    }
}
