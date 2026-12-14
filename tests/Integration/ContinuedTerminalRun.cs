// The same source with the generator off and on, with every reported chain intercepted at every link.
using Xunit;

namespace LinqLite.Integration.Tests;

internal static class ContinuedTerminalRun
{
    public static HarnessResult Intercepted(string source, params string[] chains)
    {
        var result = Parity.Intercepted(source);
        var entries = ReportReader.Chains(Harness.Report(source).Report);

        Assert.All(entries, entry => Assert.Equal("Intercepted", entry.Outcome));
        Assert.Equal(chains.Order(StringComparer.Ordinal), entries.Select(e => e.Chain).Order(StringComparer.Ordinal));
        ReportAgreementTests.AssertAgreement(source);
        return result;
    }
}
