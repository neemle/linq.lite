using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(AllocationCollection.Name)]
public sealed class GenericAllocationTests
{
    private const int MaxExplanations = 3;

    private static int explanations;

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
        var seen = "off " + classic.Describe() + ", on " + generic.Describe() + ", closed " + closed.Describe()
            + (Holds(shape, generic, closed, classic) ? string.Empty : Explained(shape, element, overList));
        Assert.True(generic.Total <= closed.Total, seen);
        Assert.True(generic.Worst <= classic.Worst, seen);
        Assert.True(generic.Total <= classic.Total, seen);
        if (!shape.IsList)
        {
            Assert.True(generic.Worst == 0, seen);
            Assert.True(generic.Total == 0, seen);
        }
    }

    private static bool Holds(GenericShape shape, Measurement generic, Measurement closed, Measurement classic) =>
        generic.Total <= closed.Total && generic.Worst <= classic.Worst && generic.Total <= classic.Total
        && (shape.IsList || generic.Worst == 0 && generic.Total == 0);

    private static string Explained(GenericShape shape, GenericElement element, bool overList) =>
        Interlocked.Increment(ref explanations) > MaxExplanations
            ? string.Empty
            : AllocationDiagnostics.Explain(GenericPrograms.Allocation(shape, element, overList, true, diagnose: true));

    private static Measurement Measure(HarnessResult result)
    {
        Assert.Null(result.Failure);
        Assert.True(int.Parse(result.Output.Trim().Split(' ')[2]) >= 3, "too few passes without a collection");
        return Measurement.Of(result);
    }
}
