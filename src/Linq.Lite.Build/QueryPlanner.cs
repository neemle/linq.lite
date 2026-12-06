using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class QueryPlanner
{
    private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat;
    internal static bool IsLinq(ISymbol? symbol) => symbol is IMethodSymbol m &&
        (m.ContainingType.ToDisplayString() == "System.Linq.Enumerable" || m.ContainingType.ToDisplayString() == "System.Linq.Queryable");
    private static bool UsableType(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array) return UsableType(array.ElementType);
        if (type is ITypeParameterSymbol || type.IsAnonymousType || type.IsRefLikeType || type.TypeKind is TypeKind.Dynamic or TypeKind.Error) return false;
        if (type is not INamedTypeSymbol named) return false;
        for (var parent = named; parent != null; parent = parent.ContainingType)
            if (parent.DeclaredAccessibility is Accessibility.Private or Accessibility.Protected or Accessibility.ProtectedAndInternal) return false;
        return named.TypeArguments.All(UsableType);
    }
    private sealed record Step(IMethodSymbol Method, InvocationExpressionSyntax Node, ITypeSymbol Input, ITypeSymbol Output);
    internal static bool TryRewrite(InvocationExpressionSyntax root, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = "unsupported query shape or overload";
        foreach (var lambda in root.Ancestors().OfType<LambdaExpressionSyntax>())
            if (model.GetTypeInfo(lambda).ConvertedType is INamedTypeSymbol type && type.OriginalDefinition.ToDisplayString() == "System.Linq.Expressions.Expression<TDelegate>")
            { reason = "query occurs in an expression tree"; return false; }
        var steps = new List<Step>();
        ExpressionSyntax cursor = root;
        while (cursor is InvocationExpressionSyntax call && model.GetSymbolInfo(call).Symbol is IMethodSymbol method && IsLinq(method))
        {
            if (method.ContainingType.ToDisplayString() != "System.Linq.Enumerable" || call.Expression is not MemberAccessExpressionSyntax member || method.ReducedFrom == null) return false;
            var input = method.TypeArguments.Length != 0 ? method.TypeArguments[0] : ((INamedTypeSymbol)method.ReducedFrom.Parameters[0].Type).TypeArguments[0];
            var output = method.Name == "Select" && method.TypeArguments.Length == 2 ? method.TypeArguments[1] : input;
            steps.Add(new Step(method, call, input, output));
            cursor = member.Expression;
        }
        steps.Reverse();
        if (steps.Count == 0) return false;
        var sourceType = model.GetTypeInfo(cursor).Type;
        if (sourceType == null || !UsableType(sourceType)) return false;
        if (root.Ancestors().Any(a => a is CheckedExpressionSyntax || a is CheckedStatementSyntax)) { reason = "checked context is not yet supported"; return false; }
        var terminal = steps[^1].Method.Name;
        var terminals = new[] { "Any", "All", "Count", "First", "FirstOrDefault", "Single", "Contains", "ToArray", "ToList", "Sum", "Min", "Max", "Average" };
        if (!terminals.Contains(terminal)) { reason = "deferred or unsupported terminal"; return false; }
        if (terminal is "Any" or "Count" && steps[^1].Node.ArgumentList.Arguments.Count == 0 && steps.Any(s => s.Method.Name == "Select"))
        {
            reason = "BCL may skip selector evaluation for this terminal";
            return false;
        }
        var bufferCount = 0;
        if (steps[0].Method.Name == "Reverse") bufferCount = 1;
        else if (steps[0].Method.Name is "OrderBy" or "OrderByDescending")
        {
            bufferCount = 1;
            while (bufferCount < steps.Count && steps[bufferCount].Method.Name is "ThenBy" or "ThenByDescending") bufferCount++;
        }
        if (bufferCount != 0 && terminal is not ("ToArray" or "ToList")) return false;
        if (steps.Skip(bufferCount).Take(steps.Count - bufferCount - 1).Any(s => !new[] { "Where", "Select", "Skip", "Take", "Distinct" }.Contains(s.Method.Name))) return false;
        var parameters = new List<string> { $"{sourceType.ToDisplayString(TypeFormat)} __source" };
        var arguments = new List<string> { cursor.ToString() };
        var init = new StringBuilder("global::System.ArgumentNullException.ThrowIfNull(__source, \"source\");\n");
        var operations = new StringBuilder();
        var current = "__item";
        var takeCount = 0;
        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            var name = step.Method.Name;
            if (!UsableType(step.Input) || !UsableType(step.Output) || !UsableType(step.Method.ReturnType)) return false;
            var args = step.Node.ArgumentList.Arguments;
            if (args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
            if (name is "Where" or "Select" or "All" or "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending" || (name is "Any" or "Count" or "First" or "FirstOrDefault" or "Single" or "Sum" or "Min" or "Max" or "Average") && args.Count == 1)
            {
                if (args.Count != 1 || args[0].Expression is not LambdaExpressionSyntax || step.Method.Parameters.Length != 1 || step.Method.Parameters[0].Type is not INamedTypeSymbol delegateType || delegateType.DelegateInvokeMethod?.Parameters.Length != 1) return false;
                if (i < bufferCount && name != "Reverse" && (step.Method.TypeArguments.Length != 2 || step.Method.TypeArguments[1].SpecialType is not (SpecialType.System_Int32 or SpecialType.System_String))) return false;
            }
            else if (name is "Skip" or "Take") { if (args.Count != 1 || step.Method.Parameters[0].Type.SpecialType != SpecialType.System_Int32) return false; }
            else if (name == "Contains") { if (args.Count != 1) return false; }
            else if (args.Count != 0) return false;
            for (var a = 0; a < args.Count; a++)
            {
                var p = step.Method.Parameters[a];
                if (!UsableType(p.Type)) return false;
                // Non-lambda argument expressions can change the timing of source validation.
                if (args[a].Expression is not LambdaExpressionSyntax && args[a].Expression is not LiteralExpressionSyntax && args[a].Expression is not IdentifierNameSyntax) return false;
                if (args[a].Expression is IdentifierNameSyntax identifier && model.GetSymbolInfo(identifier).Symbol is not (ILocalSymbol or IParameterSymbol)) return false;
                parameters.Add($"{p.Type.ToDisplayString(TypeFormat)} __arg{i}_{a}");
                arguments.Add(args[a].Expression.ToString());
            }
            if (name == "Distinct") init.AppendLine($"var __set{i} = new global::System.Collections.Generic.HashSet<{step.Input.ToDisplayString(TypeFormat)}>();");
            if (name is "Skip" or "Take") init.AppendLine($"int __remaining{i} = __arg{i}_0;");
            if (name == "Take") { init.AppendLine($"if (__remaining{i} <= 0) goto __done;"); takeCount++; }
            if (i == steps.Count - 1) break;
            switch (name)
            {
                case "Where": operations.AppendLine($"if (!__arg{i}_0({current})) goto __next;"); break;
                case "Select": operations.AppendLine($"var __value{i} = __arg{i}_0({current});"); current = $"__value{i}"; break;
                case "Distinct": operations.AppendLine($"if (!__set{i}.Add({current})) goto __next;"); break;
                case "Skip": operations.AppendLine($"if (__remaining{i} > 0) {{ __remaining{i}--; goto __next; }}"); break;
                case "Take": operations.AppendLine($"__remaining{i}--;"); break;
            }
        }
        var last = steps[^1];
        if (terminal is "Sum" or "Min" or "Max" or "Average")
        {
            var numericType = last.Node.ArgumentList.Arguments.Count == 0 ? last.Input : ((INamedTypeSymbol)last.Method.Parameters[0].Type).DelegateInvokeMethod!.ReturnType;
            if (numericType.SpecialType != SpecialType.System_Int32) return false;
        }
        var resultType = last.Method.ReturnType.ToDisplayString(TypeFormat);
        var elementType = last.Input.ToDisplayString(TypeFormat);
        var body = new StringBuilder();
        if (terminal is "ToArray" or "ToList") body.AppendLine($"var __result = new global::System.Collections.Generic.List<{elementType}>();");
        else if (terminal is "Count" or "Sum") body.AppendLine("int __result = 0;");
        else if (terminal is "Min" or "Max") body.AppendLine("int __result = 0; bool __found = false;");
        else if (terminal == "Average") body.AppendLine("long __result = 0; long __count = 0;");
        else if (terminal == "Single") body.AppendLine($"bool __found = false; {elementType} __result = default!;");
        body.Append(init);
        if (steps.Count == 1 && last.Node.ArgumentList.Arguments.Count == 0 && terminal is "Any" or "Count")
        {
            body.AppendLine($"if ((object)__source is global::System.Collections.Generic.ICollection<{elementType}> __genericCollection) return { (terminal == "Any" ? "__genericCollection.Count != 0" : "__genericCollection.Count") }; ");
            body.AppendLine($"if ((object)__source is global::System.Collections.ICollection __collection) return { (terminal == "Any" ? "__collection.Count != 0" : "__collection.Count") }; ");
        }
        if (steps.Count == 1 && terminal == "Contains") body.AppendLine($"if ((object)__source is global::System.Collections.Generic.ICollection<{elementType}> __containsCollection) return __containsCollection.Contains(__arg0_0);");
        if (steps.Count == 1 && last.Node.ArgumentList.Arguments.Count == 0 && terminal is "First" or "FirstOrDefault" or "Single")
        {
            body.AppendLine($"if ((object)__source is global::System.Collections.Generic.IList<{elementType}> __list) {{");
            if (terminal == "FirstOrDefault") body.AppendLine("if (__list.Count == 0) return default!; return __list[0]; }");
            else if (terminal == "First") body.AppendLine("if (__list.Count == 0) throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); return __list[0]; }");
            else body.AppendLine("int __listCount = __list.Count; if (__listCount == 0) throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); if (__listCount != 1) throw new global::System.InvalidOperationException(\"Sequence contains more than one element\"); return __list[0]; }");
        }
        if (bufferCount != 0)
        {
            var inputType = steps[0].Input.ToDisplayString(TypeFormat);
            body.AppendLine($"{inputType}[] __buffer;");
            body.AppendLine($"if ((object)__source is global::System.Collections.Generic.ICollection<{inputType}> __bufferCollection) {{ __buffer = new {inputType}[__bufferCollection.Count]; if (__buffer.Length != 0) __bufferCollection.CopyTo(__buffer, 0); }}");
            body.AppendLine($"else {{ var __items = new global::System.Collections.Generic.List<{inputType}>(); foreach (var __value in __source) __items.Add(__value); __buffer = __items.ToArray(); }}");
            if (steps[0].Method.Name == "Reverse") body.AppendLine("global::System.Array.Reverse(__buffer);");
            else
            {
                for (var j = 0; j < bufferCount; j++)
                {
                    var keyType = steps[j].Method.TypeArguments[1].ToDisplayString(TypeFormat);
                    body.AppendLine($"var __keys{j} = new {keyType}[__buffer.Length]; for (int __i = 0; __i < __buffer.Length; __i++) __keys{j}[__i] = __arg{j}_0(__buffer[__i]);");
                }
                body.AppendLine("var __indexes = new int[__buffer.Length]; for (int __i = 0; __i < __indexes.Length; __i++) __indexes[__i] = __i;");
                body.AppendLine("global::System.Array.Sort(__indexes, (int __a, int __b) => {");
                for (var j = 0; j < bufferCount; j++)
                {
                    var keyType = steps[j].Method.TypeArguments[1].ToDisplayString(TypeFormat);
                    var descending = steps[j].Method.Name.EndsWith("Descending", StringComparison.Ordinal);
                    body.AppendLine($"int __cmp{j} = global::System.Collections.Generic.Comparer<{keyType}>.Default.Compare(__keys{j}[{(descending ? "__b" : "__a")}], __keys{j}[{(descending ? "__a" : "__b")}]); if (__cmp{j} != 0) return __cmp{j};");
                }
                body.AppendLine("return __a.CompareTo(__b); });");
                body.AppendLine($"var __sorted = new {inputType}[__buffer.Length]; for (int __i = 0; __i < __indexes.Length; __i++) __sorted[__i] = __buffer[__indexes[__i]]; __buffer = __sorted;");
            }
        }
        body.AppendLine($"foreach (var __item in {(bufferCount == 0 ? "__source" : "__buffer")}) {{");
        body.Append(operations);
        var ix = steps.Count - 1;
        if (last.Node.ArgumentList.Arguments.Count == 1 && terminal is "Any" or "Count" or "First" or "FirstOrDefault" or "Single") body.AppendLine($"if (!__arg{ix}_0({current})) goto __next;");
        if (last.Node.ArgumentList.Arguments.Count == 1 && terminal is "Sum" or "Min" or "Max" or "Average") { body.AppendLine($"var __numeric = __arg{ix}_0({current});"); current = "__numeric"; }
        switch (terminal)
        {
            case "Any": body.AppendLine("return true;"); break;
            case "All": body.AppendLine($"if (!__arg{ix}_0({current})) return false;"); break;
            case "Count": body.AppendLine("checked { __result++; }"); break;
            case "Sum": body.AppendLine($"checked {{ __result += {current}; }}"); break;
            case "Average": body.AppendLine($"checked {{ __result += {current}; __count++; }}"); break;
            case "Min": body.AppendLine($"if (!__found || {current} < __result) __result = {current}; __found = true;"); break;
            case "Max": body.AppendLine($"if (!__found || {current} > __result) __result = {current}; __found = true;"); break;
            case "First": case "FirstOrDefault": body.AppendLine($"return {current};"); break;
            case "Single": body.AppendLine($"if (__found) throw new global::System.InvalidOperationException(\"{(last.Node.ArgumentList.Arguments.Count == 1 ? "Sequence contains more than one matching element" : "Sequence contains more than one element")}\"); __found = true; __result = {current};"); break;
            case "Contains": body.AppendLine($"if (global::System.Collections.Generic.EqualityComparer<{elementType}>.Default.Equals({current}, __arg{ix}_0)) return true;"); break;
            case "ToArray": case "ToList": body.AppendLine($"__result.Add({current});"); break;
        }
        body.AppendLine("__next:;");
        for (var j = 0; j < steps.Count - 1; j++) if (steps[j].Method.Name == "Take") body.AppendLine($"if (__remaining{j} <= 0) break;");
        body.AppendLine("}");
        if (takeCount != 0) body.AppendLine("__done:;");
        switch (terminal)
        {
            case "Any": case "Contains": body.AppendLine("return false;"); break;
            case "All": body.AppendLine("return true;"); break;
            case "First": body.AppendLine($"throw new global::System.InvalidOperationException(\"{(last.Node.ArgumentList.Arguments.Count == 1 ? "Sequence contains no matching element" : "Sequence contains no elements")}\");"); break;
            case "FirstOrDefault": body.AppendLine("return default!;"); break;
            case "Single": body.AppendLine($"if (!__found) throw new global::System.InvalidOperationException(\"{(last.Node.ArgumentList.Arguments.Count == 1 ? "Sequence contains no matching element" : "Sequence contains no elements")}\"); return __result;"); break;
            case "ToArray": body.AppendLine("return __result.ToArray();"); break;
            case "Min": case "Max": body.AppendLine("if (!__found) throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); return __result;"); break;
            case "Average": body.AppendLine("if (__count == 0) throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); return (double)__result / __count;"); break;
            default: body.AppendLine("return __result;"); break;
        }
        helper = $"internal static {resultType} Query{id}({string.Join(", ", parameters)}) {{\n{body}\n}}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = bufferCount == 0 ? "fused streaming loop" : "buffered ordering or reversal followed by a loop";
        return true;
    }
}
