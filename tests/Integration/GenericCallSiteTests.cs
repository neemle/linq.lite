using System.Globalization;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericCallSiteTests
{
    public static TheoryData<string, bool> Cases => GenericCases.Cases;

    [Theory]
    [MemberData(nameof(Cases))]
    public void ChainInAGenericMethodEqualsSystemLinqAndTheReportSaysWhatHappened(string name, bool overList)
    {
        var item = GenericCases.All.Single(candidate => candidate.Name == name);
        var source = item.Program(overList);

        var result = item.IsEmitted ? Parity.Intercepted(source) : Parity.Untouched(source);
        var run = Harness.Report(source);

        var chain = Assert.Single(ReportReader.Chains(run.Report));
        var entry = Assert.Single(run.Report, diagnostic => diagnostic.Id != ReportDescriptors.SummaryId);
        Assert.Equal(item.Interceptors, Parity.InterceptorCount(result));
        Assert.Equal(DiagnosticSeverity.Info, entry.Severity);
        if (item.IsEmitted)
        {
            Assert.Equal(ReportDescriptors.InterceptedId, chain.Id);
            Assert.Empty(chain.Reason);
            return;
        }

        Assert.Equal(ReportDescriptors.RefusedId, chain.Id);
        Assert.Equal("GenericPlanNotEmitted", chain.Reason);
        Assert.Equal(item.Expected, entry.GetMessage(CultureInfo.InvariantCulture));
    }
}
