using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class IndexOverloadTests
{
    // The answers that do not walk the source forwards; no state behind an index link may hold one.
    private static readonly string[] NotForward = ["FromEnd", "AtEnd", "Indexed", "CheapLength", "Window", "Wrapped"];

    private const string GenericSites = """
        using System;
        using System.Linq;

        Console.WriteLine(G.Kept(new[] { "a", "bb", "c" }, (x, i) => i > 0));
        Console.WriteLine(G.Mapped(new[] { "a", "bb", "c" }, x => x.Length > 0, (x, i) => x + i));

        static class G
        {
            public static int Kept<T>(T[] a, Func<T, int, bool> p) => a.Where(p).Count();

            public static int Mapped<T>(T[] a, Func<T, bool> p, Func<T, int, string> f) =>
                a.Where(p).Select(f).Count();
        }
        """;

    [Fact]
    public void EveryChainWithAnIndexFormEqualsSystemLinqWithEveryFaultAtEveryLink()
    {
        var result = Parity.Intercepted(IndexOverloadPrograms.Source());

        Assert.Null(result.Failure);
        Assert.Equal(IndexOverloadPrograms.Interceptors, Parity.InterceptorCount(result));
    }

    [Fact]
    public void AGenericSiteWithAnIndexFormIsRefusedAtThatLinkAndStaysOnSystemLinq()
    {
        var chains = ReportReader.Chains(Harness.Report(GenericSites).Report);

        Assert.Equal(
            [("LinkOutsideUnitTable", "Where"), ("LinkOutsideUnitTable", "Select")],
            chains.Select(chain => (chain.Reason, chain.Link)));
        Parity.Untouched(GenericSites);
    }

    [Theory]
    [InlineData("a.Select((x, i) => x).Select(x => x).Take(1).Count()", "Take")]
    [InlineData("a.Skip(1).Where((x, i) => i > 0).Count()", "Where")]
    [InlineData("a.Select(x => x).Take(1).Select((x, i) => x).Sum()", "Select")]
    [InlineData("a.Append(1).Select((x, i) => x).Sum()", "Select")]
    [InlineData("a.Where((x, i) => i > 0).Take(1).Count()", "Take")]
    [InlineData("a.Where((x, i) => i > 0).Prepend(1).Sum()", "Prepend")]
    [InlineData("a.Where((x, i) => i > 0).Concat(a).Count()", "Concat")]
    public void ALinkTheTableDoesNotHoldBesideAnIndexFormRefusesTheChain(string chain, string link)
    {
        var source = ChainPrograms.Wrap(ChainPrograms.Array(3), "Console.WriteLine(" + chain + ");");

        var refused = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(("LinkOutsideUnitTable", link), (refused.Reason, refused.Link));
        Parity.Untouched(source);
    }

    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void BehindAnIndexLinkTheTableHoldsOnlyAnswersThatWalkForwards(RootKind root)
    {
        var opaque = UnitTable.Start(root).Next(OperatorKind.WhereIndexed)!;

        Assert.Same(opaque, UnitTable.Start(root).Next(OperatorKind.SelectIndexed));
        var selected = opaque.Next(OperatorKind.Select)!;
        Assert.Equal("IEnumerableSelectIterator", selected.ReferenceClass);
        Assert.Same(selected, selected.Next(OperatorKind.Select));
        Assert.Same(opaque, selected.Next(OperatorKind.WhereIndexed));
        Assert.Same(opaque, selected.Next(OperatorKind.SelectIndexed));
        OperatorKind[] refused =
        [
            OperatorKind.Skip, OperatorKind.Take, OperatorKind.Append, OperatorKind.Prepend, OperatorKind.Concat,
        ];
        Assert.All(refused, op => Assert.Null(opaque.Next(op)));
        Assert.All(refused, op => Assert.Null(selected.Next(op)));
        var emissions = StatePaths.From(opaque).Keys
            .SelectMany(state => Enum.GetValues<TerminalKind>().Select(terminal => state.Answer(terminal)))
            .Select(emission => emission!.Value.ToString())
            .Distinct()
            .ToList();
        Assert.Contains("GrownToList", emissions);
        Assert.All(emissions, emission => Assert.DoesNotContain(
            NotForward, part => emission.Contains(part, StringComparison.Ordinal)));
    }
}
