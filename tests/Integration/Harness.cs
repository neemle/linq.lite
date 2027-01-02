// The only place that creates a compilation or a generator driver; every slice test goes through Harness.Run.
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using LinqLite.Emit;
using LinqLite.Generator;
using LinqLite.Integration.Tests;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Integration;

public static class Harness
{
    private static readonly string[] ReportIds = [ReportDescriptors.InterceptedId, ReportDescriptors.RefusedId,
        ReportDescriptors.SummaryId];

    private static readonly Lazy<ImmutableArray<MetadataReference>> References = new(LoadReferences);

    public static HarnessResult Run(string source, IReadOnlyDictionary<string, string>? buildProperties = null) =>
        Run([source], buildProperties);

    public static HarnessResult Run(string source, OptimizationLevel level) =>
        Execute([source], null, withReport: false, level: level).Result;

    public static HarnessResult Run(IReadOnlyList<string> sources,
        IReadOnlyDictionary<string, string>? buildProperties = null) =>
        Execute(sources, buildProperties, withReport: false).Result;

    public static ReportRun Report(string source, IReadOnlyDictionary<string, string>? buildProperties = null) =>
        Execute([source], buildProperties, withReport: true);

    public static ReportRun Report(IReadOnlyList<string> sources,
        IReadOnlyDictionary<string, string>? buildProperties) =>
        Execute(sources, buildProperties, withReport: true);

    public static ReportRun ReportDiscardingOutput(string source) =>
        Execute([source], null, withReport: true, keepOutput: false);

    public static GeneratedRun Generate(IReadOnlyList<string> sources, string root = "") =>
        Generate(Compile(sources, ParseOptions(Properties(null)), root));

    public static GeneratedRun Generate(string source, OptimizationLevel level) =>
        Generate(At(Compile([source], ParseOptions(Properties(null))), level));

    public static ImmutableArray<GeneratorRunResult> Levels(string source, params OptimizationLevel[] levels)
    {
        var properties = Properties(null);
        var parseOptions = ParseOptions(properties);
        var compilation = Compile([source], parseOptions);
        GeneratorDriver driver = Driver(properties, parseOptions, trackSteps: true);
        var results = ImmutableArray.CreateBuilder<GeneratorRunResult>();
        foreach (var level in levels)
        {
            driver = driver.RunGenerators(At(compilation, level));
            results.Add(driver.GetRunResult().Results[0]);
        }

        return results.ToImmutable();
    }

    public static GeneratedRun Generate(SyntaxTree tree) => Generate(Compile([tree]));

    // The generator's output under these properties, over trees a PDB can be written for.
    public static GeneratedRun Generate(string source, IReadOnlyDictionary<string, string> buildProperties) =>
        Generate([source], buildProperties, root: "", reversed: false);

    // The same of several files under one folder, handed to the generator in their order or the reverse.
    public static GeneratedRun Generate(IReadOnlyList<string> sources,
        IReadOnlyDictionary<string, string> buildProperties, string root, bool reversed)
    {
        var properties = Properties(buildProperties);
        var parseOptions = ParseOptions(properties);
        var compilation = QuerySites.Encoded(Compile(sources, parseOptions, root));
        if (reversed)
        {
            compilation = compilation.RemoveAllSyntaxTrees().AddSyntaxTrees(compilation.SyntaxTrees.Reverse());
        }

        var driver = Driver(properties, parseOptions).RunGeneratorsAndUpdateCompilation(
            compilation, out var output, out var diagnostics);
        var trees = driver.GetRunResult().GeneratedTrees;
        return new GeneratedRun(output, diagnostics, [.. trees.Select(tree => tree.GetText().ToString())], []);
    }

    public static SyntaxTree Parse(string source) =>
        Compile([source], ParseOptions(Properties(null))).SyntaxTrees.Single();

    private static GeneratedRun Generate(CSharpCompilation compilation)
    {
        var properties = Properties(null);
        var parseOptions = ParseOptions(properties);
        var driver = Driver(properties, parseOptions)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        var trees = driver.GetRunResult().GeneratedTrees;
        return new GeneratedRun(
            output,
            diagnostics,
            [.. trees.Select(tree => tree.GetText().ToString())],
            [.. trees.Select(tree => Path.GetFileName(tree.FilePath))]);
    }

