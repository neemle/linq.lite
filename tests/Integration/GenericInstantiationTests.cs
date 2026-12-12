using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(AllocationCollection.Name)]
public sealed class GenericInstantiationTests
{
    [Fact]
    public void InstantiationsOfOneSiteUsedAlternatelyPrintWhatSystemLinqPrints()
    {
        var run = Parity.Intercepted(GenericInstantiationPrograms.Alternating(4));

        Assert.NotEmpty(run.Output);
    }

    [Fact]
    public void InstantiationsOfOneSiteUsedAlternatelyAllocateNothingAfterWarmUp()
    {
        var source = GenericInstantiationPrograms.AlternatingAllocation();

        var generated = Measure(Harness.Run(source));
        var classic = Measure(Harness.Classic(source));

        TestContext.Current.TestOutputHelper?.WriteLine("off " + classic.Describe() + ", on " + generated.Describe());
        Assert.True(classic.Worst > 0);
        Assert.Equal(0, generated.Worst);
        Assert.Equal(0, generated.Total);
    }

    [Fact]
    public void ASiteCalledFromItsOwnLambdaWithOtherInstantiationsAndRecursivelyPrintsWhatSystemLinqPrints()
    {
        var run = Parity.Intercepted(GenericInstantiationPrograms.Nested());

        Assert.NotEmpty(run.Output);
    }

    private static Measurement Measure(HarnessResult result)
    {
        Assert.Null(result.Failure);
        Assert.True(int.Parse(result.Output.Trim().Split(' ')[2]) >= 3, "too few passes without a collection");
        return Measurement.Of(result);
    }
}
