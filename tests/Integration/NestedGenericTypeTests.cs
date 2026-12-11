using System.Globalization;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class NestedGenericTypeTests
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Types = """

        sealed class Gen<TItem>
        {
            public sealed class Nest
            {
                public int V { get; init; }
            }
        }
        """;

    private const string ArrayNests = "Gen<string>.Nest[] n = { new() { V = 1 }, new() { V = 2 } };";

    private const string ListNests = "List<Gen<string>.Nest> n = new() { new() { V = 1 }, new() { V = 2 } };";

    private const string Made = "n.Select(i => new Gen<string>.Nest { V = i }).Count()";

    private const string Root = "RootElementNotSupported";

    private const string Text = "TypeTextNotSupported";

    public static TheoryData<string, string, string, string> Cases => new()
    {
        { "array root element", ArrayNests, "n.Where(x => x.V > 1).Count()", Root },
        { "list root element", ListNests, "n.Where(x => x.V > 1).Count()", Root },
        { "array lambda parameter", ArrayNests, "n.Select(x => x.V).Sum()", Root },
        { "list lambda parameter", ListNests, "n.Select(x => x.V).Sum()", Root },
        { "array result", "int[] n = { 1, 2 };", Made, Text },
        { "list result", "List<int> n = new() { 1, 2 };", Made, Text },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void TypeNestedInAGenericTypeStaysOnSystemLinqAndTheReportNamesTheReason(
        string name,
        string declaration,
        string chain,
        string reason)
    {
        var source = Header + declaration + "\nConsole.WriteLine(" + chain + ");\n" + Types;

        Parity.Untouched(source);
        var run = Harness.Report(source);

        var refused = Assert.Single(run.Report, diagnostic => diagnostic.Id == ReportDescriptors.RefusedId);
        Assert.Equal(DiagnosticSeverity.Info, refused.Severity);
        Assert.Equal(reason, refused.Properties[ReportDescriptors.ReasonProperty]);
        var message = refused.GetMessage(CultureInfo.InvariantCulture);
        Assert.StartsWith("Refused [" + reason + "] ", message, StringComparison.Ordinal);
        Assert.True(ReportReader.Chains(run.Report).Length == 1, name);
    }
}
