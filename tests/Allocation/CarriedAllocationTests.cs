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

    private static void AssertNoMore(CarriedKind kind, IReadOnlyCollection<CarriedRow> rows)
    {
        var source = CarriedPrograms.Measured(kind, rows);
        var classic = Read(Harness.Classic(source));
        var generated = Read(Harness.Run(source));

        Assert.NotEmpty(classic);
        Assert.Equal(classic.Select(row => row.Label), generated.Select(row => row.Label));
        var over = classic.Zip(generated)
            .Where(pair => pair.Second.Steady > pair.First.Steady
                || pair.Second.First > pair.First.First + FirstCallAllowance)
            .Select(pair => pair.ToString());
        Assert.Empty(over);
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
