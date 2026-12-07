using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0, System.Linq CountBy.cs and AggregateBy.cs (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md), the way GeneratedSupport ports Lookup.
// CountBy and AggregateBy (LINQ-97, batch 29) as a deferred producer: the call is replaced by a call of a generated method that returns the same IEnumerable<KeyValuePair<TKey, T>> and reproduces the BCL
// iterator step for step (System.Linq 10.0.0, CountBy.cs and AggregateBy.cs): the arguments are checked when the method is called (source, keySelector, seedSelector, func, in that order); an empty array
// is returned as an empty array; nothing else runs until the first MoveNext of the result, which takes the source enumerator, asks for one element (an empty source ends the sequence there), reads the rest into a
// Dictionary (the key selector, then GetValueRefOrAddDefault, then the checked increment or the accumulator; the seed selector only for a new key) while the source enumerator stays open, and then yields the
// dictionary's entries in its own order; the source enumerator is disposed when the result enumeration ends or is disposed. Each enumeration of the result starts over. What changes is that the lambdas of the
// call are inlined into the method (LambdaInliner) and no delegate invocation is left per element. The rest of the chain is planned as an ordinary chain over this call (QueryPlanner.TryRewrite).
// Shapes that are not matched keep the BCL with a designed reason: a source or an argument that is itself a query, a generic method or an anonymous type, a checked or expression-tree context, named or ref arguments.
internal static class KeyedProducerPlanner
{
    private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat;

    internal static bool IsProducer(IMethodSymbol method) => method.Name is "CountBy" or "AggregateBy" && QueryPlanner.IsLinq(method) && method.ContainingType.ToDisplayString() == "System.Linq.Enumerable";

    private static bool Generic(ITypeSymbol type) => type.IsAnonymousType || type is ITypeParameterSymbol || type is IArrayTypeSymbol array && Generic(array.ElementType) || type is INamedTypeSymbol named && (named.TypeArguments.Any(Generic) || named.ContainingType != null && Generic(named.ContainingType));

    internal static bool TryRewrite(InvocationExpressionSyntax call, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        if (model.GetSymbolInfo(call).Symbol is not IMethodSymbol method || !IsProducer(method)) { reason = "unsupported query shape or overload"; return false; }
        var name = method.Name;
        string Declined(string why) => $"{name} is compiled over a source and arguments that are not queries themselves, in a method without type parameters, outside a checked context and an expression tree: {why} (BCL fallback)";
        var reduced = method.ReducedFrom != null;
        ExpressionSyntax receiver;
        List<ArgumentSyntax> args;
        if (reduced)
        {
            if (call.Expression is not MemberAccessExpressionSyntax access) { reason = Declined("the call is not a plain member access"); return false; }
            receiver = access.Expression;
            args = call.ArgumentList.Arguments.ToList();
        }
        else
        {
            if (call.ArgumentList.Arguments.Count == 0) { reason = Declined("the call has no source"); return false; }
            receiver = call.ArgumentList.Arguments[0].Expression;
            args = call.ArgumentList.Arguments.Skip(1).ToList();
        }
        var parameters = reduced ? method.Parameters.ToArray() : method.Parameters.Skip(1).ToArray();
        if (args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0) || args.Count > parameters.Length) { reason = Declined("an argument is named or passed by reference"); return false; }
        foreach (var lambda in call.Ancestors().OfType<LambdaExpressionSyntax>())
            if (model.GetTypeInfo(lambda).ConvertedType is INamedTypeSymbol type && type.OriginalDefinition.ToDisplayString() == "System.Linq.Expressions.Expression<TDelegate>") { reason = "query occurs in an expression tree"; return false; }
        if (call.Ancestors().Any(a => a is CheckedExpressionSyntax || a is CheckedStatementSyntax)) { reason = "checked context is not yet supported"; return false; }
        if (method.TypeArguments.Any(Generic) || Generic(method.ReturnType) || !method.TypeArguments.All(t => QueryPlanner.UsableType(t))) { reason = Declined("a type of the call is a type parameter, an anonymous type or not accessible"); return false; }
        bool Query(SyntaxNode node) => node.DescendantNodesAndSelf().Any(n => n is QueryExpressionSyntax || n is InvocationExpressionSyntax invocation && QueryPlanner.IsFrameworkLinq(model.GetSymbolInfo(invocation).Symbol));
        if (Query(receiver) || args.Any(a => a.Expression is not LambdaExpressionSyntax && Query(a.Expression))) { reason = Declined("the source or an argument is itself a query"); return false; }
        if (name == "CountBy" ? parameters.Length is < 1 or > 2 : parameters.Length is < 3 or > 4) { reason = Declined("the overload is not one of the framework's"); return false; }