    // A reference without the build assets: no property of the package and only the features the project states.
    public static GeneratedRun Unimported(string source, params KeyValuePair<string, string>[] features)
    {
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest)
            .WithFeatures(features);
        var driver = Driver(new Dictionary<string, string>(), parseOptions)
            .RunGeneratorsAndUpdateCompilation(Compile([source], parseOptions), out var output, out var diagnostics);
        return new GeneratedRun(
            output, diagnostics, [.. driver.GetRunResult().GeneratedTrees.Select(t => t.GetText().ToString())], []);
    }

    public static GeneratedRun Compiled(IReadOnlyList<string> sources) =>
        new(Compile(sources, ParseOptions(Properties(null))), [], [], []);

    public static ImmutableArray<Diagnostic> Build(string source, bool generatorsOn,
        params MetadataReference[] libraries)
    {
        var properties = Properties(null);
        var parseOptions = generatorsOn
            ? ParseOptions(properties)
            : CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest);
        Compilation compilation = Compile([source], parseOptions).AddReferences(libraries);
        ImmutableArray<Diagnostic> driverDiagnostics = [];
        if (generatorsOn)
        {
            Driver(properties, parseOptions, withReport: true)
                .RunGeneratorsAndUpdateCompilation(compilation, out compilation, out driverDiagnostics);
        }

        using var image = new MemoryStream();
        return
        [
            .. driverDiagnostics.Concat(compilation.Emit(image).Diagnostics)
                .Where(d => d.Severity == DiagnosticSeverity.Error),
        ];
    }

    // What the compiler says of a consumer and its generated code at one language version; no nullable before 8.
    public static (ImmutableArray<Diagnostic> Errors, ImmutableArray<string> Generated) AtVersion(string source,
        LanguageVersion version)
    {
        var properties = Properties(null);
        var parseOptions = ParseOptions(properties).WithLanguageVersion(version);
        var compilation = Compile([source], parseOptions);
        if (version < LanguageVersion.CSharp8)
        {
            compilation = compilation.WithOptions(
                compilation.Options.WithNullableContextOptions(NullableContextOptions.Disable));
        }

        var driver = Driver(properties, parseOptions)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        using var image = new MemoryStream();
        ImmutableArray<Diagnostic> errors =
        [
            .. diagnostics.Concat(output.Emit(image).Diagnostics)
                .Where(d => d.Severity == DiagnosticSeverity.Error || d.Id == ReportDescriptors.ChainFailedId),
        ];
        return (errors, [.. driver.GetRunResult().GeneratedTrees.Select(tree => tree.GetText().ToString())]);
    }

    // One cell of the compile matrix: a consumer and its generated code, compiled and not run, arithmetic checked and
    // every warning an error, with the report beside it. No nullable before C# 8.
    public static CompiledCell Cell(string source, LanguageVersion version, OptimizationLevel level)
    {
        var properties = Properties(null);
        var parseOptions = ParseOptions(properties).WithLanguageVersion(version);
        var compilation = At(Compile([source], parseOptions), level);
        compilation = compilation.WithOptions(compilation.Options.WithOverflowChecks(true).WithWarningLevel(9999)
            .WithNullableContextOptions(version < LanguageVersion.CSharp8
                ? NullableContextOptions.Disable
                : NullableContextOptions.Enable));
        var driver = Driver(properties, parseOptions, withReport: true)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        using var image = new MemoryStream();
        ImmutableArray<Diagnostic> broken =
        [
            .. diagnostics.Where(d => !IsReport(d) && d.Severity >= DiagnosticSeverity.Warning),
            .. output.Emit(image).Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error),
        ];
        var sources = driver.GetRunResult().GeneratedTrees.Select(tree => tree.GetText().ToString());
        return new CompiledCell(broken, [.. sources], [.. diagnostics.Where(IsReport)]);
    }

    // The generator alone, with the check of a model's names given, for documents it is to refuse.
    internal static GeneratorRunResult Refusing(string source, Func<CsDocument, string?> fault)
    {
        var properties = Properties(null);
        var parseOptions = ParseOptions(properties);
        var driver = CSharpGeneratorDriver.Create(
            [new LinqGenerator(ChainFinder.Find, fault).AsSourceGenerator()],
            optionsProvider: Options(properties), parseOptions: parseOptions);
        return driver.RunGenerators(Compile([source], parseOptions)).GetRunResult().Results[0];
    }

    // A referenced library of the consumer, as metadata.
    public static MetadataReference Library(string source, string name = "HarnessLibrary",
        params MetadataReference[] libraries)
    {
        var compilation = CSharpCompilation.Create(
            name,
            [CSharpSyntaxTree.ParseText(source)],
            References.Value.AddRange(libraries),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var image = new MemoryStream();
        var emitted = compilation.Emit(image);
        return emitted.Success
            ? MetadataReference.CreateFromImage(image.ToArray())
            : throw new InvalidOperationException(string.Join("\n", emitted.Diagnostics));
    }

    // What the report says of a consumer that references libraries, without running its program.
    public static ImmutableArray<Diagnostic> Reported(string source, params MetadataReference[] libraries) =>
        Reported(Compile([source], ParseOptions(Properties(null))).AddReferences(libraries));

    // The same for a consumer that sees one framework assembly through an alias only.
    public static ImmutableArray<Diagnostic> ReportedBehind(string alias, string assembly, string source)
    {
        var compilation = Compile([source], ParseOptions(Properties(null)));
        var reference = compilation.References
            .Single(one => Path.GetFileNameWithoutExtension(one.Display) == assembly);
        return Reported(compilation.ReplaceReference(reference, reference.WithAliases([alias])));
    }

    private static ImmutableArray<Diagnostic> Reported(Compilation compilation)
    {
        var properties = Properties(null);
        Driver(properties, ParseOptions(properties), withReport: true)
            .RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);
        return [.. diagnostics.Where(IsReport)];
    }

    public static ImmutableArray<CallSite> CallSites(string source) => CallSites(Parse(source));

    public static ImmutableArray<CallSite> CallSites(SyntaxTree tree)
    {
        var model = Compile([tree]).GetSemanticModel(tree);
        return
        [
            .. tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
                .Select(call => (call.Span, Location: model.GetInterceptableLocation(call)))
                .Where(site => site.Location is not null)
                .Select(site => new CallSite(site.Span, site.Location!.Data)),
        ];
    }

    // The program as an image, built with the generator on or off, for a caller that invokes its methods itself.
    public static EmittedImage Image(string source, OptimizationLevel level, bool generated)
    {
        using var image = new MemoryStream();
        var ((success, result), report) = generated
            ? EmitGenerated([source], null, withReport: true, image, level)
            : (Emit(At(Compile([source], CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest)),
                level), [], null, image), []);
        return new EmittedImage(success ? image.ToArray() : [],
            [.. result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)], report);
    }

    public static HarnessResult Classic(string source)
    {
        using var image = new MemoryStream();
        return Ran(EmitClassic(source, image), image);
    }

    public static IncrementalRun Rerun(IReadOnlyList<string> before, IReadOnlyList<string> after) =>
        Rerun(before, after, withReport: false);

    // Over trees a PDB can be written for, which a query clause needs for its record.
    public static IncrementalRun Rerun(IReadOnlyList<string> before, IReadOnlyList<string> after,
        IReadOnlyDictionary<string, string> buildProperties)
    {
        var properties = Properties(buildProperties);
        var parseOptions = ParseOptions(properties);
        var first = Driver(properties, parseOptions, trackSteps: true)
            .RunGenerators(QuerySites.Encoded(Compile(before, parseOptions)));
        var second = first.RunGenerators(QuerySites.Encoded(Compile(after, parseOptions)));
        return new IncrementalRun(first.GetRunResult().Results[0], second.GetRunResult().Results[0]);
    }

    public static IncrementalRun RerunReport(IReadOnlyList<string> before, IReadOnlyList<string> after) =>
        Rerun(before, after, withReport: true);

    public static ImmutableArray<GeneratorRunResult> TrackReport(IReadOnlyList<string> sources,
        IReadOnlyDictionary<string, string>? buildProperties, params CSharpCompilationOptions[] runs) =>
        TrackReport(Compile(sources, ParseOptions(Properties(buildProperties))), buildProperties, runs);

    public static GeneratorRunResult ReportBeside(MetadataReference library, string source,
        IReadOnlyDictionary<string, string>? buildProperties, CSharpCompilationOptions run) =>
        TrackReport(Compile([source], ParseOptions(Properties(buildProperties))).AddReferences(library),
            buildProperties, [run])[0];

    private static ImmutableArray<GeneratorRunResult> TrackReport(CSharpCompilation compilation,
        IReadOnlyDictionary<string, string>? buildProperties, CSharpCompilationOptions[] runs)
    {
        var properties = Properties(buildProperties);
        var parseOptions = ParseOptions(properties);
        GeneratorDriver driver = Driver(properties, parseOptions, withReport: true, trackSteps: true);
        var results = ImmutableArray.CreateBuilder<GeneratorRunResult>();
        foreach (var options in runs)
        {
            driver = driver.RunGenerators(compilation.WithOptions(options));
            results.Add(driver.GetRunResult().Results[1]);
        }

        return results.ToImmutable();
    }

    // One driver across changes of the build properties, its generator planning with the step it is given.
    public static ImmutableArray<GeneratorRunResult> Switched(string source,
        Func<SemanticModel, InvocationExpressionSyntax, CancellationToken, ChainPlan?> planner,
        params IReadOnlyDictionary<string, string>[] runs)
    {
        var parseOptions = ParseOptions(Properties(null));
        var compilation = Compile([source], parseOptions);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new LinqGenerator(planner).AsSourceGenerator()],
            parseOptions: parseOptions,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, true));
        var results = ImmutableArray.CreateBuilder<GeneratorRunResult>();
        foreach (var properties in runs)
        {
            driver = driver.WithUpdatedAnalyzerConfigOptions(Options(properties)).RunGenerators(compilation);
            results.Add(driver.GetRunResult().Results[0]);
        }

        return results.ToImmutable();
    }

    // The report generator alone, planning with the step it is given.
    internal static GeneratorRunResult Reporting(string source,
        Func<SemanticModel, ChainWalk, CancellationToken, PlanAttempt> planner)
    {
        var properties = Properties(null);
        var parseOptions = ParseOptions(properties);
        var driver = CSharpGeneratorDriver.Create([new ChainReportGenerator(planner).AsSourceGenerator()],
            optionsProvider: Options(properties), parseOptions: parseOptions);
        return driver.RunGenerators(Compile([source], parseOptions)).GetRunResult().Results[0];
    }

    // Both generators in one driver, each planning with the step it is given; reported turns the report ids on.
    internal static ImmutableArray<GeneratorRunResult> Both(string source,
        Func<SemanticModel, InvocationExpressionSyntax, CancellationToken, ChainPlan?> planner,
        Func<SemanticModel, ChainWalk, CancellationToken, PlanAttempt> report, bool reported)
    {
        var properties = Properties(null);
        var parseOptions = ParseOptions(properties);
        var compilation = Compile([source], parseOptions);
        if (!reported)
        {
            compilation = compilation.WithOptions(compilation.Options.WithSpecificDiagnosticOptions(
                ImmutableDictionary<string, ReportDiagnostic>.Empty));
        }

        var driver = CSharpGeneratorDriver.Create(
            [new LinqGenerator(planner).AsSourceGenerator(), new ChainReportGenerator(report).AsSourceGenerator()],
            optionsProvider: Options(properties), parseOptions: parseOptions);
        return driver.RunGenerators(compilation).GetRunResult().Results;
    }

    // Both generators with one check of a model's names, for documents they are to refuse; the report ids are on.
    internal static ImmutableArray<GeneratorRunResult> BothRefusing(string source, Func<CsDocument, string?> fault,
        IReadOnlyDictionary<string, string> buildProperties)
    {
        var properties = Properties(buildProperties);
        var parseOptions = ParseOptions(properties);
        var driver = CSharpGeneratorDriver.Create(
            [new LinqGenerator(ChainFinder.Find, fault).AsSourceGenerator(),
                new ChainReportGenerator(PlanBuilder.Attempt, fault).AsSourceGenerator()],
            optionsProvider: Options(properties), parseOptions: parseOptions);
        return driver.RunGenerators(Compile([source], parseOptions)).GetRunResult().Results;
    }

    // Both generators in one driver in the order a build runs them: the report before the source generator.
    public static ImmutableArray<GeneratorRunResult> ReportFirst(IReadOnlyList<string> sources)
    {
        var properties = Properties(null);
        var parseOptions = ParseOptions(properties);
        var driver = CSharpGeneratorDriver.Create(
            [new ChainReportGenerator().AsSourceGenerator(), new LinqGenerator().AsSourceGenerator()],
            optionsProvider: Options(properties), parseOptions: parseOptions);
        return driver.RunGenerators(Compile(sources, parseOptions)).GetRunResult().Results;
    }

    public static ImmutableArray<GeneratorRunResult> Sequence(params IReadOnlyList<string>[] versions)
    {
        var properties = Properties(null);
        var parseOptions = ParseOptions(properties);
        GeneratorDriver driver = Driver(properties, parseOptions);
        var results = ImmutableArray.CreateBuilder<GeneratorRunResult>();
        foreach (var sources in versions)
        {
            driver = driver.RunGenerators(Compile(sources, parseOptions));
            results.Add(driver.GetRunResult().Results[0]);
        }

        return results.ToImmutable();
    }

    private static IncrementalRun Rerun(IReadOnlyList<string> before, IReadOnlyList<string> after, bool withReport)
    {
        var properties = Properties(null);
        var parseOptions = ParseOptions(properties);
        var first = Driver(properties, parseOptions, withReport,
            trackSteps: true).RunGenerators(Compile(before, parseOptions));
        var second = first.RunGenerators(Compile(after, parseOptions));
        var index = withReport ? 1 : 0;
        return new IncrementalRun(first.GetRunResult().Results[index], second.GetRunResult().Results[index]);
    }

    private static ReportRun Execute(IReadOnlyList<string> sources,
        IReadOnlyDictionary<string, string>? buildProperties, bool withReport, bool keepOutput = true,
        OptimizationLevel level = OptimizationLevel.Debug)
    {
        using var image = new MemoryStream();
        var (emitted, report) = EmitGenerated(sources, buildProperties, withReport, image, level);
        return new ReportRun(Ran(emitted, image, keepOutput), report);
    }

    // The compilation lives in a frame of its own, here and in EmitClassic, so that it can be collected while the
    // program runs: with the whole oracle program, the two together do not fit a CI runner.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ((bool Success, HarnessResult Result), ImmutableArray<Diagnostic>) EmitGenerated(
        IReadOnlyList<string> sources, IReadOnlyDictionary<string, string>? buildProperties, bool withReport,
        MemoryStream image, OptimizationLevel level)
    {
        var properties = Properties(buildProperties);
        var parseOptions = ParseOptions(properties);
        var compilation = At(Compile(sources, parseOptions), level);
        var driver = Driver(properties, parseOptions, withReport).RunGeneratorsAndUpdateCompilation(compilation,
            out var output, out var driverDiagnostics);
        var report = driverDiagnostics.Where(IsReport).ToImmutableArray();
        return (Emit(output, driverDiagnostics.Where(d => !IsReport(d)).ToImmutableArray(),
            driver.GetRunResult(), image), report);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (bool Success, HarnessResult Result) EmitClassic(string source, MemoryStream image) =>
        Emit(Compile([source], CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest)), [], null,
            image);

    // A chain the generator failed on is a diagnostic of the build, not a report of it, so no parity check passes it.
    private static bool IsReport(Diagnostic diagnostic) => diagnostic.Id.StartsWith("LQL", StringComparison.Ordinal)
        && diagnostic.Id != ReportDescriptors.ChainFailedId;

    private static Dictionary<string, string> Properties(IReadOnlyDictionary<string, string>? buildProperties) =>
        buildProperties is null
            ? new Dictionary<string, string> { ["LinqLiteEnabled"] = "true", ["LinqLiteEmbedded"] = "false" }
            : buildProperties.ToDictionary(pair => pair.Key, pair => pair.Value);

    private static CSharpParseOptions ParseOptions(IReadOnlyDictionary<string, string> properties)
    {
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest);
        var enabled = !properties.TryGetValue("LinqLiteEnabled", out var value)
            || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        return enabled ? parseOptions.WithFeatures([new("InterceptorsNamespaces", Emitter.GeneratedNamespace)])
            : parseOptions;
    }

    private static CSharpCompilation At(CSharpCompilation compilation, OptimizationLevel level) =>
        compilation.WithOptions(compilation.Options.WithOptimizationLevel(level));

    private static CSharpCompilation Compile(
        IReadOnlyList<string> sources, CSharpParseOptions options, string root = "") =>
        Compile(sources.Select((text, index) =>
            CSharpSyntaxTree.ParseText(text, options, Path.Join(root, "File" + index + ".cs"))));

    private static CSharpCompilation Compile(IEnumerable<SyntaxTree> trees) =>
        CSharpCompilation.Create(
            "HarnessProgram",
            trees,
            References.Value,
            new CSharpCompilationOptions(
                OutputKind.ConsoleApplication,
                nullableContextOptions: NullableContextOptions.Enable,
                generalDiagnosticOption: ReportDiagnostic.Error,
                specificDiagnosticOptions: ReportIds.ToDictionary(id => id, _ => ReportDiagnostic.Info)
                    .Append(new(ReportDescriptors.ChainTooLongId, ReportDiagnostic.Warn))));

    private static CSharpGeneratorDriver Driver(IReadOnlyDictionary<string, string> properties,
        CSharpParseOptions parseOptions, bool withReport = false, bool trackSteps = false) =>
        CSharpGeneratorDriver.Create(
            withReport ? [new LinqGenerator().AsSourceGenerator(),
                new ChainReportGenerator().AsSourceGenerator()] : [new LinqGenerator().AsSourceGenerator()],
            optionsProvider: Options(properties),
            parseOptions: parseOptions,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackSteps));

    private static BuildProperties Options(IReadOnlyDictionary<string, string> properties) =>
        new(properties.ToDictionary(p => "build_property." + p.Key, p => p.Value));

    private static (bool Success, HarnessResult Result) Emit(Compilation output,
        ImmutableArray<Diagnostic> driverDiagnostics, GeneratorDriverRunResult? run, MemoryStream image)
    {
        var emit = output.Emit(image);
        var diagnostics = driverDiagnostics.Concat(emit.Diagnostics).Where(d => d.Severity != DiagnosticSeverity.Hidden)
            .ToImmutableArray();
        ImmutableArray<string> generated = run is null ? []
            : [.. run.GeneratedTrees.Select(t => t.GetText().ToString())];
        ImmutableArray<string> names = run is null ? []
            : [.. run.GeneratedTrees.Select(t => Path.GetFileName(t.FilePath))];
        return (emit.Success, new HarnessResult(diagnostics, generated, names, string.Empty, run?.Results.Length ?? 0,
            string.Empty, null));
    }

    private static HarnessResult Ran((bool Success, HarnessResult Result) emitted, MemoryStream image,
        bool keepOutput = true)
    {
        if (!emitted.Success)
        {
            return emitted.Result;
        }

        var program = ProgramRunner.Run(image, keepOutput);
        return emitted.Result with { Output = program.Output, Error = program.Error, Failure = program.Failure };
    }

    private static ImmutableArray<MetadataReference> LoadReferences()
    {
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        return [.. platform.Where(p => Path.GetDirectoryName(p) == runtime && IsManaged(p))
            .Select(p => MetadataReference.CreateFromFile(p))];
    }

    private static bool IsManaged(string path)
    {
        using var reader = new PEReader(File.OpenRead(path));
        return reader.HasMetadata;
    }

    private sealed class Values(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value) =>
            values.TryGetValue(key, out value);
    }

    private sealed class BuildProperties(IReadOnlyDictionary<string, string> global) : AnalyzerConfigOptionsProvider
    {
        private static readonly Values None = new(new Dictionary<string, string>());

        public override AnalyzerConfigOptions GlobalOptions { get; } = new Values(global);

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => None;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => None;
    }
}
