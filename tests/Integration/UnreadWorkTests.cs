using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// A terminal body computes nothing that no later statement of the chain reads.
public sealed class UnreadWorkTests
{
    private const int Chains = 18;

    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var calls = 0;
        var list = new List<int> { 1, 2, 3 };
        int[] array = [4, 5, 6, 7];
        Func<int, int> grow = x => { calls = calls * 10 + x; list.Add(x); return x; };
        Func<int, int> seen = x => { calls = calls * 10 + x; return x + 1; };
        Func<int, bool> odd = x => { calls = calls * 10 + x; return x % 2 == 1; };
        Func<int, int> fail = x => x == 5 ? throw new InvalidOperationException("five") : seen(x);
        Show(() => list.Select(grow).Count());
        Show(() => list.Select(seen).Select(seen).Count());
        Show(() => array.Select(seen).Count());
        Show(() => array.Select(seen).Select(fail).Count());
        Show(() => array.Where(odd).Select(seen).Skip(1).Count());
        Show(() => array.Where(odd).Select(seen).Take(1).Count());
        Show(() => array.Select(seen).Skip(1).Take(2).Count());
        foreach (var count in new[] { int.MinValue, 0, 1, 2, int.MaxValue })
        {
            Show(() => list.Take(count).First());
            Show(() => array.Skip(1).Take(count).FirstOrDefault());
            Show(() => array.Take(count).Skip(1).First());
            Show(() => array.Take(count).Skip(1).Take(count).Any());
            Show(() => list.Where(odd).Take(count).First());
            Show(() => list.Where(odd).Skip(1).Take(count).Any());
            Show(() => list.Where(odd).Take(count).Skip(1).Take(2).FirstOrDefault());
            Show(() => list.Where(odd).Skip(count).Count());
            Show(() => list.Where(odd).Take(count).Select(seen).First());
            Show(() => list.Take(count).Where(odd).First());
            Show(() => list.Take(count).Where(odd).Take(2).First());
        }

        void Show(Func<object> go)
        {
            calls = 0;
            list = new List<int> { 1, 2, 3 };
            try { Console.WriteLine(go() + " " + calls); }
            catch (InvalidOperationException) { Console.WriteLine("invalid " + calls); }
        }
        """;

    private const string Extremes = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var values in new[]
        {
            new int[0],
            [int.MaxValue],
            [int.MinValue],
            [int.MaxValue, int.MaxValue],
            [int.MinValue, int.MinValue],
            [int.MaxValue, int.MinValue, int.MaxValue],
            [0, 0],
        })
        {
            var list = new List<int>(values);
            Show(() => values.Where(x => true).Min());
            Show(() => values.Where(x => true).Max());
            Show(() => list.Select(x => x).Min());
            Show(() => list.Select(x => x).Max());
            Show(() => values.Where(x => x != 0).Skip(1).Min());
            Show(() => list.Where(x => x != 0).Take(1).Max());
        }

        static void Show(Func<int> go)
        {
            try { Console.WriteLine(go()); }
            catch (InvalidOperationException) { Console.WriteLine("empty"); }
        }
        """;

    [Fact]
    public void ChainsWithoutTheUnreadWorkAnswerAsSystemLinq()
    {
        var run = Harness.Report(Program);

        Parity.AssertIntercepted(Harness.Classic(Program), run.Result);
        Assert.Equal(Chains, run.Report.Count(entry => entry.Id == ReportDescriptors.InterceptedId));
        Assert.DoesNotContain(run.Report, entry => entry.Id == ReportDescriptors.RefusedId);
    }

    [Theory]
    [InlineData("WSK")]
    [InlineData("WST")]
    [InlineData("SKT")]
    [InlineData("SK")]
    public void CountKeepsNoValueOfTheLastSelectorAheadOfASkipOrATake(string chain)
    {
        var text = Render(chain, TerminalKind.Count);
        var select = "select" + chain.IndexOf('S');

        Assert.DoesNotContain("value" + chain.IndexOf('S') + " = ", text, StringComparison.Ordinal);
        // The selector is a statement of its own; an element read once is read in its argument.
        Assert.Matches(@"(?m)^\s*" + select + @"\([^=;]*\);", text);
    }

