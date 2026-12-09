using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// The one rewrite loop shared by the fixture host (Program.cs) and the MSBuild host (RewriteCommand.cs):
// lower query syntax, plan every outermost LINQ chain, trial-compile each replacement, record every site.
internal sealed class RewriteEngine
{
    private readonly CSharpParseOptions parse;
    private readonly bool baseline;
    private readonly string mode;
    private readonly Dictionary<string, string> queryReasons = new(StringComparer.Ordinal);

    internal RewriteEngine(CSharpCompilation compilation, CSharpParseOptions parse, string mode)
    {
        Compilation = compilation; this.parse = parse; this.mode = mode; baseline = mode == "Baseline";
    }

    internal CSharpCompilation Compilation { get; set; }
    internal List<string> Helpers { get; } = new();
    internal List<object> Records { get; } = new();
    internal HashSet<string> RewrittenPaths { get; } = new(StringComparer.Ordinal);

    internal string GeneratedSource(IEnumerable<string> emitted)
    {
        var parts = emitted.ToArray();
        return GeneratedSupport.For(parts) + " internal static class LinqLiteGenerated { " + string.Join("\n", parts) + " }";
    }

    private static string Location(SyntaxTree tree, SyntaxNode node) => $"{tree.FilePath}:{node.GetLocation().GetLineSpan().StartLinePosition.Line + 1}";

    // A replacement is accepted only if the rewritten tree and the generated helpers bind without errors; otherwise the site stays original.
    // What the last failed trial compilation reported (empty after a success): the reason of a site that falls back for it.
    private string TrialFailure = "";

    // Only what the replacement can change is bound: the member that holds the replaced expression, and in the generated tree the support types and the new helper (the helpers
    // accepted earlier were checked when they were accepted). Binding the whole tree for every one of thousands of sites made the corpus build quadratic (13 minutes for 3232 sites).
    // Where the time of the trial compilations went (HOST-COST line of the host): the text and parse of the generated tree, the candidate compilation, the diagnostics of the rewritten member and of the generated parts.
    internal static readonly System.Diagnostics.Stopwatch TrialText = new(), TrialParse = new(), TrialCandidate = new(), TrialRewritten = new(), TrialGenerated = new();
    internal static readonly System.Diagnostics.Stopwatch SiteModel = new(), SitePlan = new(), SiteRecord = new(), SiteReplace = new();
    internal static int Trials;
    internal static long TrialChars;

    // The generated tree of a trial is the accepted helpers with the one under trial added. It is derived from the tree of the accepted helpers by a text change (an incremental parse that reuses every unchanged node), not parsed again from its text: a full parse of the
    // whole text for each of thousands of sites made the corpus build quadratic in the number of helpers. The tree is the one a parse of the same text gives; the text of the generated file is not changed by it.
    private SyntaxTree? acceptedTree;
    private string acceptedText = "";
    private (string Text, SyntaxTree Tree)? lastTrial;

    private SyntaxTree TrialTree(string trialText)
    {
        var accepted = GeneratedSource(Helpers);
        if (acceptedTree == null || acceptedText != accepted)
        {
            acceptedTree = lastTrial is { } last && last.Text == accepted ? last.Tree : CSharpSyntaxTree.ParseText(accepted, parse, "LinqLiteTrial.g.cs", Encoding.UTF8);
            acceptedText = accepted;
        }
        var from = 0;
        var limit = Math.Min(accepted.Length, trialText.Length);
        while (from < limit && accepted[from] == trialText[from]) from++;
        var oldEnd = accepted.Length;
        var newEnd = trialText.Length;
        while (oldEnd > from && newEnd > from && accepted[oldEnd - 1] == trialText[newEnd - 1]) { oldEnd--; newEnd--; }
        var changed = acceptedTree.GetText().WithChanges(new Microsoft.CodeAnalysis.Text.TextChange(new Microsoft.CodeAnalysis.Text.TextSpan(from, oldEnd - from), trialText.Substring(from, newEnd - from)));
        var tree = acceptedTree.WithChangedText(changed);
        lastTrial = (trialText, tree);
        return tree;
    }

