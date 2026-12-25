using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// Where and Select after Append, Prepend and Concat: a later lambda sees the items and operands, an earlier one does
// not, and each element passes the whole chain before the next is read.
public sealed class StagesAfterWrapperTests
{
    // A lambda after a wrapper that changes a list: the root, an operand it walks, or one it has not reached.
    private const string Changed = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var which in new[] { 0, 1, 2 })
        {
            Row(which, (a, b, go) => a.Append(4).Where(x => go(x) > 0).Count());
            Row(which, (a, b, go) => a.Append(4).Select(x => go(x)).Sum());
            Row(which, (a, b, go) => a.Prepend(4).Select(x => go(x)).ToList().Count);
            Row(which, (a, b, go) => a.Concat(b).Where(x => go(x) > 0).Sum());
            Row(which, (a, b, go) => a.Concat(b).Where(x => go(x) > 0).ToList().Count);
            Row(which, (a, b, go) => a.Concat(b).Select(x => go(x)).Count());
            Row(which, (a, b, go) => a.Concat(b).Select(x => go(x)).ToList().Count);
            Row(which, (a, b, go) => a.Append(4).Concat(b).Select(x => go(x)).Append(1).ToList().Count);
            Row(which, (a, b, go) => new[] { 1, 2 }.Concat(b).Select(x => go(x)).ToList().Count);
            Row(which, (a, b, go) => new[] { 1, 2 }.Concat(b).Select(x => go(x)).Sum());
        }

        static void Row(int which, Func<List<int>, List<int>, Func<int, int>, int> run)
        {
            var (a, b) = (new List<int> { 1, 2, 3 }, new List<int> { 8, 9 });
            var calls = 0;
            int Go(int x)
            {
                calls++;
                if (which > 0 && calls < 4) (which == 1 ? a : b).Add(x);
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
        var list = new List<int> { 1, 2 };
        Func<int, bool> noPredicate = null!;
        Func<int, int> noSelector = null!;
        for (var round = 0; round < 2; round++)
        {
            Row(() => a.Append(3).Where(noPredicate).Count());
            Row(() => list.Prepend(3).Append(4).Select(noSelector).Sum());
            Row(() => a.Concat(list).Where(x => x > 1).Select(noSelector).Count());
            Row(() => list.Concat(a).Concat(a).Select(noSelector).ToList().Count);
            Row(() => new int[] { }.Concat(a).Where(noPredicate).Count());
            Row(() => new List<int>().Concat(new int[] { }).Select(x => x + 1).ToList().Count);
            Row(() => string.Join(",", a.Select(x => "v" + x).Append(null).Where(x => x is null).ToList().Count));
            Row(() => string.Join(",", a.Append(3).Select(x => (long)x).Prepend(9L).Select(x => "v" + x).ToList()));
            Row(() => a.Append(3).Where(x => x > 2).Select(x => x + 1).Append(5).Count());
        }

        static void Row(Func<object> go)
        {
            try { Console.WriteLine(go()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
        }
        """;

    public static TheoryData<string> Chains => new(
    [
        "AW,PW,CW,LW,AS,PS,CS,LS",
        "AWS,PSW,CWS,LSW,ASS,CSS,LWW,PWW",
        "APW,PAAS,CCW,CLS,LCWS,APPSW",
        "ACW,PLS,CAS,LPW,ACPWS,LAPSS",
        "AWA,AWP,CWC,CSC,CSL,ASA,ASPC,LWAP",
        "WAW,WAS,SAW,SCS,WCW,WLS,SPS,WSAWS",
        "ASCS,CWAW,LSPSA,AWCWL,CSASA,PWSLSW",
        "EW,ES,EWA,ESC,CES,AEW,CSE,CWE,SEW,WES",
        "KAW,TCS,KSAS,WKAW,WTCS,KWAWL,WKSPS",
    ]);

    [Theory]
    [MemberData(nameof(Chains))]
    public void LaterLambdasRunOnEverySegmentAsOftenAndInTheOrderOfSystemLinq(string chains)
    {
        var written = chains.Split(',');
        var source = WrapperTracePrograms.Source(written, WrapperTracePrograms.Collected);

        Parity.Intercepted(source);

        var entries = ReportReader.Chains(Harness.Report(source).Report);
        Assert.Equal(written.Length * 6, entries.Count(entry => entry.Reason.Length == 0));
    }

    [Fact]
    public void ASkipAndATakeBehindAnAddedPartOfALongSourceAnswerAsSystemLinqDoes()
    {
        var sites = WrapperTracePrograms.BoundedSites();

        var result = Parity.Intercepted(WrapperTracePrograms.BoundedSource(sites));

        Assert.Null(result.Failure);
        Assert.Contains(sites, site => site.Chain == "CJU");
        Assert.Equal(sites.Sum(site => site.Chain.Length + 1), Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData(Changed)]
    [InlineData(Arguments)]
    public void AChangedListAndANullArgumentAreAnsweredAsBySystemLinq(string program) => Parity.Intercepted(program);

    [Theory]
    [InlineData("AW", RootKind.Array, false)]
    [InlineData("AW", RootKind.List, true)]
    [InlineData("CW", RootKind.Array, true)]
    public void ALambdaLinkLeavesOnlyWhereItsSourceCanBeNoCarrier(string links, RootKind root, bool leaves)
    {
        var plan = EmitterPlans.Build(links, TerminalKind.Count) with { Root = root };

        var text = Emitter.Emit(plan).Render();

        // The size-optimised classes call alike here, so only the arm that leaves writes System.Linq's call.
        Assert.Equal(leaves ? 1 : 0, text.Split("Enumerable.Where<int>(source, predicate)").Length - 1);
    }

    [Fact]
    public void AListIsWalkedByItsEnumeratorOnlyWhereALambdaFollows()
    {
        var after = Emitter.Emit(EmitterPlans.Build("LW", TerminalKind.Sum)).Render();
        var before = Emitter.Emit(EmitterPlans.Build("WL", TerminalKind.Sum)).Render();

        Assert.DoesNotContain("AsSpan", after, StringComparison.Ordinal);
        Assert.Contains("AsSpan", before, StringComparison.Ordinal);
    }
}
