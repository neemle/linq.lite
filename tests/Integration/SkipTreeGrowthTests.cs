using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SkipTreeGrowthTests
{
    private static readonly OperatorKind[] WithTake =
        [OperatorKind.Take, OperatorKind.Where, OperatorKind.Select, OperatorKind.Skip];

    [Fact]
    public void ATakeAfterEverySkipKeepsTheWholeTreeAsSmallAsThatOfOneRepeat()
    {
        var sizes = Enumerable.Range(1, 50)
            .Select(repeats => Size([.. Enumerable.Repeat(WithTake, repeats).SelectMany(links => links)]));

        Assert.All(sizes, size => Assert.Equal(3, size));
    }

    [Theory]
    [InlineData(RootKind.Array, 4)]
    [InlineData(RootKind.List, 4)]
    [InlineData(RootKind.Array, 100)]
    [InlineData(RootKind.List, 100)]
    public void ARepeatPastTheBoundHasNoTreeAndIsAccepted(RootKind root, int repeats)
    {
        OperatorKind[] chain = [.. Enumerable.Repeat(WithTake[1..], repeats).SelectMany(links => links)];

        Assert.Null(SkipTree.Of(root, chain));
        Assert.True(UnitTable.Fold(root, chain, TerminalKind.Sum).Accepted);
    }

    [Theory]
    [InlineData(OperatorKind.Append)]
    [InlineData(OperatorKind.Prepend)]
    [InlineData(OperatorKind.Concat)]
    public void AWrapperBehindARangeAndASkipIsLostAtItsLink(OperatorKind added) => Assert.Equal(
        3, UnitTable.LostLink(RootKind.Array, [OperatorKind.TakeRange, OperatorKind.Where, OperatorKind.Skip, added]));

    [Fact]
    public void SkipsThatKeepEveryStateApartLeaveALongChainOnSystemLinq()
    {
        var links = Enumerable.Repeat(new[] { OperatorKind.Skip, OperatorKind.Distinct }, 25).SelectMany(pair => pair);
        var program = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var list = new List<int>();
            for (var at = 0; at < 40; at++) list.Add(at);
            Console.WriteLine(list
            """ + string.Concat(Enumerable.Repeat(".Skip(1).Distinct()", 25)) + ".Count());\n";

        var classic = Harness.Classic(program);
        var generated = Harness.Run(program);

        Assert.NotNull(UnitTable.LostLink(RootKind.List, links));
        Assert.Null(classic.Failure);
        Assert.Null(generated.Failure);
        Assert.Equal(classic.Output, generated.Output);
        Assert.Empty(generated.GeneratedSources);
    }

    private static int Size(OperatorKind[] chain)
    {
        var seen = new HashSet<SkipTree>(ReferenceEqualityComparer.Instance);
        var pending = new Stack<SkipTree>([SkipTree.Of(RootKind.Array, chain)!]);
        while (pending.TryPop(out var tree))
        {
            if (seen.Add(tree) && tree.Splits)
            {
                pending.Push(tree.Dead!);
                pending.Push(tree.Live!);
            }
        }

        return seen.Count;
    }
}