    // The failures of the support types at the head of the generated tree, by the text of the head: the same text binds the same way whatever helpers follow, so it is bound once.
    private readonly Dictionary<string, string[]> headerFailures = new(StringComparer.Ordinal);

    private static string[] FailuresOf(IEnumerable<Diagnostic> diagnostics, SyntaxTree generated) =>
        [.. diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error || d.Severity == DiagnosticSeverity.Warning && d.Id.StartsWith("CS86", StringComparison.Ordinal) && d.Location.SourceTree == generated).Select(d => d.Id + " " + d.GetMessage())];

    private bool Compiles(CSharpCompilation basis, SyntaxTree tree, SyntaxNode newRoot, string helper, int position)
    {
        Trials++;
        var rewritten = tree.WithRootAndOptions(newRoot, tree.Options);
        TrialText.Start();
        var generatedText = GeneratedSource(Helpers.Append(helper));
        TrialText.Stop();
        TrialChars += generatedText.Length;
        TrialParse.Start();
        var generated = TrialTree(generatedText);
        TrialParse.Stop();
        TrialCandidate.Start();
        var candidate = basis.ReplaceSyntaxTree(tree, rewritten).AddSyntaxTrees(generated);
        var rewrittenModel = candidate.GetSemanticModel(rewritten);
        var generatedModel = candidate.GetSemanticModel(generated);
        TrialCandidate.Stop();
        TrialRewritten.Start();
        // Errors anywhere in the checked parts, and nullable warnings (CS86xx) in the generated tree: its support types are nullable-enabled, and a warning there would fail a project that treats warnings as errors.
        var member = newRoot.FindToken(Math.Min(position, Math.Max(0, newRoot.FullSpan.End - 1))).Parent?.AncestorsAndSelf().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.MemberDeclarationSyntax>().FirstOrDefault();
        var rewrittenDiagnostics = member == null || member is Microsoft.CodeAnalysis.CSharp.Syntax.GlobalStatementSyntax ? rewrittenModel.GetDiagnostics() : rewrittenModel.GetDiagnostics(member.FullSpan);
        var failures = FailuresOf(rewrittenDiagnostics, generated);
        TrialRewritten.Stop();
        TrialGenerated.Start();
        var helperStart = generatedText.Length - 2 - helper.Length;
        var headerEnd = generatedText.IndexOf(" internal static class LinqLiteGenerated { ", StringComparison.Ordinal);
        if (helperStart > 0 && headerEnd >= 0 && string.CompareOrdinal(generatedText, helperStart, helper, 0, helper.Length) == 0)
        {
            var head = generatedText.Substring(0, headerEnd + 1);
            if (!headerFailures.TryGetValue(head, out var headFailures)) headerFailures[head] = headFailures = FailuresOf(generatedModel.GetDiagnostics(new Microsoft.CodeAnalysis.Text.TextSpan(0, headerEnd + 1)), generated);
            failures = [.. failures, .. headFailures, .. FailuresOf(generatedModel.GetDiagnostics(new Microsoft.CodeAnalysis.Text.TextSpan(helperStart, helper.Length)), generated)];
        }
        else failures = [.. failures, .. FailuresOf(generatedModel.GetDiagnostics(), generated)];
        TrialGenerated.Stop();
        TrialFailure = failures.Length == 0 ? "" : ": " + string.Join("; ", failures.Take(3));
        return failures.Length == 0;
    }

    // The report field `lambdas` of a compiled site: none, inlined, delegate, partial, or retried (inlined helper that did not compile, delegates used instead).
    private static string Lambdas(bool retried) => retried && QueryPlanner.LambdaStrategy != "none" ? "retried" : QueryPlanner.LambdaStrategy;

    private static bool RetryWithoutInlining(InvocationExpressionSyntax node, SemanticModel model, int id, out ExpressionSyntax? expression, out string? helper)
    {
        QueryPlanner.InlineLambdas = false;
        QueryPlanner.BeginSite(keepChain: true);
        try { return QueryPlanner.TryRewrite(node, model, id, out expression, out helper, out _); }
        finally { QueryPlanner.InlineLambdas = true; }
    }

    internal void Run()
    {
        // The baseline run only reports statuses and compiles nothing, so it needs no inlined helpers.
        QueryPlanner.InlineLambdas = !baseline;
        if (!baseline) foreach (var original in Compilation.SyntaxTrees.ToArray()) LowerQueries(original);
        foreach (var original in Compilation.SyntaxTrees.ToArray()) RewriteRoots(original);
    }

    private void LowerQueries(SyntaxTree original)
    {
        var tree = original;
        // Work from the end so changing one query cannot invalidate earlier source spans.
        var spans = tree.GetRoot().DescendantNodes().OfType<QueryExpressionSyntax>().Select(q => q.Span).OrderByDescending(s => s.Start).ToArray();
        foreach (var span in spans)
        {
            var root = tree.GetRoot();
            var query = root.FindNode(span, getInnermostNodeForTie: true).AncestorsAndSelf().OfType<QueryExpressionSyntax>().FirstOrDefault(n => n.Span == span);
            if (query == null) continue;
            var key = Location(tree, query);
            var context = Context(query, Compilation.GetSemanticModel(tree));
            var lowered = QuerySyntaxLowering.Lower(query, Compilation.GetSemanticModel(tree));
            if (lowered == null) { queryReasons[key] = "query clause shape is not lowered"; continue; }
            var outer = query.Ancestors().OfType<InvocationExpressionSyntax>().TakeWhile(i => i.Expression is MemberAccessExpressionSyntax m && m.Expression.Span.Contains(query.Span)).LastOrDefault();
            if (outer == null && (query.Parent is not ForEachStatementSyntax each || each.Expression != query) && (query.Parent is not ArgumentSyntax argument || argument.Expression != query)) continue;
            ExpressionSyntax target = (ExpressionSyntax?)outer ?? query;
            var marker = new SyntaxAnnotation();
            var candidate = (outer == null ? lowered : outer.ReplaceNode(query, lowered.WithTriviaFrom(query))).WithAdditionalAnnotations(marker);
            var candidateTree = tree.WithRootAndOptions(root.ReplaceNode(target, candidate), tree.Options);
            var candidateCompilation = Compilation.ReplaceSyntaxTree(tree, candidateTree);
            var candidateRoot = candidateTree.GetRoot().GetAnnotatedNodes(marker).OfType<InvocationExpressionSyntax>().Single();
            var operators = QueryPlanner.Operators(candidateRoot, candidateCompilation.GetSemanticModel(candidateTree));
            QueryPlanner.BeginSite();
            if (!QueryPlanner.TryRewrite(candidateRoot, candidateCompilation.GetSemanticModel(candidateTree), Helpers.Count, out var expression, out var helper, out var reason)) { queryReasons[key] = reason; continue; }
            var rewrittenRoot = candidateTree.GetRoot().ReplaceNode(candidateRoot, expression!.WithTriviaFrom(target));
            var retried = false;
            var candidateModel = candidateCompilation.GetSemanticModel(candidateTree);
            var bound = Compiles(candidateCompilation, candidateTree, rewrittenRoot, helper!, target.SpanStart);
            if (!bound && QueryPlanner.InlineLambdas && RetryWithoutInlining(candidateRoot, candidateModel, Helpers.Count, out expression, out helper))
            {
                // The helper with its lambdas moved in did not bind: keep the delegates for this site and try again.
                retried = true;
                rewrittenRoot = candidateTree.GetRoot().ReplaceNode(candidateRoot, expression!.WithTriviaFrom(target));
                bound = Compiles(candidateCompilation, candidateTree, rewrittenRoot, helper!, target.SpanStart);
            }
            if (!bound && QueryPlanner.Composed)
            {
                // The composed helper did not bind either way: the old planner keeps the site (see RewriteRoots).
                QueryPlanner.ComposeFallbacks++;
                QueryPlanner.Compose = false;
                try
                {
                    QueryPlanner.BeginSite(keepChain: true);
                    retried = false;
                    if (QueryPlanner.TryRewrite(candidateRoot, candidateModel, Helpers.Count, out expression, out helper, out reason))
                    {
                        rewrittenRoot = candidateTree.GetRoot().ReplaceNode(candidateRoot, expression!.WithTriviaFrom(target));
                        bound = Compiles(candidateCompilation, candidateTree, rewrittenRoot, helper!, target.SpanStart);
                        if (!bound && QueryPlanner.InlineLambdas && RetryWithoutInlining(candidateRoot, candidateModel, Helpers.Count, out expression, out helper))
                        {
                            retried = true;
                            rewrittenRoot = candidateTree.GetRoot().ReplaceNode(candidateRoot, expression!.WithTriviaFrom(target));
                            bound = Compiles(candidateCompilation, candidateTree, rewrittenRoot, helper!, target.SpanStart);
                        }
                    }
                }
                finally { QueryPlanner.Compose = true; }
            }
            if (!bound) { queryReasons[key] = "lowered query helper could not be compiled"; continue; }
            var rewritten = candidateTree.WithRootAndOptions(rewrittenRoot, candidateTree.Options);
            Compilation = candidateCompilation.ReplaceSyntaxTree(candidateTree, rewritten);
            tree = rewritten;
            Helpers.Add(helper!);
            RewrittenPaths.Add(tree.FilePath);
            Records.Add(new { location = key, status = "Compiled", reason, allocation = "GeneratedLoop", rule = "FUSED-LOOP", family = "sync", lambdas = Lambdas(retried), operators, clauses = Clauses(query), context, bclChain = QueryPlanner.ChainField ?? "", emission = QueryPlanner.Emission });
        }
    }

    private void RewriteRoots(SyntaxTree original)
    {
        var tree = original;
        var model = Compilation.GetSemanticModel(tree);
        var invocations = tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().Where(i => QueryPlanner.IsLinq(model.GetSymbolInfo(i).Symbol)).ToArray();
        var roots = invocations.Where(i => !i.Ancestors().OfType<InvocationExpressionSyntax>().Any(a => invocations.Contains(a) && a.Expression is MemberAccessExpressionSyntax m && (m.Expression.Span.Contains(i.Span) || a.ArgumentList.Arguments.Count != 0 && a.ArgumentList.Arguments[0].Expression.Span.Contains(i.Span) && model.GetSymbolInfo(a).Symbol is IMethodSymbol method && method.ReducedFrom == null))).ToArray();
        // What the report says about a site is read from the original tree: a site that contains another site (a LINQ call inside its lambda or its second operand) has a different span once the inner one was rewritten.
        var originals = roots.ToDictionary(x => x.Span, x => (Location: Location(tree, x), Operators: QueryPlanner.Operators(x, model), Context: Context(x, model), Family: FamilyOf(x, model)));
        // A site that holds other sites (a LINQ call inside its lambda or its second operand) is planned again after the inner ones were rewritten: it is tracked by an annotation, and the model it is planned with
        // sees the helpers generated so far, so the calls that replaced the inner sites bind (nested queries are planned in one pass, inner first).
        var outers = roots.Where(r => roots.Any(o => o != r && r.Span.Contains(o.Span))).ToDictionary(r => r.Span, _ => new SyntaxAnnotation());
        if (outers.Count != 0 && !baseline)
        {
            var annotated = tree.WithRootAndOptions(tree.GetRoot().ReplaceNodes(roots.Where(r => outers.ContainsKey(r.Span)), (o, n) => n.WithAdditionalAnnotations(outers[o.Span])), tree.Options);
            Compilation = Compilation.ReplaceSyntaxTree(tree, annotated);
            tree = annotated;
        }
        var rewrittenSpans = new List<Microsoft.CodeAnalysis.Text.TextSpan>();
        // A site that holds no rewritten site is planned on its own node and the semantic model of the tree as it was read, not on the model of the tree with the other rewrites in it. What the planner and the inliner ask of the model about such a site
        // is the same in both trees: the sites go from the end of the file, a replacement has the type of what it replaces and moves reads of captured variables into arguments by value or leaves a lambda as it was, so no write, no
        // reference and no type is added or removed outside the sites that were replaced. The model of the read tree has bound the tree once; the model of each rewritten tree starts again, and binding the member for each of thousands of sites made
        // the corpus build slow (HOST-COST `model`).
        var read = (Model: model, Nodes: roots.ToDictionary(r => r.Span));
        // Each candidate is checked against the actual earlier rewrites, so sites are processed one at a time from the end of the file.
        foreach (var span in roots.Select(x => x.Span).OrderByDescending(s => s.Start))
        {
            var root = tree.GetRoot();
            var changedInside = outers.TryGetValue(span, out var annotation) && rewrittenSpans.Any(r => span.Contains(r));
            var node = changedInside ? root.GetAnnotatedNodes(annotation!).OfType<InvocationExpressionSyntax>().FirstOrDefault() : root.FindNode(span, getInnermostNodeForTie: true).AncestorsAndSelf().OfType<InvocationExpressionSyntax>().FirstOrDefault(n => n.Span == span);
            if (node == null)
            {
                // The outer site is not planned again after an inner site changed it: it stays original, and the report must still list it (FR-050).
                var lost = originals[span];
                Records.Add(new { location = lost.Location, status = baseline ? "Baseline" : mode == "Strict" ? "Error" : "Fallback", reason = "an inner query inside this site was rewritten first; the outer site is not planned again (BCL)", allocation = "ExternalUnknown", rule = "none", family = lost.Family, lambdas = "none", operators = lost.Operators, clauses = Array.Empty<string>(), context = lost.Context });
                continue;
            }
            SiteModel.Start();
            var planned = changedInside ? node : read.Nodes[span];
            model = changedInside ? Compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(GeneratedSource(Helpers), parse, "LinqLiteHelpers.g.cs", Encoding.UTF8)).GetSemanticModel(tree) : read.Model;
            var operators = QueryPlanner.Operators(planned, model);
            SiteModel.Stop();
            SitePlan.Start();
            QueryPlanner.BeginSite();
            var supported = QueryPlanner.TryRewrite(planned, model, Helpers.Count, out var expression, out var helper, out var reason);
            var family = FamilyOf(planned, model);
            SitePlan.Stop();
            // A family without a lowering (Queryable, PLINQ, async): Soft keeps the call, Strict refuses it (LL1001); the planner is not asked to explain it.
            if (!supported && family != "sync") reason = "family-not-lowered";
            var rewrittenRoot = supported ? root.ReplaceNode(node, expression!.WithTriviaFrom(node)) : root;
            var retried = false;
            if (supported && !baseline)
            {
                // One trial for the planned helper; a helper with its lambdas moved in that did not bind is planned again with the delegates and tried once more.
                var bound = Compiles(Compilation, tree, rewrittenRoot, helper!, node.SpanStart);
                if (!bound && QueryPlanner.InlineLambdas)
                {
                    if (RetryWithoutInlining(planned, model, Helpers.Count, out expression, out helper))
                    {
                        retried = true;
                        rewrittenRoot = root.ReplaceNode(node, expression!.WithTriviaFrom(node));
                        bound = Compiles(Compilation, tree, rewrittenRoot, helper!, node.SpanStart);
                    }
                    else supported = false;
                }
                if (supported && !bound && QueryPlanner.Composed)
                {
                    // The composed helper did not bind, with the lambdas inlined or as delegates: the old planner keeps the site, so the compiled count cannot fall. The count of these is in the EMIT-COST line.
                    QueryPlanner.ComposeFallbacks++;
                    QueryPlanner.Compose = false;
                    try
                    {
                        QueryPlanner.BeginSite(keepChain: true);
                        supported = QueryPlanner.TryRewrite(planned, model, Helpers.Count, out expression, out helper, out reason);
                        retried = false;
                        if (supported)
                        {
                            rewrittenRoot = root.ReplaceNode(node, expression!.WithTriviaFrom(node));
                            bound = Compiles(Compilation, tree, rewrittenRoot, helper!, node.SpanStart);
                            if (!bound && QueryPlanner.InlineLambdas)
                            {
                                if (RetryWithoutInlining(planned, model, Helpers.Count, out expression, out helper))
                                {
                                    retried = true;
                                    rewrittenRoot = root.ReplaceNode(node, expression!.WithTriviaFrom(node));
                                    bound = Compiles(Compilation, tree, rewrittenRoot, helper!, node.SpanStart);
                                }
                                else supported = false;
                            }
                        }
                    }
                    finally { QueryPlanner.Compose = true; }
                }
                if (supported && !bound) { supported = false; reason = "generated helper could not be compiled" + (TrialFailure.Contains("CS86", StringComparison.Ordinal) ? TrialFailure : ""); }
            }
            SiteRecord.Start();
            var status = baseline ? "Baseline" : supported ? "Compiled" : mode == "Strict" ? "Error" : "Fallback";
            Records.Add(new { location = originals[span].Location, status, reason, allocation = supported && !baseline ? "GeneratedLoop" : "ExternalUnknown", rule = supported ? "FUSED-LOOP" : "none", family, lambdas = supported && !baseline ? Lambdas(retried) : "none", operators, clauses = Array.Empty<string>(), context = Context(planned, model), bclChain = QueryPlanner.ChainField ?? "", emission = supported && !baseline ? QueryPlanner.Emission : "text" });
            SiteRecord.Stop();
            if (!supported || baseline) continue;
            SiteReplace.Start();
            var rewritten = tree.WithRootAndOptions(rewrittenRoot, tree.Options);
            Compilation = Compilation.ReplaceSyntaxTree(tree, rewritten);
            tree = rewritten;
            Helpers.Add(helper!);
            RewrittenPaths.Add(tree.FilePath);
            rewrittenSpans.Add(span);
            SiteReplace.Stop();
        }
        model = Compilation.GetSemanticModel(tree);
        foreach (var query in tree.GetRoot().DescendantNodes().OfType<QueryExpressionSyntax>())
            Records.Add(new { location = Location(tree, query), status = baseline ? "Baseline" : mode == "Strict" ? "Error" : "Fallback", reason = queryReasons.GetValueOrDefault(Location(tree, query)) ?? "query-expression lowering is not supported", allocation = "ExternalUnknown", rule = "none", family = "sync", lambdas = "none", operators = Array.Empty<string>(), clauses = Clauses(query), context = Context(query, model) });
        foreach (var expression in MethodGroups(tree, model))
            Records.Add(new { location = Location(tree, expression), status = baseline ? "Baseline" : mode == "Strict" ? "Error" : "Fallback", reason = "LINQ method group cannot be rewritten", allocation = "ExternalUnknown", rule = "none", family = FamilyOf(expression, model), lambdas = "none", operators = model.GetSymbolInfo(expression).Symbol is IMethodSymbol group ? new[] { QueryPlanner.Signature(group) } : Array.Empty<string>(), clauses = Array.Empty<string>(), context = Context(expression, model) });
    }

    // The family of a site: sync unless the chain holds a call of another framework LINQ class (a PLINQ or async link below a sync tail makes the whole site not lowered).
    private static string FamilyOf(SyntaxNode node, SemanticModel model)
    {
        if (node is InvocationExpressionSyntax)
        {
            var foreign = QueryPlanner.Operators((ExpressionSyntax)node, model).FirstOrDefault(o => !o.StartsWith("Enumerable.", StringComparison.Ordinal));
            return foreign == null ? "sync" : FrameworkLinq.Family(foreign[..foreign.IndexOf('.')]);
        }
        return model.GetSymbolInfo(node).Symbol is IMethodSymbol method && QueryPlanner.IsFrameworkLinq(method) ? QueryPlanner.Family(method) : "sync";
    }

    // Language context of a site (FR-021), for the conformance matrix: how the query is written and where it sits.
    private static string[] Context(SyntaxNode node, SemanticModel model)
    {
        var tags = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var ancestor in node.Ancestors())
            switch (ancestor)
            {
                case LocalFunctionStatementSyntax: tags.Add("local-function"); break;
                case LambdaExpressionSyntax lambda: tags.Add("lambda"); if (lambda.Block != null) tags.Add("block-lambda"); break;
                case MethodDeclarationSyntax { TypeParameterList: not null }: tags.Add("generic-method"); break;
                case ArrowExpressionClauseSyntax: tags.Add("expression-bodied-member"); break;
                case GlobalStatementSyntax: tags.Add("top-level-statement"); break;
                case TypeDeclarationSyntax type when type.Modifiers.Any(SyntaxKind.PartialKeyword): tags.Add("partial-type"); break;
                case InvocationExpressionSyntax outer when QueryPlanner.IsFrameworkLinq(model.GetSymbolInfo(outer).Symbol): tags.Add("nested-query"); break;
            }
        if (node is InvocationExpressionSyntax call && model.GetSymbolInfo(call).Symbol is IMethodSymbol method) tags.Add(method.ReducedFrom != null ? "extension-call" : "static-call");
        if (node is InvocationExpressionSyntax chain) tags.Add(QueryPlanner.SourceKind(chain, model));
        return tags.ToArray();
    }

    // Clause keywords of a query expression (FR-021), for the conformance matrix.
    private static string[] Clauses(QueryExpressionSyntax query) => query.DescendantNodesAndSelf().SelectMany(node => node switch
    {
        FromClauseSyntax => ["from"],
        LetClauseSyntax => ["let"],
        WhereClauseSyntax => ["where"],
        OrderByClauseSyntax => ["orderby"],
        SelectClauseSyntax => ["select"],
        GroupClauseSyntax => ["group"],
        QueryContinuationSyntax => ["into"],
        JoinClauseSyntax { Into: not null } => ["join", "join-into"],
        JoinClauseSyntax => ["join"],
        _ => Array.Empty<string>()
    }).Distinct().OrderBy(name => name, StringComparer.Ordinal).ToArray();

    private static IEnumerable<ExpressionSyntax> MethodGroups(SyntaxTree tree, SemanticModel model) =>
        tree.GetRoot().DescendantNodes().OfType<ExpressionSyntax>().Where(expression => (expression is MemberAccessExpressionSyntax || expression is IdentifierNameSyntax) && expression.Parent is not MemberAccessExpressionSyntax &&
            !(expression.Parent is InvocationExpressionSyntax call && call.Expression == expression) && QueryPlanner.IsFrameworkLinq(model.GetSymbolInfo(expression).Symbol));

    // Final audit (FR-013, AC-14, AC-20): any bound LINQ call, query expression or method group left in the final trees is a Strict error.
    internal List<string> StrictFailures()
    {
        var failures = new List<string>();
        foreach (var tree in Compilation.SyntaxTrees)
        {
            var model = Compilation.GetSemanticModel(tree);
            var groups = MethodGroups(tree, model).ToHashSet();
            foreach (var node in tree.GetRoot().DescendantNodes())
                if (node is QueryExpressionSyntax || node is InvocationExpressionSyntax invocation && QueryPlanner.IsFrameworkLinq(model.GetSymbolInfo(invocation).Symbol) ||
                    node is ExpressionSyntax expression && groups.Contains(expression))
                {
                    var method = (node is InvocationExpressionSyntax call ? model.GetSymbolInfo(call).Symbol : model.GetSymbolInfo(node).Symbol) as IMethodSymbol;
                    failures.Add(method != null && QueryPlanner.Family(method) != "sync"
                        ? $"{Location(tree, node)}: error LL1001: unsupported operator {method.ContainingType.Name}.{method.Name}: family-not-lowered ({QueryPlanner.Family(method)}); an unchanged PLINQ, async or Queryable call is not a compiled query"
                        : $"{Location(tree, node)}: error LL9002: unrewritten LINQ operation or method group{(method == null ? "" : $" ({method.ContainingType.Name}.{method.Name})")}");
                }
        }
        return failures;
    }
}
