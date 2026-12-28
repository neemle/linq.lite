using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToListCallSiteTests
{
    private static readonly string[] Chains =
    [
        "a.Select(x => x + 1).ToList()",
        "a.Where(x => x % 2 == 1).ToList()",
        "a.Where(x => x % 2 == 1).Select(x => x * 2).ToList()",
    ];

    public static TheoryData<bool, int, int> Cases
    {
        get
        {
            var data = new TheoryData<bool, int, int>();
            foreach (var overList in new[] { false, true })
            {
                for (var chain = 0; chain < Chains.Length; chain++)
                {
                    foreach (var length in new[] { 0, 1, 5 })
                    {
                        data.Add(overList, chain, length);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void RepeatedCallsOfOneCallSiteReturnIndependentListsThatKeepTheirContents(bool overList, int chain,
        int length)
    {
        var source = ToListCallSitePrograms.Source(overList, length, string.Empty, Chains[chain], string.Empty);

        var classic = Harness.Classic(source);
        var generated = Parity.Intercepted(source, left: ToListCallSitePrograms.Left);

        var expected = string.Concat("distinct True", Environment.NewLine, "unchanged True", Environment.NewLine,
            "isolated True", Environment.NewLine);
        Assert.Equal(expected, classic.Output);
        Assert.Equal(expected, generated.Output);
    }
}
