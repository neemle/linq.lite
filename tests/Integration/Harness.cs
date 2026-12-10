// The only place that creates a compilation or a generator driver; every slice test goes through Harness.Run.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Reflection.PortableExecutable;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace LinqLite.Integration;

public sealed record HarnessResult(
    ImmutableArray<Diagnostic> Diagnostics,
    ImmutableArray<string> GeneratedSources,
    string Output,
    int GeneratorsRun,
    string Error,
    ProgramFailure? Failure);

public static class Harness
{
    public const string GeneratedNamespace = "Neemle.LinqLite.Generated";

    private static readonly Lazy<ImmutableArray<MetadataReference>> References = new(LoadReferences);

    public static HarnessResult Run(string source, IReadOnlyDictionary<string, string>? buildProperties = null)
    {
        var properties = new Dictionary<string, string> { ["LinqLiteEnabled"] = "true", ["LinqLiteEmbedded"] = "false" };
        foreach (var pair in buildProperties ?? new Dictionary<string, string>())
        {
            properties[pair.Key] = pair.Value;
        }

        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest);
        if (properties["LinqLiteEnabled"] == "true")
        {
            parseOptions = parseOptions.WithFeatures([new("InterceptorsNamespaces", GeneratedNamespace)]);
        }

        var compilation = CSharpCompilation.Create(
            "HarnessProgram",
            [CSharpSyntaxTree.ParseText(source, parseOptions)],
            References.Value,
            new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));

        var options = new BuildProperties(properties.ToDictionary(p => "build_property." + p.Key, p => p.Value));
        var driver = CSharpGeneratorDriver.Create([new LinqGenerator().AsSourceGenerator()], optionsProvider: options, parseOptions: parseOptions)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var driverDiagnostics);
        var run = driver.GetRunResult();

        using var image = new MemoryStream();
        var emit = output.Emit(image);
        var diagnostics = driverDiagnostics.Concat(emit.Diagnostics).Where(d => d.Severity != DiagnosticSeverity.Hidden).ToImmutableArray();
        var program = emit.Success ? ProgramRunner.Run(image) : new ProgramRun(string.Empty, string.Empty, null);
        return new HarnessResult(diagnostics, [.. run.GeneratedTrees.Select(t => t.GetText().ToString())], program.Output, run.Results.Length, program.Error, program.Failure);
    }

    private static ImmutableArray<MetadataReference> LoadReferences()
    {
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        return [.. platform.Where(p => Path.GetDirectoryName(p) == runtime && IsManaged(p)).Select(p => MetadataReference.CreateFromFile(p))];
    }

    private static bool IsManaged(string path)
    {
        using var reader = new PEReader(File.OpenRead(path));
        return reader.HasMetadata;
    }

    private sealed class Values(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value) => values.TryGetValue(key, out value);
    }

    private sealed class BuildProperties(IReadOnlyDictionary<string, string> global) : AnalyzerConfigOptionsProvider
    {
        private static readonly Values None = new(new Dictionary<string, string>());

        public override AnalyzerConfigOptions GlobalOptions { get; } = new Values(global);

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => None;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => None;
    }
}
