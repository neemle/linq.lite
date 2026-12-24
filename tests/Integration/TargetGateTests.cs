using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class TargetGateTests
{
    private const string NetCore = ".NETCoreApp";

    private const string NoChain = "System.Console.WriteLine(1);\n";

    private static readonly string Source = ChainPrograms.Source("WhereSelectSum", 5);

    private static readonly string TwoChains =
        ChainPrograms.Wrap(ChainPrograms.Array(5),
            "Console.WriteLine(a.Where(x => T.P(x)).Count());\nConsole.WriteLine(a.Select(x => T.F(x)).Sum());");

    private static readonly string LongChain =
        ChainPrograms.Wrap(ChainPrograms.Array(3), "Run(a); static void Run<U>(U[] s) => Console.WriteLine(s"
            + string.Concat(Enumerable.Repeat(".Select(x => new[] { x })", ChainLimit.CallsBeforeTheLast + 1))
            + ".Count());");

    private static readonly CSharpCompilationOptions Off = new(OutputKind.ConsoleApplication);

    public static TheoryData<string?, string?> Supported => new()
    {
        { null, null }, { null, "v8.0" }, { string.Empty, string.Empty }, { "  ", "v8.0" },
        { NetCore, "v10.0" }, { NetCore, "v11.0" }, { NetCore, "v10" }, { ".netcoreapp", "v10.0" },
    };

    public static TheoryData<string?, string?> Unreadable => new()
    {
        { NetCore, null }, { NetCore, string.Empty }, { NetCore, "8.0" }, { NetCore, "v" }, { NetCore, "vx.y" },
        { NetCore, "v8.x" }, { NetCore, "v8.0.1" }, { NetCore, "v-8.0" }, { NetCore, "v 8.0" },
        { NetCore, "v9." }, { NetCore, "v99999999999999999999.0" }, { NetCore, "{0}" },
    };

    public static TheoryData<string, string?, string> Unsupported => new()
    {
        { NetCore, "v9.0", ".NETCoreApp v9.0" },
        { NetCore, "v8.0", ".NETCoreApp v8.0" },
        { NetCore, "v9", ".NETCoreApp v9" },
        { ".NETStandard", "v2.0", ".NETStandard v2.0" },
        { ".NETFramework", "v4.8", ".NETFramework v4.8" },
        { ".NETFramework", null, ".NETFramework" },
        { "{0}", "{1}", "{0} {1}" },
    };

    [Theory]
    [MemberData(nameof(Supported))]
    [MemberData(nameof(Unreadable))]
    public void ATargetNotKnownToBeUnsupportedIsInterceptedAndNotReported(string? identifier, string? version)
    {
        Parity.Intercepted(Source, Properties(identifier, version));
        var run = Report(Source, identifier, version, On(ReportDescriptors.TargetNotSupportedId));

        Assert.Empty(run.Diagnostics);
        Assert.Null(run.Exception);
    }

    [Theory]
    [MemberData(nameof(Unsupported))]
    public void AnUnsupportedTargetGetsNoSourceAndOneInfoNamingIt(string identifier, string? version, string named)
    {
        Parity.Untouched(TwoChains, Properties(identifier, version));
        var run = Report(TwoChains, identifier, version, On(ReportDescriptors.InterceptedId,
            ReportDescriptors.RefusedId, ReportDescriptors.SummaryId, ReportDescriptors.TargetNotSupportedId));

        Assert.Null(run.Exception);
        var diagnostic = Assert.Single(run.Diagnostics);
        Assert.Equal(ReportDescriptors.TargetNotSupportedId, diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Info, diagnostic.Severity);
        Assert.Equal(named, diagnostic.Properties[ReportDescriptors.TargetProperty]);
        Assert.Contains(named, diagnostic.GetMessage(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheReasonIsOffUntilItsIdIsOn()
    {
        var runs = Harness.TrackReport([Source], Properties(NetCore, "v9.0"), Off,
            On(ReportDescriptors.TargetNotSupportedId), Off);

        Assert.Equal([0, 1, 0], runs.Select(run => run.Diagnostics.Length));
        Assert.False(ReportDescriptors.TargetNotSupported.IsEnabledByDefault);
        Assert.Equal(DiagnosticSeverity.Info, ReportDescriptors.TargetNotSupported.DefaultSeverity);
    }

    [Fact]
    public void ACompilationWithNoChainIsNotToldAnything()
    {
        var run = Report(NoChain, NetCore, "v9.0", On(ReportDescriptors.TargetNotSupportedId));

        Assert.Empty(run.Diagnostics);
        Assert.Null(run.Exception);
    }

    [Theory]
    [InlineData("LinqLiteEnabled", "false")]
    [InlineData("LinqLiteEmbedded", "true")]
    public void AnExplicitOffStaysSilentOnAnUnsupportedTarget(string property, string value)
    {
        var properties = Properties(NetCore, "v9.0");
        properties[property] = value;

        var run = Harness.TrackReport([Source], properties, On(ReportDescriptors.TargetNotSupportedId))[0];

        Assert.Empty(run.Diagnostics);
        Assert.Null(run.Exception);
    }

    [Theory]
    [InlineData("v9.0", 0)]
    [InlineData("v10.0", 1)]
    public void OnlyASupportedTargetIsWarnedAboutALongChain(string version, int warnings)
    {
        var run = Report(LongChain, NetCore, version, Off);

        Assert.Equal(warnings, run.Diagnostics.Count(d => d.Id == ReportDescriptors.ChainTooLongId));
        Assert.Null(run.Exception);
    }

    private static GeneratorRunResult Report(string source, string? identifier, string? version,
        CSharpCompilationOptions options) =>
        Harness.TrackReport([source], Properties(identifier, version), options)[0];

    // Provenance: item LINQ-331, rule 803 pass FULL, round 2.
    [Fact]
    public void AUserDefinedEnumerableMethodIsNotAChain()
    {
        const string source = """
            #pragma warning disable CS0436
            namespace System.Linq
            {
                public static class Enumerable
                {
                    public static void Hello() { }
                }
            }

            class Program
            {
                static void Main() => System.Linq.Enumerable.Hello();
            }
            """;

        var supported = Report(source, NetCore, "v10.0",
            On(ReportDescriptors.InterceptedId, ReportDescriptors.RefusedId,
               ReportDescriptors.SummaryId));
        var unsupported = Report(source, NetCore, "v9.0",
            On(ReportDescriptors.TargetNotSupportedId));

        Assert.Null(supported.Exception);
        Assert.Empty(supported.Diagnostics);
        Assert.Null(unsupported.Exception);
        Assert.Empty(unsupported.Diagnostics); // Currently receives LQL0004.
    }

    [Fact]
    public void AnEnumerableMethodOfALibraryOtherThanTheFrameworksIsNotAChain()
    {
        var library = Harness.Library(
            "namespace System.Linq { public static class Enumerable { public static void Hello() { } } }");
        const string source = "extern alias own;\nown::System.Linq.Enumerable.Hello();\n";

        var run = Harness.ReportBeside(library.WithAliases(["own"]), source, Properties(NetCore, "v9.0"),
            On(ReportDescriptors.TargetNotSupportedId));

        Assert.Null(run.Exception);
        Assert.Empty(run.Diagnostics);
    }

    private static Dictionary<string, string> Properties(string? identifier, string? version)
    {
        var properties = new Dictionary<string, string>
        {
            ["LinqLiteEnabled"] = "true",
            ["LinqLiteEmbedded"] = "false",
        };
        Add(properties, "TargetFrameworkIdentifier", identifier);
        Add(properties, "TargetFrameworkVersion", version);
        return properties;
    }

    private static void Add(Dictionary<string, string> properties, string name, string? value)
    {
        if (value is not null)
        {
            properties[name] = value;
        }
    }

    private static CSharpCompilationOptions On(params string[] ids) =>
        Off.WithSpecificDiagnosticOptions(ids.ToDictionary(id => id, _ => ReportDiagnostic.Info));
}
