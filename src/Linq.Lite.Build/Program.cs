using System.Text;
using System.Text.Json;
using System.Reflection.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Emit;

if (args.Length > 0 && args[0] == "rewrite") return RewriteCommand.Run(args[1..]);
if (args.Length > 0 && args[0] == "audit") return Audit.Run(args[1..]);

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
if (args.Length != 4 || !new[] { "Baseline", "Soft", "Strict" }.Contains(args[0]) || !new[] { "supported", "unsupported" }.Contains(args[3]))
{
    Console.Error.WriteLine("Usage: host Baseline|Soft|Strict fixture-directory output-directory supported|unsupported");
    return 2;
}
var mode = args[0];
var fixture = Path.GetFullPath(args[1]);
var output = Path.GetFullPath(args[2]);
Directory.CreateDirectory(output);
foreach (var file in Directory.EnumerateFiles(output).Where(f => Path.GetFileName(f) is "Fixture.dll" or "Fixture.pdb" or "Fixture.runtimeconfig.json" or "report.json" || f.EndsWith(".rewritten.cs", StringComparison.Ordinal))) File.Delete(file);
var parse = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp14)
    .WithPreprocessorSymbols(args[3] == "unsupported" ? new[] { "UNSUPPORTED" } : Array.Empty<string>());
var paths = Directory.GetFiles(fixture, "*.cs", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal).ToArray();
if (!paths.Any(p => Path.GetFileName(p) == "Program.cs")) { Console.Error.WriteLine("Missing Program.cs"); return 1; }
var trees = paths.Select(p => CSharpSyntaxTree.ParseText(File.ReadAllText(p), parse, Path.GetRelativePath(fixture, p).Replace('\\', '/'), Encoding.UTF8)).ToList();
var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p => MetadataReference.CreateFromFile(p));
var runtime = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Linq.Lite/Provider.cs"));
if (!File.Exists(runtime))
{
    var current = new DirectoryInfo(Environment.CurrentDirectory);
    while (current != null && !File.Exists(Path.Combine(current.FullName, "src/Linq.Lite/Provider.cs"))) current = current.Parent;
    if (current != null) runtime = Path.Combine(current.FullName, "src/Linq.Lite/Provider.cs");
}
if (File.Exists(runtime) && !paths.Any(p => Path.GetFullPath(p) == runtime)) trees.Add(CSharpSyntaxTree.ParseText(File.ReadAllText(runtime), parse, "Linq.Lite/Provider.cs", Encoding.UTF8));
var publicSurface = Path.Combine(Path.GetDirectoryName(runtime)!, "PublicSurface.cs");
if (File.Exists(publicSurface) && !paths.Any(p => Path.GetFullPath(p) == publicSurface)) trees.Add(CSharpSyntaxTree.ParseText("using System;\n" + File.ReadAllText(publicSurface), parse, "Linq.Lite/PublicSurface.cs", Encoding.UTF8));
var hostClock = System.Diagnostics.Stopwatch.StartNew();
var compilation = CSharpCompilation.Create("Fixture", trees, references,
    new CSharpCompilationOptions(OutputKind.ConsoleApplication, optimizationLevel: OptimizationLevel.Release, deterministic: true));
