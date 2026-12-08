using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq Concat.cs and Concat.SpeedOpt.cs (Concat2Iterator, ConcatIterator.ToList), with First.cs, Last.cs, ElementAt.cs, Count.cs, AnyAll.cs, Contains.cs and ToCollection.cs
// (ICollectionToArray, ToList); MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// A single Concat of two arrays or List<T>s directly before a terminal. Concat returns the other operand itself when one is an empty array (the terminal then runs on that operand, as the BCL runs it); anything else is
// Concat2Iterator, which answers from the operands as collections: GetCount is the sum of their counts (checked), ToArray copies both with CopyTo into one array, ToList is a List of that capacity with both AddRanged,
// TryGetFirst asks the first and then the second operand, TryGetLast the second and then the first, TryGetElementAt walks the operands by their counts, Contains asks the first and then the second.
internal static partial class QueryPlanner
{
    // The terminal on a collection that is an operand returned as it is (the BCL runs the terminal on that array or list).
    private static string PlainCollectionTerminal(string terminal, bool longCount, string element, string c, string l, string x, string argument, string notFound)
    {
        return terminal switch
        {
            "Count" when longCount => $"long __count = 0; foreach (var __x in (global::System.Collections.Generic.IEnumerable<{element}>){x}) {{ checked {{ __count++; }} }} return __count;",
            "Count" => $"return {c}.Count;",
            "Any" => $"return {c}.Count != 0;",
            "First" => $"if ({l}.Count > 0) return {l}[0]; throw new global::System.InvalidOperationException(\"Sequence contains no elements\");",
            "FirstOrDefault" => $"if ({l}.Count > 0) return {l}[0]; return default!;",
            "Last" => $"int __n = {l}.Count; if (__n > 0) return {l}[__n - 1]; throw new global::System.InvalidOperationException(\"Sequence contains no elements\");",
            "LastOrDefault" => $"int __n = {l}.Count; if (__n > 0) return {l}[__n - 1]; return default!;",
            "ElementAt" => $"return {l}[{argument}];",
            "ElementAtOrDefault" => $"if ((uint){argument} < (uint){l}.Count) return {l}[{argument}]; return default!;",
            "Contains" => $"return {c}.Contains({argument});",
            "ToArray" => $"int __count = {c}.Count; if (__count != 0) {{ var __copy = new {element}[__count]; {c}.CopyTo(__copy, 0); return __copy; }} return global::System.Array.Empty<{element}>();",
            _ => $"return new global::System.Collections.Generic.List<{element}>({x});",
        };
    }

