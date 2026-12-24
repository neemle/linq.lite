// The same source with the generator off and on, with every reported chain intercepted at every link.
using Xunit;

namespace LinqLite.Integration.Tests;

internal static class ContinuedTerminalRun
{
    public static HarnessResult Intercepted(string source, params string[] chains)
    {
        var run = Harness.Report(source);
        var result = Parity.AssertIntercepted(Harness.Classic(source), run.Result);
        var entries = ReportReader.Chains(run.Report);

        Assert.All(entries, entry => Assert.Equal("Intercepted", entry.Outcome));
        Assert.Equal(chains.Order(StringComparer.Ordinal), entries.Select(e => e.Chain).Order(StringComparer.Ordinal));
        ReportAgreementTests.AssertAgreement(source, run);
        return result;
    }
}
