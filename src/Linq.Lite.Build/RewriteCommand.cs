using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class RewriteCommand
{
    internal static int Run(string[] args)
    {
        try { return Rewrite(args); }
        catch (Exception ex) { Console.Error.WriteLine($"LL9001: rewrite failed: {ex.Message}"); return 1; }
    }

    private static int Rewrite(string[] args)
    {
        if (args.Length < 5 || args[0] is not ("Soft" or "Strict"))
        {
            Console.Error.WriteLine("Usage: rewrite Soft|Strict output-directory refs-file defines source...");
            return 2;
        }
        var output = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(output);
        // A failed invocation must never leave a usable previous manifest.
        var manifest = Path.Combine(output, "sources.txt");
        File.Delete(manifest);
        var parse = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp14)
            .WithPreprocessorSymbols(args[3].Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries));
        var paths = args.Skip(4).Select(Path.GetFullPath).Distinct(StringComparer.Ordinal).ToArray();
        var trees = paths.Select(p => CSharpSyntaxTree.ParseText(File.ReadAllText(p), parse, p, Encoding.UTF8)).ToArray();
        var references = File.ReadAllLines(args[2]).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.Ordinal)
            .Select(p => MetadataReference.CreateFromFile(p)).ToArray();
        var compilation = CSharpCompilation.Create("LinqLiteConsumer", trees, references,
            new CSharpCompilationOptions(trees.Any(t => t.GetRoot().DescendantNodes().OfType<GlobalStatementSyntax>().Any()) ? OutputKind.ConsoleApplication : OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var helpers = new List<string>();
        var records = new List<object>();
        string GeneratedSource(IEnumerable<string> emitted)
        {
            var parts = emitted.ToArray();
            var grouping = parts.Any(h => h.Contains("global::LinqLiteGroup<", StringComparison.Ordinal))
                ? "internal sealed class LinqLiteGroup<K,V> : global::System.Linq.IGrouping<K,V> { private readonly global::System.Collections.Generic.List<V> values = new(); public K Key { get; } internal LinqLiteGroup(K key) { Key = key; } internal void Add(V value) => values.Add(value); public global::System.Collections.Generic.IEnumerator<V> GetEnumerator() => values.GetEnumerator(); global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }" : "";
            return grouping + " internal static class LinqLiteGenerated { " + string.Join("\n", parts) + " }";
        }
        bool Compiles(SyntaxTree tree, SyntaxNode root, string helper)
        {
            var candidate = compilation.ReplaceSyntaxTree(tree, tree.WithRootAndOptions(root, tree.Options));
            var generated = CSharpSyntaxTree.ParseText(GeneratedSource(helpers.Append(helper)), parse);
            return !candidate.AddSyntaxTrees(generated).GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error);
        }
        foreach (var original in compilation.SyntaxTrees.ToArray())
        {
            var tree = original;
            var spans = tree.GetRoot().DescendantNodes().OfType<QueryExpressionSyntax>().Select(q => q.Span).OrderByDescending(s => s.Start).ToArray();
            foreach (var span in spans)
            {
                var root = tree.GetRoot();
                var query = root.FindNode(span, getInnermostNodeForTie: true).AncestorsAndSelf().OfType<QueryExpressionSyntax>().FirstOrDefault(n => n.Span == span);
                if (query == null) continue;
                var lowered = QuerySyntaxLowering.Lower(query, compilation.GetSemanticModel(tree));
                var outer = query.Ancestors().OfType<InvocationExpressionSyntax>().TakeWhile(i => i.Expression is MemberAccessExpressionSyntax m && m.Expression.Span.Contains(query.Span)).LastOrDefault();
                if (lowered == null || outer == null && (query.Parent is not ForEachStatementSyntax each || each.Expression != query) && (query.Parent is not ArgumentSyntax argument || argument.Expression != query)) continue;
                ExpressionSyntax target = (ExpressionSyntax?)outer ?? query;
                var marker = new SyntaxAnnotation();
                var candidate = (outer == null ? lowered : outer.ReplaceNode(query, lowered.WithTriviaFrom(query))).WithAdditionalAnnotations(marker);
                var candidateTree = tree.WithRootAndOptions(root.ReplaceNode(target, candidate), tree.Options);
                var candidateCompilation = compilation.ReplaceSyntaxTree(tree, candidateTree);
                var candidateRoot = candidateTree.GetRoot().GetAnnotatedNodes(marker).OfType<InvocationExpressionSyntax>().Single();
                if (!QueryPlanner.TryRewrite(candidateRoot, candidateCompilation.GetSemanticModel(candidateTree), helpers.Count, out var expression, out var helper, out var reason)) continue;
                var rewrittenRoot = candidateTree.GetRoot().ReplaceNode(candidateRoot, expression!.WithTriviaFrom(target));
                var saved = compilation;
                compilation = candidateCompilation;
                var valid = Compiles(candidateTree, rewrittenRoot, helper!);
                compilation = saved;
                if (!valid) continue;
                var rewritten = candidateTree.WithRootAndOptions(rewrittenRoot, candidateTree.Options);
                compilation = compilation.ReplaceSyntaxTree(tree, rewritten);
                tree = rewritten;
                helpers.Add(helper!);
                records.Add(new { location = $"{tree.FilePath}:{query.GetLocation().GetLineSpan().StartLinePosition.Line + 1}", status = "Compiled", reason });
            }
            var model = compilation.GetSemanticModel(tree);
            var invocations = tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().Where(i => QueryPlanner.IsLinq(model.GetSymbolInfo(i).Symbol)).ToArray();
            var roots = invocations.Where(i => !i.Ancestors().OfType<InvocationExpressionSyntax>().Any(a => invocations.Contains(a) && a.Expression is MemberAccessExpressionSyntax m && (m.Expression.Span.Contains(i.Span) || a.ArgumentList.Arguments.Count != 0 && a.ArgumentList.Arguments[0].Expression.Span.Contains(i.Span) && model.GetSymbolInfo(a).Symbol is IMethodSymbol method && method.ReducedFrom == null))).ToArray();
            // Process separately so every candidate is checked against the actual earlier rewrites.
            foreach (var span in roots.Select(x => x.Span).OrderByDescending(s => s.Start))
            {
                var root = tree.GetRoot();
                var node = root.FindNode(span, getInnermostNodeForTie: true).AncestorsAndSelf().OfType<InvocationExpressionSyntax>().FirstOrDefault(n => n.Span == span);
                if (node == null) continue;
                model = compilation.GetSemanticModel(tree);
                var supported = QueryPlanner.TryRewrite(node, model, helpers.Count, out var expression, out var helper, out var reason);
                var rewrittenRoot = supported ? root.ReplaceNode(node, expression!.WithTriviaFrom(node)) : root;
                if (supported && !Compiles(tree, rewrittenRoot, helper!)) { supported = false; reason = "generated code could not be proven to compile"; }
                records.Add(new { location = $"{tree.FilePath}:{node.GetLocation().GetLineSpan().StartLinePosition.Line + 1}", status = supported ? "Compiled" : args[0] == "Strict" ? "Error" : "Fallback", reason });
                if (!supported) continue;
                var rewritten = tree.WithRootAndOptions(rewrittenRoot, tree.Options);
                compilation = compilation.ReplaceSyntaxTree(tree, rewritten);
                tree = rewritten;
                helpers.Add(helper!);
            }
        }
        if (args[0] == "Strict")
        {
            var failures = new List<string>();
            foreach (var tree in compilation.SyntaxTrees)
            {
                var model = compilation.GetSemanticModel(tree);
                foreach (var node in tree.GetRoot().DescendantNodes())
                    if (node is QueryExpressionSyntax || node is InvocationExpressionSyntax invocation && QueryPlanner.IsLinq(model.GetSymbolInfo(invocation).Symbol) ||
                        node is ExpressionSyntax expression && (expression is MemberAccessExpressionSyntax || expression is IdentifierNameSyntax) && expression.Parent is not MemberAccessExpressionSyntax && !(expression.Parent is InvocationExpressionSyntax call && call.Expression == expression) && QueryPlanner.IsLinq(model.GetSymbolInfo(expression).Symbol))
                        failures.Add($"{tree.FilePath}:{node.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: error LL9002: unrewritten LINQ operation or method group");
            }
            if (failures.Count != 0) { foreach (var failure in failures) Console.Error.WriteLine(failure); return 1; }
        }
        var resultPaths = new List<string>();
        var index = 0;
        foreach (var tree in compilation.SyntaxTrees)
        {
            var path = Path.Combine(output, $"source{index++:D4}.rewritten.cs");
            // #line maps consumer source to the original document; generated helpers retain their own document.
            var originalPath = tree.FilePath.Replace("\\", "\\\\").Replace("\"", "\\\"");
            File.WriteAllText(path, $"#line 1 \"{originalPath}\"\n" + tree.GetRoot().ToFullString(), new UTF8Encoding(false));
            resultPaths.Add(path);
        }
        var generatedPath = Path.Combine(output, "LinqLiteGenerated.rewritten.cs");
        File.WriteAllText(generatedPath, "#pragma warning disable CS0162, CS0164, CS0219\n" + GeneratedSource(helpers), new UTF8Encoding(false));
        resultPaths.Add(generatedPath);
        File.WriteAllText(Path.Combine(output, "report.json"), JsonSerializer.Serialize(new { schema = 1, mode = args[0], queries = records }, new JsonSerializerOptions { WriteIndented = true }) + "\n");
        File.WriteAllLines(manifest, resultPaths);
        return 0;
    }
}
