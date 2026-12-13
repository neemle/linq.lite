using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericAllocationTests
{
    public static TheoryData<string, string, bool> Cases
    {
        get
        {
            var data = new TheoryData<string, string, bool>();
            foreach (var shape in GenericShapes.All)
            {
                foreach (var element in GenericElements.All)
                {
                    foreach (var overList in new[] { false, true })
                    {
                        data.Add(shape.Name, element.Name, overList);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ChainInAGenericMethodAllocatesNoMoreThanTheSameChainOverTheClosedTypeAndNothingBeyondTheResult(
        string shapeName,
        string elementName,
        bool overList)
    {
        var shape = GenericShapes.Named(shapeName);
        var element = GenericElements.Named(elementName);

        var generic = Measure(Harness.Run(GenericPrograms.Allocation(shape, element, overList, true)));
        var closed = Measure(Harness.Run(GenericPrograms.Allocation(shape, element, overList, false)));
        var classic = Measure(Harness.Classic(GenericPrograms.Allocation(shape, element, overList, true)));

        TestContext.Current.TestOutputHelper?.WriteLine(
            shapeName + " " + elementName + (overList ? " list" : " array") + ": off "
            + classic.Describe() + ", on " + generic.Describe() + ", closed type " + closed.Describe());
        Assert.True(classic.Worst > 0, "System.Linq allocates for " + shapeName);
        Assert.Equal(closed, generic);
        Assert.True(generic.Worst <= classic.Worst);
        Assert.True(generic.Total <= classic.Total);
        if (!shape.IsList)
        {
            Assert.Equal(0, generic.Worst);
            Assert.Equal(0, generic.Total);
        }
    }

    private static Measurement Measure(HarnessResult result)
    {
        Assert.Null(result.Failure);
        return Measurement.Of(result);
    }
}
