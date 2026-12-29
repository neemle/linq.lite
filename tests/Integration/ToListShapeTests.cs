using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToListShapeTests
{
    private static readonly string[] IdentityChains = ["S", "SS", "W", "WS"];

    private static readonly string[] CallSiteChains = ["S", "W", "WS"];

    private static readonly string Identity = Lines("same False", "sourceKept True", "resultKept True");

    private static readonly string CallSite = Lines("distinct True", "unchanged True", "isolated True");

    public static TheoryData<string, bool, string, int> IdentityCases => Cases(IdentityChains);

    public static TheoryData<string, bool, string, int> CallSiteCases => Cases(CallSiteChains);

    [Theory]
    [MemberData(nameof(IdentityCases))]
    public void ToListReturnsANewListThatSharesNothingWithTheSource(
        string name,
        bool overList,
        string operators,
        int length)
    {
        var shape = CallShapes.Named(name);
        var chain = CallShapePrograms.Chain(shape, "a", operators) + ".ToList()";
        var setup = CallShapePrograms.Setup(shape);
        var source = ToListIdentityPrograms.Source(overList, length, setup, chain, CallShapePrograms.Silent);

        var classic = Harness.Classic(source);
        var generated = Parity.Intercepted(source);

        Assert.Equal(Identity, classic.Output);
        Assert.Equal(Identity, generated.Output);
    }

    [Theory]
    [MemberData(nameof(CallSiteCases))]
    public void RepeatedCallsOfOneCallSiteReturnIndependentListsThatKeepTheirContents(
        string name,
        bool overList,
        string operators,
        int length)
    {
        var shape = CallShapes.Named(name);
        var chain = CallShapePrograms.Chain(shape, "a", operators) + ".ToList()";
        var setup = CallShapePrograms.Setup(shape);
        var source = ToListCallSitePrograms.Source(overList, length, setup, chain, CallShapePrograms.Silent);

        var classic = Harness.Classic(source);
        var generated = Parity.Intercepted(source, left: ToListCallSitePrograms.Left);

        Assert.Equal(CallSite, classic.Output);
        Assert.Equal(CallSite, generated.Output);
    }

    private static TheoryData<string, bool, string, int> Cases(string[] chains)
    {
        var data = new TheoryData<string, bool, string, int>();
        foreach (var shape in CallShapes.All.Where(shape => !shape.NeedsClass && shape.Name != "lambda"))
        {
            foreach (var overList in new[] { false, true })
            {
                foreach (var operators in chains.Where(shape.Supports))
                {
                    foreach (var length in new[] { 0, 1, 5 })
                    {
                        data.Add(shape.Name, overList, operators, length);
                    }
                }
            }
        }

        return data;
    }

    private static string Lines(params string[] lines) =>
        string.Concat(lines.Select(line => line + Environment.NewLine));
}
