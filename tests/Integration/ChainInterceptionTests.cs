using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChainInterceptionTests
{
    public static TheoryData<string, int> Cases
    {
        get
        {
            var data = new TheoryData<string, int>();
            foreach (var name in ChainPrograms.Names)
            {
                foreach (var length in ChainPrograms.Lengths)
                {
                    data.Add(name, length);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void InterceptedChainPrintsWhatSystemLinqPrints(string name, int length)
    {
        var result = Parity.Intercepted(ChainPrograms.Source(name, length));

        Assert.Null(result.Failure);
        Assert.NotEmpty(result.Output);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void GeneratedSourceHasOneInterceptorPerLink(string name, int length)
    {
        var result = Parity.Intercepted(ChainPrograms.Source(name, length));

        Assert.Single(result.GeneratedSources);
        Assert.Equal(ChainPrograms.Links(name), Parity.InterceptorCount(result));
    }
}
