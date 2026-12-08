using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq DefaultIfEmpty.cs and DefaultIfEmpty.SpeedOpt.cs (DefaultIfEmptyIterator), with Count.cs, AnyAll.cs, Contains.cs and ToCollection.cs
// (ICollectionToArray, ToList); MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// DefaultIfEmpty directly before a terminal, over a sealed collection of the project that is no IList<T>: the one chain the typed plan (src/Core/Rules/DefaultIfEmptyAnswers.cs) does not register, because the class of such a source is read through ICollection<T> and its
// combinations are not derived (Registry.CheckSource). Over an array, a List<T> and a sealed IList<T> the plan compiles every terminal. The source is a DefaultIfEmptyIterator over the collection (the array itself of an array does not arise): GetCount is the Count of the source
// (1 for an empty one), ToArray and ToList take the array or list of the source and add the default to an empty one, Contains tests the source's own Contains when it has elements and the default when it has none.
internal static partial class QueryPlanner
{
    private static bool TryRewriteDefaultTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, ITypeSymbol sourceType, SemanticModel model, int id, bool longCount, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        var terminalStep = steps[^1];
        var terminal = longCount ? "Count" : terminalStep.Method.Name;
        if (steps.Count != 2 || steps[0].Method.Name != "DefaultIfEmpty" || !(IsUserSealedCollection(sourceType) && !IsUserSealedListCollection(sourceType) && terminal is "Count" or "Any" or "Contains" or "ToArray" or "ToList")) return false;
        var defaultStep = steps[0];
        if (defaultStep.Args.Count > 1 || defaultStep.Args.Any(a => a.NameColon != null) || defaultStep.Parameters.Length != defaultStep.Args.Count) return false;
        var valued = terminal == "Contains";
        if (terminalStep.Args.Count != (valued ? 1 : 0) || terminalStep.Args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
        if (!PlainType(sourceType) || !PlainType(steps[0].Input)) return false;
        string TypeName(ITypeSymbol type) => type.ToDisplayString(TypeFormat);
        var element = TypeName(steps[0].Input);
        var parameters = new List<string> { $"{TypeName(sourceType)} __source" };
        var arguments = new List<string> { SourceText(cursor) };
        if (defaultStep.Args.Count == 1) { parameters.Add($"{TypeName(defaultStep.Parameters[0].Type)} __arg0_0"); arguments.Add(defaultStep.Args[0].Expression.ToString()); }
        if (valued) { parameters.Add($"{TypeName(terminalStep.Parameters[0].Type)} __arg1_0"); arguments.Add(terminalStep.Args[0].Expression.ToString()); }
        var d = defaultStep.Args.Count == 1 ? "__arg0_0" : "default!";
        var argument = "__arg1_0";
        var comparer = $"global::System.Collections.Generic.EqualityComparer<{element}>.Default";
        string returnType; string iterator;
        switch (terminal)
        {
            case "Count" when longCount:
                returnType = "long";
                iterator = "long __count = 0; foreach (var __x in (global::System.Collections.Generic.IEnumerable<" + element + ">)__source) { checked { __count++; } } if (__count == 0) __count = 1; return __count;";
                break;
            case "Count":
                returnType = "int";
                iterator = "int __count = __c.Count; return __count == 0 ? 1 : __count;";
                break;
            case "Any":
                returnType = "bool";
                iterator = "int __count = __c.Count; return (__count == 0 ? 1 : __count) != 0;";
                break;
            case "Contains":
                returnType = "bool";
                iterator = $"if (__c.Count > 0) return __c.Contains({argument}); return {comparer}.Equals({argument}, {d});";
                break;
            case "ToArray":
                returnType = element + "[]";
                iterator = $"int __count = __c.Count; if (__count != 0) {{ var __copy = new {element}[__count]; __c.CopyTo(__copy, 0); return __copy; }} return new {element}[] {{ {d} }};";
                break;
            default: // ToList
                returnType = $"global::System.Collections.Generic.List<{element}>";
                iterator = $"var __result = new global::System.Collections.Generic.List<{element}>(__source); if (__result.Count == 0) __result.Add({d}); return __result;";
                break;
        }
        var body = new StringBuilder("global::System.ArgumentNullException.ThrowIfNull(__source, \"source\");\n");
        body.AppendLine($"global::System.Collections.Generic.ICollection<{element}> __c = __source;");
        body.Append(iterator);
        helper = $"internal static {returnType} Query{id}({string.Join(", ", parameters)})\n{{\n{body}\n}}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = "DefaultIfEmpty over a sealed collection answered as the BCL does (DefaultIfEmptyIterator over it)";
        return true;
    }
}
