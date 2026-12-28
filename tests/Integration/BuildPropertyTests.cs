using System.Xml.Linq;
using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class BuildPropertyTests
{
    private static readonly string Source = ChainPrograms.Source("WhereSelectSum", 5);

    public static TheoryData<string> EnabledOff =>
        new(["false", "False", "FALSE", "no", "0", "", "yes", "enabled", "tru", " true "]);

    public static TheoryData<string> EnabledOn => new(["true", "True", "TRUE"]);

    [Fact]
    public void AbsentPropertiesMeanThePropsDefaultsEnabledTrueAndEmbeddedFalse()
    {
        var result = Parity.Intercepted(Source, new Dictionary<string, string>());

        Assert.Equal(3, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("Own.Generated", false)]
    [InlineData("Own.Generated;Neemle.LinqLite.Generated", true)]
    [InlineData("Neemle", true)]
    public void AReferenceWithoutTheBuildAssetsWritesOnlyWhatTheProjectCanCompile(string namespaces, bool written)
    {
        var run = Harness.Unimported(Source, new KeyValuePair<string, string>("InterceptorsNamespaces", namespaces));

        Assert.Equal(written, run.Sources.Length > 0);
        Assert.DoesNotContain(
            run.Output.GetDiagnostics(TestContext.Current.CancellationToken),
            diagnostic => diagnostic.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error);
    }

    [Theory]
    [MemberData(nameof(EnabledOn))]
    public void EnabledTrueInAnyCaseGeneratesTheInterceptors(string value)
    {
        Parity.Intercepted(Source, new Dictionary<string, string> { ["LinqLiteEnabled"] = value });
    }

    [Theory]
    [MemberData(nameof(EnabledOff))]
    public void AnyEnabledValueOtherThanTrueAddsZeroSources(string value)
    {
        var result = Parity.Untouched(Source, new Dictionary<string, string>
        {
            ["LinqLiteEnabled"] = value,
            ["LinqLiteEmbedded"] = "false"
        });

        Assert.Equal(1, result.GeneratorsRun);
    }

    [Fact]
    public void EnabledFalseAddsZeroSourcesWhenEmbeddedIsAbsent()
    {
        Parity.Untouched(Source, new Dictionary<string, string> { ["LinqLiteEnabled"] = "false" });
    }

    [Theory]
    [InlineData("true")]
    [InlineData("True")]
    [InlineData("TRUE")]
    public void EmbeddedTrueAddsZeroSources(string value)
    {
        Parity.Untouched(Source, new Dictionary<string, string>
        {
            ["LinqLiteEnabled"] = "true",
            ["LinqLiteEmbedded"] = value
        });
    }

    [Theory]
    [InlineData("false")]
    [InlineData("")]
    [InlineData("1")]
    public void EmbeddedOtherThanTrueLeavesTheGeneratorOn(string value)
    {
        Parity.Intercepted(Source, new Dictionary<string, string>
        {
            ["LinqLiteEnabled"] = "true",
            ["LinqLiteEmbedded"] = value
        });
    }

    [Fact]
    public void EmbeddedWithoutEnabledAddsZeroSources()
    {
        Parity.Untouched(Source, new Dictionary<string, string> { ["LinqLiteEmbedded"] = "true" });
    }

    [Fact]
    public void DisabledAndEmbeddedTogetherAddZeroSources()
    {
        Parity.Untouched(Source, new Dictionary<string, string>
        {
            ["LinqLiteEnabled"] = "false",
            ["LinqLiteEmbedded"] = "true"
        });
    }

    [Fact]
    public void GeneratedNamespaceIsTheOneConstantAndTheSameStringAsInThePackageTargetsFile()
    {
        var targets = XDocument.Load(PackageBuildFile("targets"));
        var namespaces = targets.Descendants("InterceptorsNamespaces").Single().Value.Split(';');

        Assert.Equal("Neemle.LinqLite.Generated", Emitter.GeneratedNamespace);
        Assert.Equal(Emitter.GeneratedNamespace, namespaces[^1]);
        Assert.Contains("namespace " + Emitter.GeneratedNamespace, Harness.Run(Source).GeneratedSources[0],
            StringComparison.Ordinal);
    }

    [Fact]
    public void PropsFileMakesBothPropertiesVisibleToTheCompilerWithTheDocumentedDefaults()
    {
        var props = XDocument.Load(PackageBuildFile("props"));
        var targets = XDocument.Load(PackageBuildFile("targets"));
        var visible = props.Descendants("CompilerVisibleProperty").Select(e => (string?)e.Attribute("Include"))
            .ToList();
        var enabled = props.Descendants("LinqLiteEnabled").Single();
        var embedded = props.Descendants("LinqLiteEmbedded").Single();

        Assert.Contains("LinqLiteEnabled", visible);
        Assert.Contains("LinqLiteEmbedded", visible);
        Assert.Equal("true", enabled.Value);
        Assert.Equal("false", embedded.Value);
        Assert.Equal("'$(LinqLiteEnabled)' == 'true'",
            (string?)targets.Descendants("InterceptorsNamespaces").Single().Attribute("Condition"));
        Assert.Empty(props.Descendants("InterceptorsNamespaces"));
    }

    private static string PackageBuildFile(string extension) =>
        Path.Join(RepoRoot.Find(), "src", "Package", "buildTransitive", "Neemle.LinqLite." + extension);
}
