using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericCallSiteTests
{
    public static TheoryData<string, bool> Cases => GenericCases.Cases;

    [Theory]
    [MemberData(nameof(Cases))]
    public void ChainInAGenericMethodIsInterceptedEqualsSystemLinqAndTheReportSaysSo(string name, bool overList)
    {
        var item = GenericCases.All.Single(candidate => candidate.Name == name);
        var source = item.Program(overList);

        var result = Parity.Intercepted(source);
        var run = Harness.Report(source);

        var chain = Assert.Single(ReportReader.Chains(run.Report));
        var entry = Assert.Single(run.Report, diagnostic => diagnostic.Id != ReportDescriptors.SummaryId);
        Assert.Equal(item.Interceptors, Parity.InterceptorCount(result));
        Assert.Equal(Microsoft.CodeAnalysis.DiagnosticSeverity.Info, entry.Severity);
        Assert.Equal(ReportDescriptors.InterceptedId, chain.Id);
        Assert.Empty(chain.Reason);
    }
}
