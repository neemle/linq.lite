using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CallShapeTests
{
    private static readonly string[] Terminals = ["Count", "Sum", "CountPredicate", "AnyPredicate", "AllPredicate"];

    public static TheoryData<string, bool, string, int> Cases
    {
        get
        {
            var data = new TheoryData<string, bool, string, int>();
            foreach (var shape in CallShapes.All)
            {
                foreach (var overList in new[] { false, true })
                {
                    foreach (var terminal in Terminals)
                    {
                        foreach (var length in new[] { 0, 1, 5 })
                        {
                            data.Add(shape.Name, overList, terminal, length);
                        }
                    }
                }
            }

            return data;
        }
    }

    public static TheoryData<string, bool, string> Sites
    {
        get
        {
            var data = new TheoryData<string, bool, string>();
            foreach (var shape in CallShapes.All)
            {
                foreach (var overList in new[] { false, true })
                {
                    foreach (var terminal in Terminals)
                    {
                        data.Add(shape.Name, overList, terminal);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ChainWithTheArgumentShapePrintsWhatSystemLinqPrints(
        string name,
        bool overList,
        string terminal,
        int length)
    {
        var source = CallShapePrograms.Output(CallShapes.Named(name), overList, terminal, length);

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
        Assert.NotEmpty(result.Output);
        Assert.Equal(3, Parity.InterceptorCount(result));
    }

    [Theory]
    [MemberData(nameof(Sites))]
    public void ReportListsTheChainWithTheArgumentShapeAsInterceptedOnce(string name, bool overList, string terminal)
    {
        var source = CallShapePrograms.Output(CallShapes.Named(name), overList, terminal, 5);

        var run = Harness.Report(source);

        var chain = Assert.Single(ReportReader.Chains(run.Report));
        Assert.Equal(ReportDescriptors.InterceptedId, chain.Id);
        Assert.Equal("Intercepted", chain.Outcome);
        Assert.Empty(chain.Reason);
        Assert.Equal("Where.Select." + CallShapePrograms.LinkName(terminal), chain.Chain);
    }

    [Theory]
    [MemberData(nameof(Sites))]
    public void TheGeneratedChainNamesTheRootOfTheCallSite(string name, bool overList, string terminal)
    {
        var program = CallShapePrograms.Output(CallShapes.Named(name), overList, terminal, 5);
        var source = Assert.Single(Harness.Run(program).GeneratedSources);

        Assert.Equal(overList, source.Contains("System.Collections.Generic.List<int>", StringComparison.Ordinal));
        Assert.Equal(!overList, source.Contains("int[]", StringComparison.Ordinal));
    }
}
