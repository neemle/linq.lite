using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using System.Reflection.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Text;

if (args.Length == 2 && args[0] == "pdb")
{
    using var stream = File.OpenRead(args[1]);
    using var provider = MetadataReaderProvider.FromPortablePdbStream(stream);
    var reader = provider.GetMetadataReader();
    foreach (var handle in reader.MethodDebugInformation)
    {
        var info = reader.GetMethodDebugInformation(handle);
        foreach (var point in info.GetSequencePoints())
        {
            if (point.IsHidden) continue;
            var document = point.Document.IsNil ? info.Document : point.Document;
            if (!document.IsNil) Console.WriteLine($"{reader.GetString(reader.GetDocument(document).Name)}:{point.StartLine}");
        }
    }
    return 0;
}
// P0 laboratory only: this is not an MSBuild compiler replacement or a complete audit.
if (args.Length != 4 || !new[] { "Baseline", "Soft", "Strict" }.Contains(args[0]))
{
    Console.Error.WriteLine("Usage: host Baseline|Soft|Strict fixture-directory output-directory supported|unsupported");
    return 2;
}
var mode = args[0];
var fixture = Path.GetFullPath(args[1]);
var output = Path.GetFullPath(args[2]);
var unsupported = args[3] == "unsupported";
if (!unsupported && args[3] != "supported") return 2;
Directory.CreateDirectory(output);
foreach (var name in new[] { "Fixture.dll", "Fixture.pdb", "Fixture.runtimeconfig.json", "report.json", "Program.rewritten.cs", "GeneratedQueries.rewritten.cs" })
    File.Delete(Path.Combine(output, name));
var parse = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp14)
    .WithPreprocessorSymbols(unsupported ? new[] { "UNSUPPORTED" } : Array.Empty<string>());
var source = CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(fixture, "Program.cs")), parse, "Program.cs", Encoding.UTF8);
var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
    .Select(p => MetadataReference.CreateFromFile(p));
var compilation = CSharpCompilation.Create("Fixture", [source], references,
    new CSharpCompilationOptions(OutputKind.ConsoleApplication, optimizationLevel: OptimizationLevel.Release, deterministic: true));
