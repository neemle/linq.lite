using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MinMaxTests
{
    public static TheoryData<string, bool> Forms
    {
        get
        {
            var data = new TheoryData<string, bool>();
            foreach (var method in new[] { "Min", "Max" })
            {
                data.Add(method, false);
                data.Add(method, true);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void EveryChainOfFourLinksGivesWhatSystemLinqGivesForEveryDataSetAndEveryArmedLambda(
        string method,
        bool overList)
    {
        var sites = MinMaxPrograms.Sites();

        var result = Parity.Intercepted(MinMaxPrograms.Source(method, overList));

        Assert.Null(result.Failure);
        Assert.Equal(sites.Sum(site => site.Chain.Length + 1), Parity.InterceptorCount(result));
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.NotEqual(0, rows.Count(row => row.EndsWith("|Sequence contains no elements", StringComparison.Ordinal)));
        Assert.NotEqual(0, rows.Count(row => row.EndsWith("|armed", StringComparison.Ordinal)));
        Assert.NotEqual(0, rows.Count(row => row.EndsWith("= " + Extreme(method), StringComparison.Ordinal)));
        var changed = rows.Count(row => row.Contains("Collection was modified", StringComparison.Ordinal));
        Assert.Equal(overList, changed != 0);
    }

    private static string Extreme(string method) =>
        method == "Min" ? int.MinValue.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : int.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
