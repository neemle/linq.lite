using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CarriedAllocationTests
{
    private const int FirstCallAllowance = 48;

    private static readonly OperatorKind[] Straight = [OperatorKind.Where, OperatorKind.Skip, OperatorKind.Take];

    [Fact]
    public void AChainOverAnAnonymousTypeAllocatesNoMoreThanSystemLinq() =>
        AssertNoMore(CarriedKind.Anonymous, [.. CarriedRow.Over(Straight)]);

    [Fact]
    public void AnItemOfAPrivateStructIsNotBoxed() => AssertNoMore(
        CarriedKind.PrivateStruct,
        [.. CarriedRow.Over(OperatorKind.Append, OperatorKind.Prepend, OperatorKind.Concat)]);

    [Fact]
    public void ASelectToAnAnonymousTypeAllocatesNoMoreThanSystemLinq() => AssertNoMore(
        CarriedKind.Class, [.. CarriedRow.Over(OperatorKind.Select, OperatorKind.Where, OperatorKind.Skip)]);

    [Fact]
    public void ATypeHiddenByASelectAllocatesNoMoreThanSystemLinq() => AssertNoMore(
        CarriedKind.Class,
        [
            .. CarriedRow.Behind("Select(x => x.V)."),
            .. CarriedRow.Behind("Select(x => new { W = x }).Select(y => y.W.V)."),
        ]);

    [Fact]
    public void ACarriedAccumulatorBehindSkipTakeOrAnIndexLinkAllocatesNoMoreThanSystemLinq() =>
        AssertNoMore(CarriedKind.PrivateStruct, [.. CarriedRow.Windowed]);

    [Fact]
    public void AChainOverAnObsoleteStructAllocatesNoMoreThanSystemLinq() => AssertNoMore(
        CarriedKind.ObsoleteStruct, [.. CarriedRow.Over(OperatorKind.Select, OperatorKind.Where, OperatorKind.Skip)]);

    [Fact]
    public void AChainOverDynamicAllocatesNoMoreThanSystemLinq() => AssertNoMore(
        CarriedKind.Dynamic,
        [
            .. from root in new[] { RootKind.Array, RootKind.List }
            from call in new[] { "Count()", "ToList()", "ToArray()", "First()", "Any(x => H.Hit(true))" }
            select new CarriedRow(root, "Where(x => H.Hit(true))." + call),
        ]);

    [Fact]
    public void AChainOverAOneElementTupleOfAPrivateTypeAllocatesNoMoreThanSystemLinq() => AssertNoMore(
        CarriedKind.OneElementTuple,
        [
            .. from root in new[] { RootKind.Array, RootKind.List }
            from call in new[]
            {
                "Where(x => H.Hit(x.Item1.V != 2)).Count()",
                "Where(x => H.Hit(x.Item1.V != 2)).ToList()",
                "Where(x => H.Hit(x.Item1.V > 2)).First()",
                "Select(x => x.Item1).Where(x => H.Hit(x.V != 2)).ToArray()",
                "Skip(1).Take(3).Last()",
            }
            select new CarriedRow(root, call),
        ]);

    [Fact]
    public void ASetADictionaryOrAComparisonOfACarriedTypeAllocatesNoMoreThanSystemLinq() =>
        AssertNoMore(CarriedKind.Anonymous, [.. CarriedRow.Stored]);

    private static void AssertNoMore(CarriedKind kind, IReadOnlyCollection<CarriedRow> rows)
    {
        var source = CarriedPrograms.Measured(kind, rows);
        var classic = Read(Harness.Classic(source));
        var generated = Read(Harness.Run(source));

        Assert.NotEmpty(classic);
        Assert.Equal(classic.Select(row => row.Label), generated.Select(row => row.Label));
        // The whole list is the message: a collection assertion cuts a row before its bytes.
        var over = classic.Zip(generated)
            .Select((pair, at) => (Classic: pair.First, Generated: pair.Second, At: at))
            .Where(row => row.Generated.Steady > row.Classic.Steady
                || row.Generated.First > row.Classic.First + FirstCallAllowance)
            .Select(row => $"row {row.At} of {classic.Count}: System.Linq {row.Classic}, generated {row.Generated}")
            .ToList();
        Assert.True(over.Count == 0, string.Join(Environment.NewLine, over));
    }

    private static List<(string Label, long First, long Steady)> Read(HarnessResult result)
    {
        Assert.Empty(result.Diagnostics);
        Assert.Null(result.Failure);
        return
        [
            .. result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split('|'))
                .Select(parts => (parts[0], long.Parse(parts[1]), long.Parse(parts[2]))),
        ];
    }
}
