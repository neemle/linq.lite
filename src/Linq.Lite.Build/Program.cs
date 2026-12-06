using System.Text;
using System.Text.Json;
using System.Reflection.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Emit;

if (args.Length > 0 && args[0] == "rewrite") return RewriteCommand.Run(args[1..]);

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
var compilation = CSharpCompilation.Create("Fixture", trees, references,
    new CSharpCompilationOptions(OutputKind.ConsoleApplication, optimizationLevel: OptimizationLevel.Release, deterministic: true));
var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
if (errors.Length != 0) { foreach (var e in errors) Console.Error.WriteLine(e); return 1; }
var records = new List<object>();
var helpers = new List<string>();
var queryReasons = new Dictionary<string, string>(StringComparer.Ordinal);
string GeneratedSource(IEnumerable<string> emitted)
{
    var parts = emitted.ToArray();
    var grouping = parts.Any(h => h.Contains("global::LinqLiteGroup<", StringComparison.Ordinal))
        ? "internal sealed class LinqLiteGroup<K,V> : global::System.Linq.IGrouping<K,V> { private readonly global::System.Collections.Generic.List<V> values = new(); public K Key { get; } internal LinqLiteGroup(K key) { Key = key; } internal void Add(V value) => values.Add(value); public global::System.Collections.Generic.IEnumerator<V> GetEnumerator() => values.GetEnumerator(); global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }"
        : "";
    return grouping + " internal static class LinqLiteGenerated { " + string.Join("\n", parts) + " }";
}
bool CompilesWithHelper(CSharpCompilation current, SyntaxTree currentTree, SyntaxNode newRoot, string helper)
{
    if (!helper.Contains("__LinqLiteAnon", StringComparison.Ordinal) && !helper.Contains(" Deferred", StringComparison.Ordinal)) return true;
    var rewritten = currentTree.WithRootAndOptions(newRoot, currentTree.Options);
    var generated = CSharpSyntaxTree.ParseText(GeneratedSource(helpers.Append(helper)), parse, "LinqLiteTrial.g.cs", Encoding.UTF8);
    return !current.ReplaceSyntaxTree(currentTree, rewritten).AddSyntaxTrees(generated).GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error);
}
var queryRewrittenPaths = new HashSet<string>();
if (mode != "Baseline")
{
    foreach (var originalTree in compilation.SyntaxTrees.ToArray())
    {
        var currentTree = originalTree;
        // Work from the end so changing one query cannot invalidate earlier source spans.
        var spans = currentTree.GetRoot().DescendantNodes().OfType<QueryExpressionSyntax>().Select(q => q.Span).OrderByDescending(s => s.Start).ToArray();
        foreach (var span in spans)
        {
            var rootNode = currentTree.GetRoot();
            var query = rootNode.FindNode(span, getInnermostNodeForTie: true).AncestorsAndSelf().OfType<QueryExpressionSyntax>().FirstOrDefault(n => n.Span == span);
            if (query == null) continue;
            var model = compilation.GetSemanticModel(currentTree);
            var lowered = QuerySyntaxLowering.Lower(query, model);
            if (lowered == null) { queryReasons[$"{currentTree.FilePath}:{query.GetLocation().GetLineSpan().StartLinePosition.Line + 1}"] = "query clause shape is not lowered"; continue; }
            var outer = query.Ancestors().OfType<InvocationExpressionSyntax>().TakeWhile(i => i.Expression is MemberAccessExpressionSyntax m && m.Expression.Span.Contains(query.Span)).LastOrDefault();
            if (outer == null && (query.Parent is not ForEachStatementSyntax each || each.Expression != query) && (query.Parent is not ArgumentSyntax argument || argument.Expression != query)) continue;
            ExpressionSyntax target = (ExpressionSyntax?)outer ?? query;
            var marker = new SyntaxAnnotation();
            var candidate = (outer == null ? lowered : outer.ReplaceNode(query, lowered.WithTriviaFrom(query))).WithAdditionalAnnotations(marker);
            var candidateTree = currentTree.WithRootAndOptions(rootNode.ReplaceNode(target, candidate), currentTree.Options);
            var candidateCompilation = compilation.ReplaceSyntaxTree(currentTree, candidateTree);
            var candidateRoot = candidateTree.GetRoot().GetAnnotatedNodes(marker).OfType<InvocationExpressionSyntax>().Single();
            if (!QueryPlanner.TryRewrite(candidateRoot, candidateCompilation.GetSemanticModel(candidateTree), helpers.Count, out var expression, out var helper, out var reason)) { queryReasons[$"{currentTree.FilePath}:{query.GetLocation().GetLineSpan().StartLinePosition.Line + 1}"] = reason; continue; }
            var rewrittenRoot = candidateTree.GetRoot().ReplaceNode(candidateRoot, expression!.WithTriviaFrom(target));
            if (!CompilesWithHelper(candidateCompilation, candidateTree, rewrittenRoot, helper!)) { queryReasons[$"{currentTree.FilePath}:{query.GetLocation().GetLineSpan().StartLinePosition.Line + 1}"] = "lowered query helper could not be compiled"; continue; }
            var rewrittenTree = candidateTree.WithRootAndOptions(rewrittenRoot, candidateTree.Options);
            compilation = candidateCompilation.ReplaceSyntaxTree(candidateTree, rewrittenTree);
            currentTree = rewrittenTree;
            helpers.Add(helper!);
            queryRewrittenPaths.Add(currentTree.FilePath);
            records.Add(new { location = $"{currentTree.FilePath}:{query.GetLocation().GetLineSpan().StartLinePosition.Line + 1}", status = "Compiled", reason, allocation = "GeneratedLoop", rule = "FUSED-LOOP" });
        }
    }
}
foreach (var tree in compilation.SyntaxTrees.ToArray())
{
    var model = compilation.GetSemanticModel(tree);
    var invocations = tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().Where(i => QueryPlanner.IsLinq(model.GetSymbolInfo(i).Symbol)).ToArray();
    var roots = invocations.Where(i => !i.Ancestors().OfType<InvocationExpressionSyntax>().Any(a => invocations.Contains(a) && a.Expression is MemberAccessExpressionSyntax m && (m.Expression.Span.Contains(i.Span) || a.ArgumentList.Arguments.Count != 0 && a.ArgumentList.Arguments[0].Expression.Span.Contains(i.Span) && model.GetSymbolInfo(a).Symbol is IMethodSymbol method && method.ReducedFrom == null))).ToArray();
    var replacements = new Dictionary<InvocationExpressionSyntax, ExpressionSyntax>();
    foreach (var node in roots)
    {
        var supported = QueryPlanner.TryRewrite(node, model, helpers.Count, out var expression, out var helper, out var reason);
        if (supported && mode != "Baseline" && !CompilesWithHelper(compilation, tree, tree.GetRoot().ReplaceNode(node, expression!.WithTriviaFrom(node)), helper!))
        { supported = false; reason = "generated helper could not be compiled"; }
        var status = mode == "Baseline" ? "Baseline" : supported ? "Compiled" : mode == "Strict" ? "Error" : "Fallback";
        records.Add(new { location = $"{tree.FilePath}:{node.GetLocation().GetLineSpan().StartLinePosition.Line + 1}", status, reason, allocation = supported && mode != "Baseline" ? "GeneratedLoop" : "ExternalUnknown", rule = supported ? "FUSED-LOOP" : "none" });
        if (mode != "Baseline" && supported) { replacements[node] = expression!.WithTriviaFrom(node); helpers.Add(helper!); }
    }
    foreach (var query in tree.GetRoot().DescendantNodes().OfType<QueryExpressionSyntax>())
        records.Add(new { location = $"{tree.FilePath}:{query.GetLocation().GetLineSpan().StartLinePosition.Line + 1}", status = mode == "Baseline" ? "Baseline" : mode == "Strict" ? "Error" : "Fallback", reason = queryReasons.GetValueOrDefault($"{tree.FilePath}:{query.GetLocation().GetLineSpan().StartLinePosition.Line + 1}") ?? "query-expression lowering is not supported", allocation = "ExternalUnknown", rule = "none" });
    foreach (var expression in tree.GetRoot().DescendantNodes().OfType<ExpressionSyntax>().Where(expression =>
        (expression is MemberAccessExpressionSyntax || expression is IdentifierNameSyntax) && expression.Parent is not MemberAccessExpressionSyntax &&
        !(expression.Parent is InvocationExpressionSyntax call && call.Expression == expression) && QueryPlanner.IsLinq(model.GetSymbolInfo(expression).Symbol)))
        records.Add(new { location = $"{tree.FilePath}:{expression.GetLocation().GetLineSpan().StartLinePosition.Line + 1}", status = mode == "Baseline" ? "Baseline" : mode == "Strict" ? "Error" : "Fallback", reason = "LINQ method group cannot be rewritten", allocation = "ExternalUnknown", rule = "none" });
    if (replacements.Count != 0 || queryRewrittenPaths.Contains(tree.FilePath))
    {
        var rewritten = tree.GetRoot().ReplaceNodes(replacements.Keys, (old, _) => replacements[old]);
        compilation = compilation.ReplaceSyntaxTree(tree, tree.WithRootAndOptions(rewritten, tree.Options));
        var name = tree.FilePath.Replace('/', '_').Replace('\\', '_');
        if (name.EndsWith(".cs", StringComparison.Ordinal)) name = name[..^3];
        File.WriteAllText(Path.Combine(output, name + ".rewritten.cs"), rewritten.ToFullString());
    }
}
if (helpers.Count != 0)
{
    compilation = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(GeneratedSource(helpers), parse, "LinqLiteGenerated.g.cs", Encoding.UTF8));
}
if (mode == "Strict")
{
    var failures = new List<string>();
    foreach (var tree in compilation.SyntaxTrees)
    {
        var model = compilation.GetSemanticModel(tree);
        foreach (var node in tree.GetRoot().DescendantNodes())
        {
            if (node is QueryExpressionSyntax || node is InvocationExpressionSyntax invocation && QueryPlanner.IsLinq(model.GetSymbolInfo(invocation).Symbol) ||
                node is ExpressionSyntax expression && (expression is MemberAccessExpressionSyntax || expression is IdentifierNameSyntax) &&
                expression.Parent is not MemberAccessExpressionSyntax && !(expression.Parent is InvocationExpressionSyntax call && call.Expression == expression) && QueryPlanner.IsLinq(model.GetSymbolInfo(expression).Symbol))
                failures.Add($"{tree.FilePath}:{node.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: LL9002: unrewritten LINQ operation or method group");
        }
    }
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
foreach (var d in result.Diagnostics.Where(x => x.Severity == DiagnosticSeverity.Error)) Console.Error.WriteLine(d);
if (!result.Success)
{
    pe.Close(); pdb.Close();
    File.Delete(Path.Combine(output, "Fixture.dll")); File.Delete(Path.Combine(output, "Fixture.pdb")); File.Delete(Path.Combine(output, "report.json"));
    if (mode == "Strict") foreach (var file in Directory.EnumerateFiles(output, "*.rewritten.cs")) File.Delete(file);
    return 1;
}
File.WriteAllText(Path.Combine(output, "Fixture.runtimeconfig.json"), "{\"runtimeOptions\":{\"tfm\":\"net10.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"10.0.0\"}}}");
return 0;
