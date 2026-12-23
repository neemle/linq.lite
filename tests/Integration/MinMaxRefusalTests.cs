using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MinMaxRefusalTests
{
    private const string P = "x => T.P(x)";

    private const string F = "x => T.F(x)";

    public static TheoryData<string, string> Forms
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var method in new[] { "Min", "Max" })
            {
                data.Add(method, "Console.WriteLine(a.Select(x => (long)T.F(x))." + method + "());");
                data.Add(method, "Console.WriteLine(a.Select(x => (double)T.F(x))." + method + "());");
                data.Add(method, "Console.WriteLine(a.Select(x => (decimal)T.F(x))." + method + "());");
                data.Add(method, "Console.WriteLine(a.Select(x => (int?)T.F(x))." + method + "());");
                data.Add(method, "Console.WriteLine(a.Select(x => \"s\" + T.F(x))." + method + "());");
                data.Add(method, "Console.WriteLine(a.Where(" + P + ")." + method + "(" + F + "));");
                data.Add(method, "Console.WriteLine(a.Select(" + F + ")." + method + "(Comparer<int>.Default));");
                data.Add(method, "Console.WriteLine(a.Select(" + F + ")." + method + "<int>());");
                data.Add(method, "Console.WriteLine(a." + method + "());");
                data.Add(method, "Console.WriteLine(new List<int>(a)." + method + "());");
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void AFormOtherThanTheIntOverloadStaysOnSystemLinqAndIsReportedRefusedAtTheTerminal(
        string method,
        string statement)
    {
        var source = ChainPrograms.Wrap(ChainPrograms.Array(3), statement);

        Parity.Untouched(source);
        var run = Harness.Report(source);
        var chains = ReportReader.Chains(run.Report);

        var span = statement.Contains("(a." + method + "()", StringComparison.Ordinal)
            && SpanCalls.TakesOverOnAnArray(method);
        Assert.Equal(span ? 0 : 1, chains.Length);
        Assert.All(chains, refused =>
        {
            Assert.Equal(ReportDescriptors.RefusedId, refused.Id);
            Assert.True(refused.Reason == "LinkOutsideUnitTable");
            Assert.True(refused.Link == method);
        });
        Assert.Empty(run.Result.GeneratedSources);
    }

    [Theory]
    [InlineData("Min")]
    [InlineData("Max")]
    public void TheIntOverloadAtTheEndOfAChainIsInterceptedAndReportedAsSuch(string method)
    {
        var source = ChainPrograms.Wrap(
            ChainPrograms.Array(5),
            "Console.WriteLine(a.Where(" + P + ").Select(" + F + ")." + method + "());"
            + "Console.WriteLine(new List<int>(a).Select(" + F + ")." + method + "());");

        var result = Parity.Intercepted(source);
        var chains = ReportReader.Chains(Harness.Report(source).Report);

        Assert.Equal(2, chains.Length);
        Assert.Equal(0, chains.Count(chain => chain.Id != ReportDescriptors.InterceptedId));
        Assert.Equal(5, Parity.InterceptorCount(result));
    }
}
