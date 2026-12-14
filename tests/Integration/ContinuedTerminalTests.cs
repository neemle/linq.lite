using System.Globalization;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ContinuedTerminalTests
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Mapped = "a.Where(x => x > 1).Select(x => x * 3)";

    public static TheoryData<bool, string, string> Cases
    {
        get
        {
            var data = new TheoryData<bool, string, string>();
            foreach (var overList in new[] { false, true })
            {
                data.Add(overList, "a.Where(x => x > 1).Count().ToString()", "Where.Count");
                data.Add(overList, Mapped + ".Sum().ToString()", "Where.Select.Sum");
                data.Add(overList, "a.Where(x => x > 1).Count().CompareTo(1)", "Where.Count");
                data.Add(overList, "a.Where(x => x > 1).ToList().Count", "Where.ToList");
                data.Add(overList, "a.Select(x => x * 3).ToList().Capacity", "Select.ToList");
                data.Add(overList, "(a.Where(x => x > 1).Count()).ToString()", "Where.Count");
                data.Add(overList, "a.Where(x => x > 1).ToList()[0]", "Where.ToList");
                data.Add(overList, "a.Where(x => x > 1).Count() + 1", "Where.Count");
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void TerminalThatIsNotTheOutermostCallIsInterceptedAndTheReportSaysSo(
        bool overList,
        string chain,
        string name)
    {
        var declaration = overList ? "List<int> a = new() { 1, 2, 3, 4 };" : "int[] a = { 1, 2, 3, 4 };";
        var source = Header + declaration + "\nConsole.WriteLine(" + chain + ");\n";

        var result = Parity.Intercepted(source);
        var run = Harness.Report(source);

        var entry = Assert.Single(run.Report, diagnostic => diagnostic.Id != ReportDescriptors.SummaryId);
        var item = Assert.Single(ReportReader.Chains(run.Report));
        Assert.Equal(DiagnosticSeverity.Info, entry.Severity);
        Assert.Equal(name, item.Chain);
        Assert.NotEmpty(result.GeneratedSources);
        Assert.Empty(item.Reason);
        Assert.Equal("Intercepted " + name, entry.GetMessage(CultureInfo.InvariantCulture));
    }
}
