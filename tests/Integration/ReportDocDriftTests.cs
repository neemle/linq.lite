using System.Globalization;
using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReportDocDriftTests
{
    private static string Text => File.ReadAllText(Path.Combine(RepoRoot.Find(), "docs", "interception.md"));

    [Fact]
    public void EveryRefusalReasonIsListedInTheDocAndEveryListedReasonExists()
    {
        var text = Text;
        var documented = text[text.IndexOf("## Reasons", StringComparison.Ordinal)..].Split('\n')
            .Where(line => line.StartsWith("- `", StringComparison.Ordinal))
            .Select(line => line[3..line.IndexOf('`', 3)])
            .ToList();

        Assert.Equal(Enum.GetNames<RefusalReason>().Order(), documented.Order());
    }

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
