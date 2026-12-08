using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq DefaultIfEmpty.cs and DefaultIfEmpty.SpeedOpt.cs (DefaultIfEmptyIterator), with First.cs, Last.cs, ElementAt.cs, Count.cs, AnyAll.cs, Contains.cs and ToCollection.cs
// (ICollectionToArray, ToList); MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// DefaultIfEmpty directly before a terminal, over an array or a List<T>. DefaultIfEmpty returns a non-empty array itself (the terminal then runs on the array, as the BCL runs it), anything else is DefaultIfEmptyIterator
// over the source: GetCount is the Count of the source (1 for an empty one), ToArray and ToList take the array or list of the source and add the default to an empty one, TryGetFirst, TryGetLast and TryGetElementAt ask
// the source as an IList and fall back to the default (for index 0), Contains tests the source's own Contains when it has elements and the default when it has none.
internal static partial class QueryPlanner
{
    private static bool TryRewriteDefaultTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, ITypeSymbol sourceType, SemanticModel model, int id, bool longCount, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        var terminalStep = steps[^1];
        var terminal = longCount ? "Count" : terminalStep.Method.Name;
        if (steps.Count != 2 || steps[0].Method.Name != "DefaultIfEmpty" || !AppendTerminalNames.Contains(terminal) || !(sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType) || IsUserSealedListCollection(sourceType) || IsUserSealedCollection(sourceType) && terminal is "Count" or "Any" or "Contains" or "ToArray" or "ToList")) return false;
        var defaultStep = steps[0];
        if (defaultStep.Args.Count > 1 || defaultStep.Args.Any(a => a.NameColon != null) || defaultStep.Parameters.Length != defaultStep.Args.Count) return false;
        var indexed = terminal is "ElementAt" or "ElementAtOrDefault";
        var valued = terminal == "Contains";
        if (terminalStep.Args.Count != (indexed || valued ? 1 : 0) || terminalStep.Args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
        if (indexed && (terminalStep.Parameters.Length != 1 || terminalStep.Parameters[0].Type.SpecialType != SpecialType.System_Int32)) return false;
        if (!PlainType(sourceType) || !PlainType(steps[0].Input)) return false;
        string TypeName(ITypeSymbol type) => type.ToDisplayString(TypeFormat);
        var element = TypeName(steps[0].Input);
        var parameters = new List<string> { $"{TypeName(sourceType)} __source" };
        var arguments = new List<string> { SourceText(cursor) };
        if (defaultStep.Args.Count == 1) { parameters.Add($"{TypeName(defaultStep.Parameters[0].Type)} __arg0_0"); arguments.Add(defaultStep.Args[0].Expression.ToString()); }
        if (indexed || valued) { parameters.Add($"{TypeName(terminalStep.Parameters[0].Type)} __arg1_0"); arguments.Add(terminalStep.Args[0].Expression.ToString()); }
        var d = defaultStep.Args.Count == 1 ? "__arg0_0" : "default!";
        var argument = "__arg1_0";
        var notFound = terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : "return default!;";
        var comparer = $"global::System.Collections.Generic.EqualityComparer<{element}>.Default";
        string returnType; string itself; string iterator;
        switch (terminal)
        {
            case "Count" when longCount:
                returnType = "long";
                itself = iterator = "long __count = 0; foreach (var __x in (global::System.Collections.Generic.IEnumerable<" + element + ">)__source) { checked { __count++; } } ";
                itself += "return __count;"; iterator += "if (__count == 0) __count = 1; return __count;";
                break;
            case "Count":
                returnType = "int";
                itself = "return __c.Count;";
                iterator = "int __count = __c.Count; return __count == 0 ? 1 : __count;";
                break;
            case "Any":
                returnType = "bool";
                itself = "return __c.Count != 0;";
                iterator = "int __count = __c.Count; return (__count == 0 ? 1 : __count) != 0;";
                break;
            case "First" or "FirstOrDefault":
                returnType = element;
                itself = "if (__list.Count > 0) return __list[0]; " + (terminal == "First" ? "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");" : "return default!;");
                iterator = $"if (__list.Count > 0) return __list[0]; return {d};";
                break;
            case "Last" or "LastOrDefault":
                returnType = element;
                itself = "int __n = __list.Count; if (__n > 0) return __list[__n - 1]; " + (terminal == "Last" ? "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");" : "return default!;");
                iterator = $"int __n = __list.Count; if (__n > 0) return __list[__n - 1]; return {d};";
                break;
            case "ElementAt":
                returnType = element;
                itself = $"return __list[{argument}];";
                iterator = $"if ((uint){argument} < (uint)__list.Count) return __list[{argument}]; if ({argument} == 0) return {d}; {notFound}";
                break;
            case "ElementAtOrDefault":
                returnType = element;
                itself = $"if ((uint){argument} < (uint)__list.Count) return __list[{argument}]; return default!;";
                iterator = $"if ((uint){argument} < (uint)__list.Count) return __list[{argument}]; if ({argument} == 0) return {d}; return default!;";
                break;
            case "Contains":
                returnType = "bool";
                itself = $"return __c.Contains({argument});";
                iterator = $"if (__c.Count > 0) return __c.Contains({argument}); return {comparer}.Equals({argument}, {d});";
                break;
            case "ToArray":
                returnType = element + "[]";
                itself = $"int __count = __c.Count; if (__count != 0) {{ var __copy = new {element}[__count]; __c.CopyTo(__copy, 0); return __copy; }} return global::System.Array.Empty<{element}>();";
                iterator = itself.Replace("return global::System.Array.Empty<" + element + ">();", $"return new {element}[] {{ {d} }};");
                break;
            default: // ToList
                returnType = $"global::System.Collections.Generic.List<{element}>";
                itself = $"return new global::System.Collections.Generic.List<{element}>(__source);";
                iterator = $"var __result = new global::System.Collections.Generic.List<{element}>(__source); if (__result.Count == 0) __result.Add({d}); return __result;";
                break;
        }
        var body = new StringBuilder("global::System.ArgumentNullException.ThrowIfNull(__source, \"source\");\n");
        body.AppendLine($"global::System.Collections.Generic.ICollection<{element}> __c = __source;");
        if (sourceType is IArrayTypeSymbol || IsListType(sourceType) || IsUserSealedListCollection(sourceType)) body.AppendLine($"global::System.Collections.Generic.IList<{element}> __list = __source;");
        if (sourceType is IArrayTypeSymbol) body.Append($"if (__source.Length > 0) {{ {itself} }}\n{{ {iterator} }}");
        else body.Append(iterator);
        helper = $"internal static {returnType} Query{id}({string.Join(", ", parameters)})\n{{\n{body}\n}}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = "DefaultIfEmpty answered as the BCL does (the array itself when non-empty, DefaultIfEmptyIterator otherwise)";
        return true;
    }
}
