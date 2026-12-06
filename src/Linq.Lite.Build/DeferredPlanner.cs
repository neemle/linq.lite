using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Each operator has its own iterator: this preserves the streaming order and
// gives every enumeration fresh counters and sets. Validation stays outside
// the iterator, as it does in Enumerable's public entry points.
internal static partial class DeferredPlanner
{
    private static bool SafeSortKey(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol n && n.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T) return SafeSortKey(n.TypeArguments[0]);
        return type.TypeKind == TypeKind.Enum || type.SpecialType is SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_Byte or SpecialType.System_SByte or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal or SpecialType.System_String or SpecialType.System_DateTime || type.ToDisplayString() is "System.Guid" or "System.DateTimeOffset" or "System.TimeSpan";
    }

    private static bool IsJoinConsumer(ExpressionSyntax root, SemanticModel model)
    {
        if (model.GetTypeInfo(root).ConvertedType is not INamedTypeSymbol resultType || resultType.OriginalDefinition.ToDisplayString() != "System.Collections.Generic.IEnumerable<T>") return false;
        if (root.Parent is not ArgumentSyntax argument || argument.NameColon != null || argument.Parent is not ArgumentListSyntax list || list.Arguments.Any(a => a.NameColon != null) || list.Parent is not InvocationExpressionSyntax call || model.GetSymbolInfo(call).Symbol is not IMethodSymbol consumer || consumer.ReducedFrom != null) return false;
        var index = list.Arguments.IndexOf(argument);
        if (index < 0 || index >= consumer.Parameters.Length || consumer.IsAsync || consumer.IsVirtual || consumer.IsAbstract || consumer.IsOverride || consumer.Parameters.Any(p => p.IsOptional || p.IsParams || p.RefKind != RefKind.None) || consumer.DeclaringSyntaxReferences.Length != 1 || consumer.DeclaringSyntaxReferences[0].GetSyntax() is not MethodDeclarationSyntax declaration || declaration.Modifiers.Any(SyntaxKind.AsyncKeyword)) return false;
        var body = (SyntaxNode?)declaration.Body ?? declaration.ExpressionBody?.Expression;
        if (body == null || body.DescendantNodes().Any(n => n is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or YieldStatementSyntax)) return false;
        var sourceModel = model.Compilation.GetSemanticModel(declaration.SyntaxTree);
        var parameter = consumer.OriginalDefinition.Parameters[index];
        var references = body.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Where(n => SymbolEqualityComparer.Default.Equals(sourceModel.GetSymbolInfo(n).Symbol, parameter)).ToArray();
        if (references.Length != 1 || references[0].Parent is not ArgumentSyntax joinArgument || joinArgument.Expression != references[0] || joinArgument.Parent is not ArgumentListSyntax joinList || joinList.Parent is not InvocationExpressionSyntax join || sourceModel.GetSymbolInfo(join).Symbol is not IMethodSymbol joinMethod || joinMethod.Name != "Join" || joinMethod.ContainingType.SpecialType != SpecialType.System_String) return false;
        var joinIndex = joinList.Arguments.IndexOf(joinArgument);
        if (joinIndex < 0 || joinIndex >= joinMethod.Parameters.Length) return false;
        var type = joinMethod.Parameters[joinIndex].Type as INamedTypeSymbol;
        return type?.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.IEnumerable<T>";
    }

    // The sequence is consumed in place by a foreach or a string.Join-style
    // IEnumerable parameter, or it is held by a single-use IEnumerable<T> local
    // whose only reference is such a consumer (the lambdas stay closures).
    private static bool IsKnownConsumer(InvocationExpressionSyntax root, SemanticModel model)
    {
        if (root.Parent is ForEachStatementSyntax foreachNode && foreachNode.Expression == root) return true;
        if (IsJoinConsumer(root, model)) return true;
        if (root.Parent is LambdaExpressionSyntax { ExpressionBody: var lambdaBody } lambda && lambdaBody == root && lambda.Parent is ArgumentSyntax { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax outerCall } } && model.GetSymbolInfo(outerCall).Symbol is IMethodSymbol { Name: "SelectMany" } selectMany && QueryPlanner.IsLinq(selectMany) && selectMany.ContainingType.ToDisplayString() == "System.Linq.Enumerable") return true;
        if (root.Parent is not EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax declarator } || declarator.Parent is not VariableDeclarationSyntax { Parent: LocalDeclarationStatementSyntax declaration } || declaration.Modifiers.Count != 0) return false;
        if (model.GetDeclaredSymbol(declarator) is not ILocalSymbol local || local.Type is not INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T } || declaration.Parent is not BlockSyntax block) return false;
        var uses = block.DescendantNodes().OfType<IdentifierNameSyntax>().Where(n => SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(n).Symbol, local)).ToArray();
        if (uses.Length != 1 || model.GetTypeInfo(root).Type is not INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T }) return false;
        return uses[0].Parent is ForEachStatementSyntax each && each.Expression == uses[0] || IsJoinConsumer(uses[0], model);
    }

    internal static bool TryRewrite(InvocationExpressionSyntax root, SemanticModel model, int id,
        out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = "escaping deferred sequence may expose LINQ terminal optimizations";
        var escaping = !IsKnownConsumer(root, model);
        reason = "deferred shape is not proven";
        var calls = new List<(IMethodSymbol Method, InvocationExpressionSyntax Call, ExpressionSyntax Source, SeparatedSyntaxList<ArgumentSyntax> Args)>();
        ExpressionSyntax cursor = root;
        while (cursor is InvocationExpressionSyntax call && !QueryPlanner.IsOverridden(call) && model.GetSymbolInfo(call).Symbol is IMethodSymbol method && QueryPlanner.IsLinq(method))
        {
            if (method.ContainingType.ToDisplayString() != "System.Linq.Enumerable" || call.Expression is not MemberAccessExpressionSyntax member) return false;
            bool reduced = method.ReducedFrom != null;
            if (!reduced && call.ArgumentList.Arguments.Count == 0) return false;
            var source = reduced ? member.Expression : call.ArgumentList.Arguments[0].Expression;
            var args = reduced ? call.ArgumentList.Arguments : SyntaxFactory.SeparatedList(call.ArgumentList.Arguments.Skip(1));
            calls.Add((method, call, source, args));
            cursor = source;
        }
        calls.Reverse();
        if (escaping) return TryEscaping(root, calls, cursor, model, id, out replacement, out helper, out reason);
        if (root.Parent is ForEachStatementSyntax fused && fused.Expression == root && !root.Ancestors().Any(a => a is CheckedExpressionSyntax or CheckedStatementSyntax) && TryFused(calls, cursor, model, id, out replacement, out helper)) { reason = "foreach over a Where/Select chain: struct enumerator, no heap allocation"; return true; }
        if (calls.Where((c, i) => c.Method.Name == "Skip" && calls.Take(i).Any(p => p.Method.Name == "Select")).Any())
        { reason = "Skip can bypass an earlier Select in BCL partitions"; return false; }
        if (calls.Where((c, i) => (c.Method.Name is "Skip" or "Take") && calls.Take(i).Any(p => p.Method.Name is "Concat" or "Zip" or "SelectMany" or "Distinct" or "Reverse")).Any())
        { reason = "partitioning a compound iterator is not proven"; return false; }
        // BCL partitions of a List/IList read the live list without version checks; a foreach would check them. The two can only differ if user code
        // runs between two source reads. A lambda-free Skip/Take prefix that is consumed whole by Reverse/OrderBy (which buffer before any user code) cannot be interleaved.
        var lastPartition = calls.FindLastIndex(c => c.Method.Name is "Skip" or "Take");
        if (lastPartition >= 0 && model.GetTypeInfo(cursor).Type is not IArrayTypeSymbol && !QueryPlanner.IsOverridden(cursor) &&
            !(calls.Take(lastPartition + 1).All(c => c.Method.Name is "Skip" or "Take") && lastPartition + 1 < calls.Count && calls[lastPartition + 1].Method.Name is "Reverse" or "OrderBy" or "OrderByDescending"))
        { reason = "partition enumeration of non-array sources is not proven (NFR-010 collection mutation: user code could run between source reads)"; return false; }
        if (calls.Count == 0 || root.Ancestors().Any(a => a is CheckedExpressionSyntax or CheckedStatementSyntax)) return false;
        string Type(ITypeSymbol t) => t.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        bool Valid(ITypeSymbol t) => !t.IsRefLikeType && t.TypeKind is not (TypeKind.Error or TypeKind.Dynamic) &&
            (t is not INamedTypeSymbol n || n.TypeArguments.All(Valid)) && (t is not IArrayTypeSymbol a || Valid(a.ElementType));
        bool Anonymous(ITypeSymbol t) => t.IsAnonymousType || t is IArrayTypeSymbol a && Anonymous(a.ElementType) || t is INamedTypeSymbol n && n.TypeArguments.Any(Anonymous);
        var expression = QueryPlanner.SourceText(cursor);
        var parts = new List<string>();
        for (int i = 0; i < calls.Count; i++)
        {
            var (method, _, _, args) = calls[i];
            var name = method.Name;
            if (name is "OrderBy" or "OrderByDescending")
            {
                if (calls.Take(i).Any(s => s.Method.Name is not ("Where" or "Select" or "Skip" or "Take")) || (model.GetTypeInfo(cursor).Type is not IArrayTypeSymbol and not INamedTypeSymbol { OriginalDefinition.MetadataName: "List`1", ContainingNamespace.Name: "Generic" } && !QueryPlanner.IsOverridden(cursor)) || method.TypeArguments.Length != 2 || Anonymous(method.TypeArguments[0])) return false;
                int end = i + 1;
                while (end < calls.Count && calls[end].Method.Name is "ThenBy" or "ThenByDescending") end++;
                var order = calls.GetRange(i, end - i);
                if (order.Any(s => s.Method.TypeArguments.Length != 2 || !SafeSortKey(s.Method.TypeArguments[1]) || !Valid(s.Method.TypeArguments[1]) || s.Args.Count != 1 || s.Args[0].Expression is not LambdaExpressionSyntax || s.Args[0].NameColon != null || s.Args[0].Expression.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Any(n => QueryPlanner.IsLinq(model.GetSymbolInfo(n).Symbol)))) return false;
                string sortName = $"Deferred{id}_{i}";
                var types = new[] { Type(method.TypeArguments[0]) }.Concat(order.Select(s => Type(s.Method.TypeArguments[1])));
                var genericSort = "<" + string.Join(", ", types) + ">";
                var genericDeclaration = "<T," + string.Join(",", Enumerable.Range(0, order.Count).Select(j => "K" + j)) + ">";
                var selectorParams = string.Join(", ", Enumerable.Range(0, order.Count).Select(j => $"global::System.Func<T,K{j}> f{j}"));
                var validations = string.Join(" ", Enumerable.Range(0, order.Count).Select(j => $"global::System.ArgumentNullException.ThrowIfNull(f{j}, \"keySelector\");"));
                var keys = string.Join(" ", Enumerable.Range(0, order.Count).Select(j => $"var k{j} = new K{j}[buffer.Length]; for (int t = 0; t < buffer.Length; t++) k{j}[t] = f{j}(buffer[t]);"));
                var comparers = string.Join(" ", Enumerable.Range(0, order.Count).Select(j => order[j].Method.TypeArguments[1].SpecialType == SpecialType.System_String ? $"var c{j} = (global::System.Collections.Generic.IComparer<K{j}>)(object)global::System.StringComparer.CurrentCulture;" : $"var c{j} = global::System.Collections.Generic.Comparer<K{j}>.Default;"));
                var comparisons = string.Join(" ", Enumerable.Range(0, order.Count).Select(j => $"int cmp{j} = c{j}.Compare(k{j}[{(order[j].Method.Name.EndsWith("Descending", StringComparison.Ordinal) ? "b" : "a")}], k{j}[{(order[j].Method.Name.EndsWith("Descending", StringComparison.Ordinal) ? "a" : "b")}]); if (cmp{j} != 0) return cmp{j};"));
                parts.Add($"internal static global::System.Collections.Generic.IEnumerable<T> {sortName}{genericDeclaration}(global::System.Collections.Generic.IEnumerable<T> s, {selectorParams}) {{ global::System.ArgumentNullException.ThrowIfNull(s, \"source\"); {validations} return Iterator(); global::System.Collections.Generic.IEnumerable<T> Iterator() {{ var buffer = new global::System.Collections.Generic.List<T>(s).ToArray(); {comparers} {keys} var indices = new int[buffer.Length]; for (int t = 0; t < indices.Length; t++) indices[t] = t; global::System.Array.Sort(indices, (a,b) => {{ {comparisons} return a.CompareTo(b); }}); foreach (int index in indices) yield return buffer[index]; }} }}");
                expression = $"global::LinqLiteGenerated.{sortName}{genericSort}({expression}, {string.Join(", ", order.Select(s => s.Args[0].Expression.ToString()))})";
                i = end - 1;
                continue;
            }
            if (method.TypeArguments.Length == 0 || method.TypeArguments.Any(t => !Valid(t)) || args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
            var rewrittenArgs = args.Select(a => a.Expression).ToArray();
            for (int a = 0; a < args.Count; a++)
            {
                if (name == "SelectMany" && args[a].Expression is LambdaExpressionSyntax { ExpressionBody: InvocationExpressionSyntax innerChain } && QueryPlanner.IsLinq(model.GetSymbolInfo(innerChain).Symbol))
                {
                    // The selector's sequence is only enumerated by this SelectMany, so the inner chain is rewritten as its own pipeline.
                    if (!QueryPlanner.TryRewrite(innerChain, model, id + 200000 + i, out var innerReplacement, out var innerHelper, out reason)) return false;
                    rewrittenArgs[a] = rewrittenArgs[a].ReplaceNode(innerChain, innerReplacement!);
                    parts.Add(innerHelper!);
                    continue;
                }
                // Linq calls inside a lambda argument are rewritten as their own queries (terminal queries evaluate where the call was);
                // a nested sequence that nothing proves consumed makes the whole pipeline fall back.
                if (args[a].Expression is not LambdaExpressionSyntax) { if (args[a].Expression.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Any(n => QueryPlanner.IsLinq(model.GetSymbolInfo(n).Symbol))) return false; continue; }
                var lambdaBody = args[a].Expression;
                var nestedRoots = lambdaBody.DescendantNodes().OfType<InvocationExpressionSyntax>().Where(n => QueryPlanner.IsLinq(model.GetSymbolInfo(n).Symbol) &&
                    !n.Ancestors().TakeWhile(x => x != lambdaBody).Any(x => x is InvocationExpressionSyntax inv && QueryPlanner.IsLinq(model.GetSymbolInfo(inv).Symbol))).ToArray();
                if (nestedRoots.Length == 0) continue;
                var nestedReplacements = new Dictionary<SyntaxNode, ExpressionSyntax>();
                for (var k = 0; k < nestedRoots.Length; k++)
                {
                    if (nestedRoots[k].Ancestors().TakeWhile(x => x != lambdaBody).OfType<LambdaExpressionSyntax>().Any() || !QueryPlanner.TryRewrite(nestedRoots[k], model, id + 300000 + i * 1000 + a * 100 + k, out var nestedReplacement, out var nestedHelper, out reason)) return false;
                    nestedReplacements[nestedRoots[k]] = nestedReplacement!;
                    parts.Add(nestedHelper!);
                }
                rewrittenArgs[a] = rewrittenArgs[a].ReplaceNodes(nestedReplacements.Keys, (old, _) => nestedReplacements[old]);
            }
            var ps = method.ReducedFrom != null ? method.Parameters : method.Parameters.RemoveAt(0);
            string n = $"Deferred{id}_{i}";
            string generic = method.TypeArguments.Any(Anonymous) ? "" : "<" + string.Join(", ", method.TypeArguments.Select(Type)) + ">";
            string parameter, body, validation = "";
            if (name is "Where" or "Select" or "SelectMany")
            {
                if (args.Count != 1 || args[0].Expression is not LambdaExpressionSyntax || ps.Length != 1 || ps[0].Type is not INamedTypeSymbol d || d.DelegateInvokeMethod == null) return false;
                int arity = d.DelegateInvokeMethod.Parameters.Length;
                if (arity is not (1 or 2) || arity == 2 && (name == "SelectMany" || d.DelegateInvokeMethod.Parameters[1].Type.SpecialType != SpecialType.System_Int32)) return false;
                if (name == "Where" && method.TypeArguments.Length != 1 || name != "Where" && method.TypeArguments.Length != 2) return false;
                string result = name == "Where" ? "T" : "R";
                string delegateResult = name == "Where" ? "bool" : name == "SelectMany" ? "global::System.Collections.Generic.IEnumerable<R>" : "R";
                string fn = arity == 1 ? $"global::System.Func<T,{delegateResult}>" : $"global::System.Func<T,int,{delegateResult}>";
                string invoke = arity == 1 ? "f(x)" : "f(x, checked(++index))";
                parameter = $"{fn} f";
                validation = $"global::System.ArgumentNullException.ThrowIfNull(f, \"{(name == "Where" ? "predicate" : "selector")}\");";
                string iteration = name == "Where" ? $"if ({invoke}) yield return x;" : name == "Select" ? $"yield return {invoke};" : $"foreach (var y in {invoke}) yield return y;";
                body = $"internal static global::System.Collections.Generic.IEnumerable<{result}> {n}<{(name == "Where" ? "T" : "T,R")}>(global::System.Collections.Generic.IEnumerable<T> s, {parameter}) {{ global::System.ArgumentNullException.ThrowIfNull(s, \"source\"); {validation} return Iterator(); global::System.Collections.Generic.IEnumerable<{result}> Iterator() {{ {(arity == 2 ? "int index = -1;" : "")} foreach (var x in s) {{ {iteration} }} }} }}";
            }
            else if (name is "Skip" or "Take")
            {
                if (method.TypeArguments.Length != 1 || args.Count != 1 || ps.Length != 1 || ps[0].Type.SpecialType != SpecialType.System_Int32) return false;
                string loop = name == "Skip" ? "if (remaining > 0) { remaining--; continue; } yield return x;" : "yield return x; if (--remaining == 0) yield break;";
                body = $"internal static global::System.Collections.Generic.IEnumerable<T> {n}<T>(global::System.Collections.Generic.IEnumerable<T> s, int count) {{ global::System.ArgumentNullException.ThrowIfNull(s, \"source\"); return Iterator(); global::System.Collections.Generic.IEnumerable<T> Iterator() {{ int remaining = count; {(name == "Take" ? "if (remaining <= 0) yield break;" : "")} foreach (var x in s) {{ {loop} }} }} }}";
            }
            else if (name is "Distinct" or "Reverse")
            {
                if (method.TypeArguments.Length != 1 || args.Count != 0) return false;
                if (name == "Distinct" && !SafeSortKey(method.TypeArguments[0])) { reason = "default equality may have observable side effects"; return false; }
                string loop = name == "Distinct" ? "var seen = new global::System.Collections.Generic.HashSet<T>(); foreach (var x in s) if (seen.Add(x)) yield return x;" : "var items = new global::System.Collections.Generic.List<T>(s); for (int j = items.Count - 1; j >= 0; j--) yield return items[j];";
                body = $"internal static global::System.Collections.Generic.IEnumerable<T> {n}<T>(global::System.Collections.Generic.IEnumerable<T> s) {{ global::System.ArgumentNullException.ThrowIfNull(s, \"source\"); return Iterator(); global::System.Collections.Generic.IEnumerable<T> Iterator() {{ {loop} }} }}";
            }
            else if (name == "Zip")
            {
                if (i != 0 || model.GetTypeInfo(cursor).Type is not IArrayTypeSymbol || method.TypeArguments.Length != 3 || args.Count != 2 || model.GetTypeInfo(args[0].Expression).Type is not IArrayTypeSymbol || ps.Length != 2 || args[1].Expression is not LambdaExpressionSyntax || ps[1].Type is not INamedTypeSymbol selector || selector.DelegateInvokeMethod?.Parameters.Length != 2) return false;
                body = $"internal static global::System.Collections.Generic.IEnumerable<R> {n}<T,U,R>(global::System.Collections.Generic.IEnumerable<T> s, global::System.Collections.Generic.IEnumerable<U> second, global::System.Func<T,U,R> f) {{ global::System.ArgumentNullException.ThrowIfNull(s, \"first\"); global::System.ArgumentNullException.ThrowIfNull(second, \"second\"); global::System.ArgumentNullException.ThrowIfNull(f, \"resultSelector\"); return Iterator(); global::System.Collections.Generic.IEnumerable<R> Iterator() {{ using var a = s.GetEnumerator(); using var b = second.GetEnumerator(); while (a.MoveNext() && b.MoveNext()) yield return f(a.Current, b.Current); }} }}";
            }
            else if (name == "Concat")
            {
                if (method.TypeArguments.Length != 1 || args.Count != 1 || ps.Length != 1) return false;
                body = $"internal static global::System.Collections.Generic.IEnumerable<T> {n}<T>(global::System.Collections.Generic.IEnumerable<T> s, global::System.Collections.Generic.IEnumerable<T> second) {{ global::System.ArgumentNullException.ThrowIfNull(s, \"first\"); global::System.ArgumentNullException.ThrowIfNull(second, \"second\"); return Iterator(); global::System.Collections.Generic.IEnumerable<T> Iterator() {{ foreach (var x in s) yield return x; foreach (var x in second) yield return x; }} }}";
            }
            else if (name == "GroupBy")
            {
                if (method.TypeArguments.Length != 2 || args.Count != 1 || ps.Length != 1 || args[0].Expression is not LambdaExpressionSyntax || method.TypeArguments[1].SpecialType is not (SpecialType.System_Int32 or SpecialType.System_Int64) || Anonymous(method.TypeArguments[0])) return false;
                // Non-null keys only (int/long): groups appear in first-key order, elements in encounter order, built on the first MoveNext.
                body = $"internal static global::System.Collections.Generic.IEnumerable<global::System.Linq.IGrouping<K,T>> {n}<T,K>(global::System.Collections.Generic.IEnumerable<T> s, global::System.Func<T,K> f) where K : notnull {{ global::System.ArgumentNullException.ThrowIfNull(s, \"source\"); global::System.ArgumentNullException.ThrowIfNull(f, \"keySelector\"); return Iterator(); global::System.Collections.Generic.IEnumerable<global::System.Linq.IGrouping<K,T>> Iterator() {{ var groups = new global::System.Collections.Generic.List<global::LinqLiteGroup<K,T>>(); var lookup = new global::System.Collections.Generic.Dictionary<K, global::LinqLiteGroup<K,T>>(); foreach (var v in s) {{ var k = f(v); if (!lookup.TryGetValue(k, out var g)) {{ g = new global::LinqLiteGroup<K,T>(k); lookup.Add(k, g); groups.Add(g); }} g.Add(v); }} foreach (var g in groups) yield return g; }} }}";
            }
            else if (name is "TakeWhile" or "SkipWhile")
            {
                if (method.TypeArguments.Length != 1 || args.Count != 1 || ps.Length != 1 || args[0].Expression is not LambdaExpressionSyntax || ps[0].Type is not INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 }) return false;
                string loop = name == "TakeWhile" ? "foreach (var x in s) { if (!f(x)) yield break; yield return x; }" : "bool skipping = true; foreach (var x in s) { if (skipping && f(x)) continue; skipping = false; yield return x; }";
                body = $"internal static global::System.Collections.Generic.IEnumerable<T> {n}<T>(global::System.Collections.Generic.IEnumerable<T> s, global::System.Func<T,bool> f) {{ global::System.ArgumentNullException.ThrowIfNull(s, \"source\"); global::System.ArgumentNullException.ThrowIfNull(f, \"predicate\"); return Iterator(); global::System.Collections.Generic.IEnumerable<T> Iterator() {{ {loop} }} }}";
            }
            else if (name == "Join")
            {
                if (method.TypeArguments.Length != 4 || args.Count != 4 || ps.Length != 4 || !SafeSortKey(method.TypeArguments[2]) || args.Skip(1).Any(a => a.Expression is not LambdaExpressionSyntax)) return false;
                // Mirrors the BCL join iterator: the first outer element is pulled before the inner lookup is built,
                // an empty lookup ends the sequence without evaluating any outer key, and null keys never match.
                body = $"internal static global::System.Collections.Generic.IEnumerable<R> {n}<O,I,K,R>(global::System.Collections.Generic.IEnumerable<O> outer, global::System.Collections.Generic.IEnumerable<I> inner, global::System.Func<O,K> ok, global::System.Func<I,K> ik, global::System.Func<O,I,R> rs) {{ global::System.ArgumentNullException.ThrowIfNull(outer, \"outer\"); global::System.ArgumentNullException.ThrowIfNull(inner, \"inner\"); global::System.ArgumentNullException.ThrowIfNull(ok, \"outerKeySelector\"); global::System.ArgumentNullException.ThrowIfNull(ik, \"innerKeySelector\"); global::System.ArgumentNullException.ThrowIfNull(rs, \"resultSelector\"); return Iterator(); global::System.Collections.Generic.IEnumerable<R> Iterator() {{ using var e = outer.GetEnumerator(); if (!e.MoveNext()) yield break; var lookup = new global::System.Collections.Generic.Dictionary<K, global::System.Collections.Generic.List<I>>(); foreach (var i in inner) {{ var k = ik(i); if (k is null) continue; if (!lookup.TryGetValue(k, out var bucket)) {{ bucket = new global::System.Collections.Generic.List<I>(); lookup.Add(k, bucket); }} bucket.Add(i); }} if (lookup.Count == 0) yield break; do {{ var o = e.Current; var k = ok(o); if (k is not null && lookup.TryGetValue(k, out var matches)) foreach (var m in matches) yield return rs(o, m); }} while (e.MoveNext()); }} }}";
            }
            else return false;
            expression = $"global::LinqLiteGenerated.{n}{generic}({expression}{(args.Count == 0 ? "" : ", " + string.Join(", ", rewrittenArgs.Select(a => a.ToString())))})";
            parts.Add(body);
        }
        replacement = SyntaxFactory.ParseExpression(expression);
        helper = string.Join("\n", parts);
        reason = "deferred iterator pipeline";
        return true;
    }
}
