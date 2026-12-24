using System.Globalization;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReportDocDriftTests
{
    private static string Text => File.ReadAllText(Path.Join(RepoRoot.Find(), "docs", "interception.md"));

    [Theory]
    [InlineData(ReportDescriptors.InterceptedId)]
    [InlineData(ReportDescriptors.RefusedId)]
    [InlineData(ReportDescriptors.SummaryId)]
    public void EveryReportIdIsInTheDocTableAndInsideTheReportRange(string id)
    {
        Assert.Contains("| `" + id + "` |", Text, StringComparison.Ordinal);
        Assert.InRange(int.Parse(id[3..], CultureInfo.InvariantCulture), 1, 99);
    }

    [Fact]
    public void DescriptorsAreInfoAndDisabledByDefault()
    {
        foreach (var descriptor in new[] { ReportDescriptors.Intercepted, ReportDescriptors.Refused,
            ReportDescriptors.Summary })
        {
            Assert.Equal(DiagnosticSeverity.Info, descriptor.DefaultSeverity);
            Assert.False(descriptor.IsEnabledByDefault);
        }
    }
}