    private static bool TryRewriteConcatTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, ITypeSymbol sourceType, SemanticModel model, int id, bool longCount, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        var terminalStep = steps[^1];
        var terminal = longCount ? "Count" : terminalStep.Method.Name;
        if (steps.Count != 2 || steps[0].Method.Name != "Concat" || !AppendTerminalNames.Contains(terminal) || !(sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType))) return false;
        var concat = steps[0];
        if (concat.Args.Count != 1 || concat.Args[0].NameColon != null || concat.Parameters.Length != 1) return false;
        var secondType = model.GetTypeInfo(concat.Args[0].Expression).Type;
        if (secondType == null || !(secondType is IArrayTypeSymbol { Rank: 1 } || IsListType(secondType)) || !PlainType(secondType) || !PlainType(sourceType) || !PlainType(concat.Input)) return false;
        string TypeName(ITypeSymbol type) => type.ToDisplayString(TypeFormat);
        ITypeSymbol? ElementOf(ITypeSymbol type)
        {
            if (type is IArrayTypeSymbol array) return array.ElementType;
            for (var current = type as INamedTypeSymbol; current != null; current = current.BaseType)
                if (current.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>") return current.TypeArguments[0];
            return null;
        }
        if (!SymbolEqualityComparer.Default.Equals(ElementOf(sourceType), concat.Input) || !SymbolEqualityComparer.Default.Equals(ElementOf(secondType), concat.Input)) return false;
        var indexed = terminal is "ElementAt" or "ElementAtOrDefault";
        var valued = terminal == "Contains";
        if (terminalStep.Args.Count != (indexed || valued ? 1 : 0) || terminalStep.Args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
        if (indexed && (terminalStep.Parameters.Length != 1 || terminalStep.Parameters[0].Type.SpecialType != SpecialType.System_Int32)) return false;
        var element = TypeName(concat.Input);
        var parameters = new List<string> { $"{TypeName(sourceType)} __source", $"{TypeName(secondType)} __second" };
        var arguments = new List<string> { SourceText(cursor), concat.Args[0].Expression.ToString() };
        if (indexed || valued) { parameters.Add($"{TypeName(terminalStep.Parameters[0].Type)} __arg1_0"); arguments.Add(terminalStep.Args[0].Expression.ToString()); }
        var argument = "__arg1_0";
        var notFound = terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : "return default!;";
        var comparerNotFound = notFound;
        string returnType = terminal switch
        {
            "Count" when longCount => "long",
            "Count" => "int",
            "Any" or "Contains" => "bool",
            "ToArray" => element + "[]",
            "ToList" => $"global::System.Collections.Generic.List<{element}>",
            _ => element,
        };
        string concatCode = terminal switch
        {
            "Count" when longCount => string.Empty,
            "Count" => "return checked(__f.Count + __s.Count);",
            "Any" => "return checked(__f.Count + __s.Count) != 0;",
            "First" or "FirstOrDefault" => $"if (__fl.Count > 0) return __fl[0]; if (__sl.Count > 0) return __sl[0]; {(terminal == "First" ? "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");" : "return default!;")}",
            "Last" or "LastOrDefault" => $"int __n = __sl.Count; if (__n > 0) return __sl[__n - 1]; __n = __fl.Count; if (__n > 0) return __fl[__n - 1]; {(terminal == "Last" ? "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");" : "return default!;")}",
            "ElementAt" or "ElementAtOrDefault" => $"int __i = {argument}; if (__i >= 0) {{ int __c = __f.Count; if (__i < __c) return __fl[__i]; __i -= __c; __c = __s.Count; if (__i < __c) return __sl[__i]; }} {notFound}",
            "Contains" => $"return __f.Contains({argument}) || __s.Contains({argument});",
            "ToArray" => $"int __fc = __f.Count; var __result = new {element}[checked(__fc + __s.Count)]; __f.CopyTo(__result, 0); __s.CopyTo(__result, __fc); return __result;",
            _ => $"int __count = checked(__f.Count + __s.Count); var __result = new global::System.Collections.Generic.List<{element}>(__count); __result.AddRange(__source); __result.AddRange(__second); return __result;",
        };
        var body = new StringBuilder("global::System.ArgumentNullException.ThrowIfNull(__source, \"first\");\nglobal::System.ArgumentNullException.ThrowIfNull(__second, \"second\");\n");
        if (terminal == "Count" && longCount)
            body.Append($"long __count = 0; foreach (var __x in (global::System.Collections.Generic.IEnumerable<{element}>)__source) {{ checked {{ __count++; }} }} foreach (var __x in (global::System.Collections.Generic.IEnumerable<{element}>)__second) {{ checked {{ __count++; }} }} return __count;");
        else
        {
            body.AppendLine($"global::System.Collections.Generic.ICollection<{element}> __f = __source;");
            body.AppendLine($"global::System.Collections.Generic.IList<{element}> __fl = __source;");
            body.AppendLine($"global::System.Collections.Generic.ICollection<{element}> __s = __second;");
            body.AppendLine($"global::System.Collections.Generic.IList<{element}> __sl = __second;");
            // IsEmptyArray(first) returns the second operand itself, IsEmptyArray(second) returns the first.
            if (sourceType is IArrayTypeSymbol) body.AppendLine($"if (__source.Length == 0) {{ {PlainCollectionTerminal(terminal, longCount, element, "__s", "__sl", "__second", argument, notFound)} }}");
            if (secondType is IArrayTypeSymbol) body.AppendLine($"if (__second.Length == 0) {{ {PlainCollectionTerminal(terminal, longCount, element, "__f", "__fl", "__source", argument, notFound)} }}");
            body.Append("{ ").Append(concatCode).Append(" }");
        }
        helper = $"internal static {returnType} Query{id}({string.Join(", ", parameters)})\n{{\n{body}\n}}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = "Concat of two collections answered as Concat2Iterator does (the other operand itself when one is an empty array)";
        return true;
    }
}
