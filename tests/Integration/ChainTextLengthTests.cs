using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChainTextLengthTests
{
    private const int Short = 16;

    public static TheoryData<RootKind, string, TerminalKind> Patterns()
    {
        string[] patterns = ["W", "S", "WS", "T", "K", "SK", "SKT", "WT", "WST", "XY", "SSSK"];
        var rows = new TheoryData<RootKind, string, TerminalKind>();
        foreach (var pattern in patterns)
        {
            rows.Add(RootKind.Array, pattern, TerminalKind.Count);
            rows.Add(RootKind.List, pattern, TerminalKind.ToList);
            rows.Add(RootKind.Array, pattern, TerminalKind.CountPredicate);
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(Patterns))]
    public void TheTextOfAClosedChainGrowsWithItsLengthAndNotFaster(
        RootKind root,
        string pattern,
        TerminalKind terminal)
    {
        var shorter = Length(root, pattern, Short, terminal);
        var middle = Length(root, pattern, 2 * Short, terminal);
        var longer = Length(root, pattern, 4 * Short, terminal);

        var step = middle - shorter;
        Assert.True(step > 0);
        Assert.InRange(longer - middle, 1.8 * step, 2.25 * step);
    }

    [Fact]
    public void TheTextOfAGenericChainWithoutASelectGrowsWithItsLengthAndNotFaster()
    {
        int[] lengths =
        [
            .. new[] { Short, 2 * Short, 4 * Short }.Select(links => Emitter
                .Emit(EmitterPlans.Generic(new string('W', links), TerminalKind.ToList)).Render().Length),
        ];

        var step = lengths[1] - lengths[0];
        Assert.InRange(lengths[2] - lengths[1], 1.8 * step, 2.25 * step);
    }

    [Fact]
    public void ANullCheckOverManyCarriersCallsTheReleaseOfTheLastOne()
    {
        var document = Emitter.Emit(EmitterPlans.Build("WWWWWWWW", TerminalKind.CountPredicate)).Render();

        Assert.Equal(4, Count(document, "internal void Release(ref Carrier? slot)"));
        Assert.Equal(3, Count(document, "this._prev!.Release(ref slot);"));
        Assert.Equal(1, Count(document, "Volatile.Write(ref slot, this);"));
    }

    [Fact]
    public void ASkipOverThreeCarriersFoldsTheCountsThroughThem()
    {
        var document = Emitter.Emit(EmitterPlans.Build("STSTSTSK", TerminalKind.Count)).Render();

        const string bounds = "internal void Bounds(ref int lower, ref int upper, ref bool bare, int length)";
        Assert.Equal(3, Count(document, bounds));
        Assert.Equal(3, Count(document, "internal int Measure()"));
    }

    private static int Length(RootKind root, string pattern, int links, TerminalKind terminal)
    {
        var chain = string.Concat(Enumerable.Range(0, links).Select(link => pattern[link % pattern.Length]));
        var plan = EmitterPlans.Build(chain, terminal) with { Root = root };
        Assert.True(Emitter.Check(plan).Accepted, chain);
        return Emitter.Emit(plan).Render().Length;
    }

    private static int Count(string document, string text) => document.Split(text).Length - 1;
}
