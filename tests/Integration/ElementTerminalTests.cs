using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ElementTerminalTests
{
    public static TheoryData<string, bool> Forms
    {
        get
        {
            var data = new TheoryData<string, bool>();
            foreach (var method in new[] { "ElementAt", "ElementAtOrDefault", "Contains" })
            {
                data.Add(method, false);
                data.Add(method, true);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void EveryChainOfFourLinksGivesWhatSystemLinqGivesForEveryArgumentAndLength(
        string method,
        bool overList)
    {
        var sites = ElementTerminalPrograms.Sites();

        var result = Parity.Intercepted(ElementTerminalPrograms.Source(method, overList));

        Assert.Null(result.Failure);
        Assert.Equal(sites.Sum(site => site.Chain.Length + 1), Parity.InterceptorCount(result));
    }
}
