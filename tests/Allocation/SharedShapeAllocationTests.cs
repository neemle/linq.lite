using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SharedShapeAllocationTests
{
    private static readonly string[] Releasing = ["null link", "null terminal", "throwing lambda"];

    private static readonly string[] Abandoning = ["throwing link argument", "throwing terminal argument"];

    public static TheoryData<string, bool> Steady
    {
        get
        {
            var data = new TheoryData<string, bool>();
            foreach (var row in SharedShapeAllocationPrograms.Rows.Keys)
            {
                data.Add(row, false);
                data.Add(row, true);
            }

            return data;
        }
    }

    public static TheoryData<string, bool, bool> Faults
    {
        get
        {
            var data = new TheoryData<string, bool, bool>();
            foreach (var fault in Releasing.Concat(Abandoning))
            {
                foreach (var generic in new[] { false, true })
                {
                    data.Add(fault, generic, false);
                    data.Add(fault, generic, true);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Steady))]
    public void SitesOfOneShapeAllocateNothingAfterWarmUpAndKeepNothing(string row, bool overList)
    {
        var source = SharedShapeAllocationPrograms.SteadyState(row, overList);

        var classic = Run(Harness.Classic(source));
        var run = Harness.Run(source);
        var generated = Run(run);

        Assert.Equal(SharedShapeAllocationPrograms.Rows[row].Sources, run.GeneratedSources.Length);
        Assert.True(classic[0] > 0);
        Assert.Equal(classic[2], generated[2]);
        Assert.Equal(0, generated[0]);
        Assert.Equal(0, generated[1]);
        Assert.True(generated[3] > 0);
        Assert.Equal(0, generated[4]);
    }

    [Theory]
    [MemberData(nameof(Faults))]
    public void AFaultAtOneSiteCostsTheOtherSiteNothingAndTheSameSiteAtMostOneBuild(
        string fault,
        bool generic,
        bool overList)
    {
        var source = SharedShapeAllocationPrograms.AfterAFault(fault, generic, overList);

        var run = Harness.Run(source);
        var generated = Run(run);

        Assert.Single(run.GeneratedSources);
        Assert.Equal(0, generated[0]);
        Assert.Equal(0, generated[2]);
        Assert.Equal(2, generated[3]);
        Assert.Equal(0, generated[4]);
        if (Releasing.Contains(fault))
        {
            Assert.Equal(0, generated[1]);
        }
    }

    private static long[] Run(HarnessResult result)
    {
        Assert.Empty(result.Diagnostics);
        Assert.Null(result.Failure);
        return [.. result.Output.Trim().Split(' ').Select(long.Parse)];
    }
}
