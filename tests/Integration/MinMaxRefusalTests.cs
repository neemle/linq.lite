using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MinMaxRefusalTests
{
    private const string P = "x => T.P(x)";

    private const string F = "x => T.F(x)";

    // One chain per partition state whose last element type is not int.
    private static readonly string[] Behind =
    [
        "new long[] { 3, 1, 2 }.Skip(1)",
        "a.Skip(1).Select(x => (double)T.F(x))",
        "a.Select(x => (decimal)T.F(x)).Take(2)",
        "a.Skip(1).Select(x => (int?)T.F(x)).Where(x => x > 0)",
        "a.Select(x => (long)T.F(x)).Where(x => x > 0).Skip(1)",
        "a.Where(" + P + ").Skip(1).Select(x => \"s\" + T.F(x))",
        "new List<int>(a).Where(" + P + ").Take(2).Select(x => (long)T.F(x))",
    ];

    public static TheoryData<string, string> Forms => new()
    {
        { "Min", "Console.WriteLine(a.Min());" },
        { "Min", "Console.WriteLine(new List<int>(a).Min());" },
        { "Max", "Console.WriteLine(a.Max());" },
        { "Max", "Console.WriteLine(new List<int>(a).Max());" },
    };

    public static TheoryData<string> Reduced
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var method in new[] { "Min", "Max" })
            {
                data.Add("Console.WriteLine(a.Select(x => (long)T.F(x))." + method + "());");
                data.Add("Console.WriteLine(a.Select(x => (double)T.F(x))." + method + "());");
                data.Add("Console.WriteLine(a.Select(x => (decimal)T.F(x))." + method + "());");
                data.Add("Console.WriteLine(a.Select(x => (int?)T.F(x))." + method + "());");
                data.Add("Console.WriteLine(a.Select(x => \"s\" + T.F(x))." + method + "());");
                data.Add("Console.WriteLine(a.Where(" + P + ")." + method + "(" + F + "));");
                data.Add("Console.WriteLine(a.Select(" + F + ")." + method + "(Comparer<int>.Default));");
                data.Add("Console.WriteLine(a.Select(" + F + ")." + method + "<int>());");
                foreach (var behind in Behind)
                {
                    data.Add("Console.WriteLine(" + behind + "." + method + "());");
                }

                data.Add("Console.WriteLine(a.Skip(1)." + method + "(" + F + "));");
                data.Add("Console.WriteLine(a.Where(" + P + ").Skip(1)." + method + "(Comparer<int>.Default));");
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Reduced))]
    public void AnOverloadOverAnotherTypeASelectorOrAComparerIsInterceptedBehindAChain(string statement) =>
        Parity.Intercepted(ChainPrograms.Wrap(ChainPrograms.Array(3), statement));

    [Theory]
    [MemberData(nameof(Forms))]
    public void ATerminalOnTheSourceStaysOnSystemLinqAndIsReportedRefusedAtTheTerminal(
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