    [Theory]
    [InlineData("S", RootKind.Array)]
    [InlineData("SS", RootKind.Array)]
    [InlineData("S", RootKind.List)]
    [InlineData("SSS", RootKind.List)]
    public void CountOverSelectsOnlyAddsNothing(string chain, RootKind root)
    {
        var text = Render(chain, TerminalKind.Count, root);

        Assert.DoesNotContain("checked(count + 1)", text, StringComparison.Ordinal);
        Assert.Contains("select" + (chain.Length - 1) + "(", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("WS")]
    [InlineData("SY")]
    public void CountWithAnotherLinkStillAdds(string chain)
    {
        Assert.Contains("checked(count + 1)", Render(chain, TerminalKind.Count), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("T", TerminalKind.First, false)]
    [InlineData("KT", TerminalKind.Any, false)]
    [InlineData("ST", TerminalKind.FirstOrDefault, false)]
    [InlineData("WT", TerminalKind.First, false)]
    [InlineData("WKT", TerminalKind.Any, false)]
    [InlineData("WTS", TerminalKind.First, false)]
    [InlineData("WK", TerminalKind.Count, false)]
    [InlineData("TK", TerminalKind.First, true)]
    [InlineData("T", TerminalKind.Last, true)]
    [InlineData("TW", TerminalKind.First, true)]
    [InlineData("WT", TerminalKind.Count, true)]
    [InlineData("WT", TerminalKind.ElementAt, true)]
    public void AnUpperBoundIsKeptOnlyWhereItIsRead(string chain, TerminalKind kind, bool kept)
    {
        Assert.Equal(kept, Render(chain, kind).Contains("_upper", StringComparison.Ordinal));
    }

    // The size-optimised body of this Any takes the counts as written, so the terminal folds the bound and reads it.
    [Fact]
    public void AnUpperBoundOverCountsKeptAsWrittenIsReadAtTheTerminal()
    {
        var text = Render("WTK", TerminalKind.Any);

        Assert.Contains("SkipTakeBounds.Take(lower, ref upper, take1);", text, StringComparison.Ordinal);
        Assert.Contains("unchecked(upper - lower) + 1", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("TKT", TerminalKind.First, 1)]
    [InlineData("TKT", TerminalKind.Any, 1)]
    [InlineData("XTKT", TerminalKind.Any, 5)]
    [InlineData("WTKT", TerminalKind.Any, 5)]
    [InlineData("TKT", TerminalKind.Last, 2)]
    public void ATakeBehindTheLastSkipNarrowsOnlyForATerminalThatReadsTheEnd(
        string chain,
        TerminalKind kind,
        int takes)
    {
        Assert.Equal(takes, Render(chain, kind).Split("Bounds.Take(").Length - 1);
    }

    [Theory]
    [InlineData("W", TerminalKind.Min, "<= ", "Int32.MaxValue")]
    [InlineData("S", TerminalKind.Max, ">= ", "Int32.MinValue")]
    [InlineData("WSKT", TerminalKind.Min, "<= ", "Int32.MaxValue")]
    public void TheExtremeLoopTestsNoFlag(string chain, TerminalKind kind, string compares, string seed)
    {
        var text = Render(chain, kind);

        Assert.DoesNotContain("!found ||", text, StringComparison.Ordinal);
        Assert.Contains(compares, text, StringComparison.Ordinal);
        Assert.Contains(seed, text, StringComparison.Ordinal);
    }

    [Fact]
    public void ExtremeOfTheSeedValuesAnswersAsSystemLinq()
    {
        Assert.NotEqual(0, Parity.InterceptorCount(Parity.Intercepted(Extremes)));
    }

    private static string Render(string chain, TerminalKind kind, RootKind root = RootKind.Array) =>
        Emitter.Emit(EmitterPlans.Build(chain, kind) with { Root = root }).Render();
}
