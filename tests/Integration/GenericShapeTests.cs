using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericShapeTests
{
    private static readonly int[] Lengths = [0, 1, 5];

    public static TheoryData<string, string, bool, int> Cases
    {
        get
        {
            var data = new TheoryData<string, string, bool, int>();
            foreach (var shape in GenericShapes.All)
            {
                foreach (var element in GenericElements.All)
                {
                    foreach (var overList in new[] { false, true })
                    {
                        foreach (var length in Lengths)
                        {
                            data.Add(shape.Name, element.Name, overList, length);
                        }
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ChainInAGenericMethodIsInterceptedAndPrintsWhatSystemLinqPrints(
        string shapeName,
        string elementName,
        bool overList,
        int length)
    {
        var shape = GenericShapes.Named(shapeName);
        var source = GenericPrograms.Output(shape, GenericElements.Named(elementName), overList, length);

        var run = Harness.Report(source);
        var classic = Harness.Classic(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(run.Result.Diagnostics);
        Assert.Null(classic.Failure);
        Parity.AssertSame(classic, run.Result);
        Assert.Equal(shape.Interceptors, Parity.InterceptorCount(run.Result));
        var chain = Assert.Single(ReportReader.Chains(run.Report));
        Assert.Equal(ReportDescriptors.InterceptedId, chain.Id);
        Assert.Empty(chain.Reason);
    }
}