var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
if (errors.Length != 0) { foreach (var e in errors) Console.Error.WriteLine(e); return 1; }
var checkSeconds = hostClock.Elapsed.TotalSeconds;
hostClock.Restart();
var engine = new RewriteEngine(compilation, parse, mode);
engine.Run();
var runSeconds = hostClock.Elapsed.TotalSeconds;
hostClock.Restart();
compilation = engine.Compilation;
var records = engine.Records;
// The one aggregate line of what composing the helpers cost (docs/design-stage-composition.md, 8.7), printed from this composition root next to the PHASE lines of the script that ran it.
Console.WriteLine(QueryPlanner.CostLine());
foreach (var tree in compilation.SyntaxTrees.Where(t => engine.RewrittenPaths.Contains(t.FilePath)))
{
    var name = tree.FilePath.Replace('/', '_').Replace('\\', '_');
    if (name.EndsWith(".cs", StringComparison.Ordinal)) name = name[..^3];
    File.WriteAllText(Path.Combine(output, name + ".rewritten.cs"), tree.GetRoot().ToFullString());
}
if (engine.Helpers.Count != 0)
{
    // The helper source is written beside the rewritten files (the MSBuild host writes the same name), so the reflection gate scans what the host generated, not only the files it rewrote.
    var generated = engine.GeneratedSource(engine.Helpers);
    File.WriteAllText(Path.Combine(output, "LinqLiteGenerated.rewritten.cs"), "#pragma warning disable CS0162, CS0164, CS0219\n" + generated, new UTF8Encoding(false));
    compilation = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(generated, parse, "LinqLiteGenerated.g.cs", Encoding.UTF8));
}
if (mode == "Strict")
{
    engine.Compilation = compilation;
    var failures = engine.StrictFailures();
    if (failures.Count != 0)
    {
        foreach (var failure in failures) Console.Error.WriteLine(failure);
        foreach (var file in Directory.EnumerateFiles(output, "*.rewritten.cs")) File.Delete(file);
        return 1;
    }
}
var report = new { schema = 1, sdk = "10.0.100", mode, scenario = args[3], audit = "final syntax trees audited for bound LINQ calls, query expressions and method groups", queries = records };
File.WriteAllText(Path.Combine(output, "report.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }) + "\n");
using var pe = File.Create(Path.Combine(output, "Fixture.dll"));
using var pdb = File.Create(Path.Combine(output, "Fixture.pdb"));
var result = compilation.Emit(pe, pdb, options: new EmitOptions(debugInformationFormat: DebugInformationFormat.PortablePdb));
// Where the host's own time went (docs/ci.md): the diagnostics of the fixture as it was written, the rewrite of every site (the rules and the old planner, the helpers they compose), and the emit of the rewritten compilation.
Console.WriteLine(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"HOST-COST check={checkSeconds:F1} run={runSeconds:F1} emit={hostClock.Elapsed.TotalSeconds:F1} trials={RewriteEngine.Trials} trial-chars={RewriteEngine.TrialChars} text={RewriteEngine.TrialText.Elapsed.TotalSeconds:F1} parse={RewriteEngine.TrialParse.Elapsed.TotalSeconds:F1} candidate={RewriteEngine.TrialCandidate.Elapsed.TotalSeconds:F1} rewritten={RewriteEngine.TrialRewritten.Elapsed.TotalSeconds:F1} generated={RewriteEngine.TrialGenerated.Elapsed.TotalSeconds:F1} model={RewriteEngine.SiteModel.Elapsed.TotalSeconds:F1} plan={RewriteEngine.SitePlan.Elapsed.TotalSeconds:F1} record={RewriteEngine.SiteRecord.Elapsed.TotalSeconds:F1} replace={RewriteEngine.SiteReplace.Elapsed.TotalSeconds:F1}"));
foreach (var d in result.Diagnostics.Where(x => x.Severity == DiagnosticSeverity.Error)) Console.Error.WriteLine(d);
if (!result.Success)
{
    pe.Close(); pdb.Close();
    File.Delete(Path.Combine(output, "Fixture.dll")); File.Delete(Path.Combine(output, "Fixture.pdb")); File.Delete(Path.Combine(output, "report.json"));
    if (mode == "Strict") foreach (var file in Directory.EnumerateFiles(output, "*.rewritten.cs")) File.Delete(file);
    return 1;
}
// The fixture host audits the emitted assembly too, with the same scan as the MSBuild target: the helpers it generated must hold no framework LINQ reference.
if (mode == "Strict")
{
    pe.Close(); pdb.Close();
    var left = Audit.Scan(Path.Combine(output, "Fixture.dll"));
    if (left.Count != 0)
    {
        foreach (var use in left) Console.Error.WriteLine($"Fixture.dll: error LL9002: final audit: the emitted assembly references {use.Name}");
        foreach (var file in Directory.EnumerateFiles(output).Where(f => Path.GetFileName(f) is "Fixture.dll" or "Fixture.pdb" or "report.json" || f.EndsWith(".rewritten.cs", StringComparison.Ordinal))) File.Delete(file);
        return 1;
    }
}
// A helper that calls a type of the Runtime library runs beside it: the compiled fixture finds the assembly in its own directory.
foreach (var reference in compilation.References.OfType<PortableExecutableReference>().Where(r => r.FilePath != null && Path.GetFileName(r.FilePath) == "Neemle.LinqLite.dll"))
    File.Copy(reference.FilePath!, Path.Combine(output, "Neemle.LinqLite.dll"), overwrite: true);
File.WriteAllText(Path.Combine(output, "Fixture.runtimeconfig.json"), "{\"runtimeOptions\":{\"tfm\":\"net10.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"10.0.0\"}}}");
return 0;