GeneratorDriver driver = CSharpGeneratorDriver.Create([new FixtureGenerator(File.ReadAllText(Path.Combine(fixture, "GeneratedQueries.cs")))], parseOptions: parse);
driver.RunGeneratorsAndUpdateCompilation(compilation, out var generatedCompilation, out var generatorDiagnostics);
compilation = (CSharpCompilation)generatedCompilation;
var baselineErrors = compilation.GetDiagnostics().Concat(generatorDiagnostics).Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
if (baselineErrors.Length != 0) { foreach (var e in baselineErrors) Console.Error.WriteLine(e); return 1; }
var records = new List<object>();
foreach (var tree in compilation.SyntaxTrees.ToArray())
{
    var model = compilation.GetSemanticModel(tree);
    var roots = tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
        .Where(i => model.GetSymbolInfo(i).Symbol is IMethodSymbol m &&
                    (m.ContainingType.ToDisplayString() == "System.Linq.Enumerable" || m.ContainingType.ToDisplayString() == "System.Linq.Queryable"))
        .Where(i => !i.Ancestors().OfType<InvocationExpressionSyntax>().Any(a => model.GetSymbolInfo(a).Symbol is IMethodSymbol m &&
                    (m.ContainingType.ToDisplayString() == "System.Linq.Enumerable" || m.ContainingType.ToDisplayString() == "System.Linq.Queryable")))
        .ToArray();
    var replacements = new Dictionary<InvocationExpressionSyntax, ExpressionSyntax>();
    foreach (var node in roots)
    {
        var symbol = (IMethodSymbol)model.GetSymbolInfo(node).Symbol!;
        // Exact syntactic pattern PLUS bound symbols and input type, deliberately narrower than an optimizer.
        var text = node.WithoutTrivia().NormalizeWhitespace().ToFullString();
        var matched = text == "numbers.Where(x => x > 10).Select(x => x * 2).Any(x => x > 100)" &&
            symbol.ContainingType.ToDisplayString() == "System.Linq.Enumerable" &&
            model.GetTypeInfo(node.DescendantNodes().OfType<IdentifierNameSyntax>().First(x => x.Identifier.ValueText == "numbers")).Type?.ToDisplayString() == "int[]" &&
            node.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().All(i => model.GetSymbolInfo(i).Symbol is IMethodSymbol s && s.ContainingType.ToDisplayString() == "System.Linq.Enumerable");
        var status = mode == "Baseline" ? "Baseline" : matched ? "Compiled" : mode == "Strict" ? "Error" : "Fallback";
        var location = tree.FilePath.EndsWith("Program.cs", StringComparison.Ordinal) ? "Program.cs" : "GeneratedQueries.cs";
        records.Add(new { location, status, reason = matched ? "exact fixture rule" : "LL1004 or unsupported query", allocation = matched && mode != "Baseline" ? "ZeroInfrastructure; ColdInitialization not measured" : "ExternalUnknown", rule = matched ? "POC-ARRAY-001" : "none" });
        if (matched && mode != "Baseline") replacements[node] = SyntaxFactory.ParseExpression("global::PocKernel.Execute(numbers)").WithTriviaFrom(node);
    }
    if (replacements.Count > 0)
    {
        var rewritten = tree.GetRoot().ReplaceNodes(replacements.Keys, (old, _) => replacements[old]);
        compilation = compilation.ReplaceSyntaxTree(tree, tree.WithRootAndOptions(rewritten, tree.Options));
        File.WriteAllText(Path.Combine(output, tree.FilePath.EndsWith("Program.cs") ? "Program.rewritten.cs" : "GeneratedQueries.rewritten.cs"), rewritten.ToFullString());
    }
}
if (mode != "Baseline") compilation = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("""
internal static class PocKernel {
    internal static bool Execute(int[] numbers) {
        global::System.ArgumentNullException.ThrowIfNull(numbers, "source");
        foreach (int x in numbers) if (x > 10 && unchecked(x * 2) > 100) return true;
        return false;
    }
}
""", parse, "PocKernel.g.cs", Encoding.UTF8));
var report = new { schema = 1, sdk = "10.0.100", mode, scenario = args[3], audit = "incomplete: experimental invocation-only inventory, not a production Strict gate", queries = records };
File.WriteAllText(Path.Combine(output, "report.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }) + "\n");
if (mode == "Strict")
{
    if (records.Any(r => r.ToString()!.Contains("Error")))
        Console.Error.WriteLine("LL1004: unsupported LINQ query");
    Console.Error.WriteLine("LL9002: final audit incomplete; Strict build rejected");
    return 1;
}
using var pe = File.Create(Path.Combine(output, "Fixture.dll"));
using var pdb = File.Create(Path.Combine(output, "Fixture.pdb"));
var result = compilation.Emit(pe, pdb, options: new EmitOptions(debugInformationFormat: DebugInformationFormat.PortablePdb));
foreach (var d in result.Diagnostics.Where(x => x.Severity == DiagnosticSeverity.Error)) Console.Error.WriteLine(d);
if (!result.Success) return 1;
File.WriteAllText(Path.Combine(output, "Fixture.runtimeconfig.json"), "{\"runtimeOptions\":{\"tfm\":\"net10.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"10.0.0\"}}}");
return 0;

sealed class FixtureGenerator(string generatedSource) : ISourceGenerator
{
    public void Initialize(GeneratorInitializationContext context) { }
    public void Execute(GeneratorExecutionContext context) => context.AddSource("GeneratedQueries.g.cs", SourceText.From(generatedSource, Encoding.UTF8));
}