        string TypeName(ITypeSymbol type) => type.ToDisplayString(TypeFormat);
        var source = TypeName(method.TypeArguments[0]);
        var key = TypeName(method.TypeArguments[1]);
        var accumulate = name == "CountBy" ? "int" : TypeName(method.TypeArguments[2]);
        var pair = $"global::System.Collections.Generic.KeyValuePair<{key}, {accumulate}>";
        var seedSelector = name == "AggregateBy" && parameters[1].Name == "seedSelector";
        // The positions of the delegates in the BCL's order of validation, and of the seed and the comparer.
        var delegates = name == "CountBy" ? new[] { (0, "keySelector") } : seedSelector ? [(0, "keySelector"), (1, "seedSelector"), (2, "func")] : [(0, "keySelector"), (2, "func")];
        var comparerAt = name == "CountBy" ? 1 : 3;
        var inliner = new LambdaInliner(model, TypeName);
        // Everything the three generated methods share, as explicit parameters (no closure: an iterator that captured variables would allocate one more object than the BCL's iterator).
        var common = new List<string>();
        var arguments = new List<string> { receiver.ToString() };
        var checks = new StringBuilder();
        var inlinedCaptures = 0;
        var captureParameters = new List<string>();
        var captureArguments = new List<string>();
        var inlined = new HashSet<int>();
        for (var a = 0; a < args.Count; a++)
        {
            var parameter = parameters[a];
            var isDelegate = delegates.Any(d => d.Item1 == a);
            if (isDelegate && args[a].Expression is LambdaExpressionSyntax lambdaArgument)
            {
                QueryPlanner.CountLambdaArgument();
                if (QueryPlanner.InlineLambdas && parameter.Type is INamedTypeSymbol { DelegateInvokeMethod: { } invoke } && inliner.TryInline(lambdaArgument, invoke, $"__arg0_{a}") != null)
                {
                    QueryPlanner.CountLambdaInlined();
                    inlined.Add(a);
                    for (; inlinedCaptures < inliner.CapturedParameters.Count; inlinedCaptures++) { captureParameters.Add(inliner.CapturedParameters[inlinedCaptures].Parameter); captureArguments.Add(inliner.CapturedParameters[inlinedCaptures].Argument); }
                    continue;
                }
            }
            common.Add($"{TypeName(parameter.Type)} __arg0_{a}");
            arguments.Add(args[a].Expression.ToString());
        }
        // The BCL checks its arguments in this order when the method is called; an inlined lambda is never null.
        checks.Append("global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); ");
        foreach (var (index, parameterName) in delegates)
            if (!inlined.Contains(index)) checks.Append($"global::System.ArgumentNullException.ThrowIfNull(__arg0_{index}, \"{parameterName}\"); ");
        common.AddRange(captureParameters);
        arguments.AddRange(captureArguments);
        var comparer = args.Count > comparerAt ? $"__arg0_{comparerAt}" : $"(global::System.Collections.Generic.IEqualityComparer<{key}>)null";
        var build = name == "CountBy"
            ? $"var __value = __enumerator.Current; {key} __key = __arg0_0(__value); ref int __count = ref global::System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(__dictionary, __key, out _); checked {{ __count++; }}"
            : $"var __value = __enumerator.Current; {key} __key = __arg0_0(__value); ref {accumulate} __accumulator = ref global::System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(__dictionary, __key, out bool __exists); __accumulator = __arg0_2(__exists ? __accumulator : {(seedSelector ? "__arg0_1(__key)" : "__arg0_1")}, __value);";
        // Three methods: the one the call is replaced with (the BCL's eager part), the iterator (the BCL's iterator method) and the fill (the BCL's BuildCountDictionary / PopulateDictionary: a ref local cannot live in an
        // iterator, and the inlined lambdas are local functions of this method only).
        var names = string.Concat(common.Select(c => ", " + c[(c.LastIndexOf(' ') + 1)..]));
        var declarations = string.Concat(common.Select(c => ", " + c));
        var wrapper = $"internal static global::System.Collections.Generic.IEnumerable<{pair}> Query{id}(global::System.Collections.Generic.IEnumerable<{source}> __source{declarations}) {{ {checks}" +
            $"if (__source is {source}[] __array && __array.Length == 0) return global::System.Array.Empty<{pair}>(); return Query{id}Iterate(__source{names}); }}";
        var iterate = $"private static global::System.Collections.Generic.IEnumerable<{pair}> Query{id}Iterate(global::System.Collections.Generic.IEnumerable<{source}> __source{declarations}) {{ " +
            $"using var __enumerator = __source.GetEnumerator(); if (!__enumerator.MoveNext()) yield break; foreach (var __pair in Query{id}Fill(__enumerator{names})) yield return __pair; }}";
        var fill = $"private static global::System.Collections.Generic.Dictionary<{key}, {accumulate}> Query{id}Fill(global::System.Collections.Generic.IEnumerator<{source}> __enumerator{declarations}) {{ " +
            $"var __dictionary = new global::System.Collections.Generic.Dictionary<{key}, {accumulate}>({comparer}); do {{ {build} }} while (__enumerator.MoveNext()); return __dictionary; }}";
        helper = wrapper + "\n" + iterate + "\n" + inliner.InsertInto(fill, id);
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = $"{name} as a deferred producer that reproduces the BCL iterator";
        return true;
    }
}
