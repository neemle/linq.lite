using System.Globalization;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ContinuedTerminalTests
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Mapped = "a.Where(x => x > 1).Select(x => x * 3)";

    private const string Shape = "ChainShapeNotSupported";

    public static TheoryData<bool, string, string, string> Cases
    {
        get
        {
            var data = new TheoryData<bool, string, string, string>();
            foreach (var overList in new[] { false, true })
            {
                data.Add(overList, "a.Where(x => x > 1).Count().ToString()", Shape, "Where.Count");
                data.Add(overList, Mapped + ".Sum().ToString()", Shape, "Where.Select.Sum");
                data.Add(overList, "a.Where(x => x > 1).Count().CompareTo(1)", Shape, "Where.Count");
                data.Add(overList, "a.Where(x => x > 1).ToList().Count", Shape, "Where.ToList");
                data.Add(overList, "a.Select(x => x * 3).ToList().Capacity", Shape, "Select.ToList");
                data.Add(overList, "(a.Where(x => x > 1).Count()).ToString()", string.Empty, "Where.Count");
                data.Add(overList, "a.Where(x => x > 1).ToList()[0]", string.Empty, "Where.ToList");
                data.Add(overList, "a.Where(x => x > 1).Count() + 1", string.Empty, "Where.Count");
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void TerminalThatIsNotTheOutermostCallStaysOnSystemLinqAndTheReportSaysWhy(
        bool overList,
        string chain,
        string reason,
        string name)
    {
        var declaration = overList ? "List<int> a = new() { 1, 2, 3, 4 };" : "int[] a = { 1, 2, 3, 4 };";
        var source = Header + declaration + "\nConsole.WriteLine(" + chain + ");\n";

        var result = reason.Length == 0 ? Parity.Intercepted(source) : Parity.Untouched(source);
        var run = Harness.Report(source);

        var entry = Assert.Single(run.Report, diagnostic => diagnostic.Id != ReportDescriptors.SummaryId);
        var item = Assert.Single(ReportReader.Chains(run.Report));
        Assert.Equal(DiagnosticSeverity.Info, entry.Severity);
        Assert.Equal(name, item.Chain);
        Assert.Equal(reason.Length == 0, result.GeneratedSources.Length > 0);
        Assert.Equal(reason, item.Reason);
        Assert.Equal(
            reason.Length == 0 ? "Intercepted " + name : "Refused [" + reason + "] " + name,
            entry.GetMessage(CultureInfo.InvariantCulture));
    }
}
