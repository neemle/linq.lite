using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq Range.cs, Range.SpeedOpt.cs (RangeIterator), Repeat.cs, Repeat.SpeedOpt.cs (RepeatIterator) and Empty.cs, with Skip.cs, Take.cs and the terminals First.cs, Last.cs, ElementAt.cs,
// Count.cs, AnyAll.cs, Contains.cs and ToCollection.cs; MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// Enumerable.Range, Repeat or Empty as the source, followed by Skip and Take calls and a terminal. The source is a RangeIterator or a RepeatIterator (an IList<T> that answers count, element, Contains, ToArray and ToList
// without enumerating; Skip and Take of the iterator build a new one over the same values) or the empty array (a count of 0, and everything that takes Skip(n) of an empty array or Take(n <= 0)). The state is kept
// as (empty, first value, count) and the terminal is answered from it as the BCL's iterator answers it.
internal static partial class QueryPlanner
{
    private static readonly string[] AppendTerminalNames = ["Count", "Any", "First", "FirstOrDefault", "Last", "LastOrDefault", "ElementAt", "ElementAtOrDefault", "Contains", "ToArray", "ToList"];

    private static bool TryRewriteRangeTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, SemanticModel model, int id, bool longCount, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        if (Unparenthesized(cursor) is not InvocationExpressionSyntax sourceCall || IsOverridden(sourceCall) || model.GetSymbolInfo(sourceCall).Symbol is not IMethodSymbol { Name: "Range" or "Repeat" or "Empty", ContainingType: { } sourceType } sourceMethod
            || sourceType.ToDisplayString() != "System.Linq.Enumerable" || !IsFrameworkLinq(sourceMethod)) return false;
        var kind = sourceMethod.Name;
        var terminalStep = steps[^1];
        var terminal = longCount ? "Count" : terminalStep.Method.Name;
        if (!AppendTerminalNames.Contains(terminal)) return false;
        for (var i = 0; i < steps.Count - 1; i++)
            if (steps[i].Method.Name is not ("Skip" or "Take") || steps[i].Args.Count != 1 || steps[i].Args[0].NameColon != null || steps[i].Parameters.Length != 1 || steps[i].Parameters[0].Type.SpecialType != SpecialType.System_Int32) return false;
        var indexed = terminal is "ElementAt" or "ElementAtOrDefault";
        var valued = terminal == "Contains";
        if (terminalStep.Args.Count != (indexed || valued ? 1 : 0) || terminalStep.Args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
        if (indexed && (terminalStep.Parameters.Length != 1 || terminalStep.Parameters[0].Type.SpecialType != SpecialType.System_Int32)) return false;
        var sourceArguments = sourceCall.ArgumentList.Arguments;
        if (sourceArguments.Count != (kind == "Empty" ? 0 : 2) || sourceArguments.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
        var elementType = kind == "Range" ? model.Compilation.GetSpecialType(SpecialType.System_Int32) : sourceMethod.TypeArguments[0];
        if (!PlainType(elementType)) return false;
        string TypeName(ITypeSymbol type) => type.ToDisplayString(TypeFormat);
        var element = TypeName(elementType);
        var parameters = new List<string>();
        var arguments = new List<string>();
        if (kind == "Range") { parameters.Add("int __start"); parameters.Add("int __count"); arguments.Add(sourceArguments[0].Expression.ToString()); arguments.Add(sourceArguments[1].Expression.ToString()); }
        else if (kind == "Repeat") { parameters.Add($"{TypeName(sourceMethod.Parameters[0].Type)} __value"); parameters.Add("int __count"); arguments.Add(sourceArguments[0].Expression.ToString()); arguments.Add(sourceArguments[1].Expression.ToString()); }
        for (var i = 0; i < steps.Count - 1; i++) { parameters.Add($"int __arg{i}"); arguments.Add(steps[i].Args[0].Expression.ToString()); }
        if (indexed || valued) { parameters.Add($"{TypeName(terminalStep.Parameters[0].Type)} __arg"); arguments.Add(terminalStep.Args[0].Expression.ToString()); }
        var alwaysNonNull = elementType.IsValueType && elementType.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T;
        var body = new StringBuilder();
        if (kind == "Range")
            body.AppendLine("long __max = ((long)__start) + __count - 1; if (__count < 0 || __max > int.MaxValue) throw new global::System.ArgumentOutOfRangeException(\"count\");");
        else if (kind == "Repeat")
            body.AppendLine("if (__count < 0) throw new global::System.ArgumentOutOfRangeException(\"count\");");
        else body.AppendLine("int __count = 0;");
        body.AppendLine("bool __empty = __count == 0;");
        // Skip.cs: the empty array stays empty, a count of 0 or less returns the iterator, RangeIterator.Skip and RepeatIterator.Skip answer null (the empty array) when the count reaches its own, else the same values from further on.
        // Take.cs: a count of 0 or less is the empty array, Take of the iterator keeps it when the count reaches its own, else the first values.
        for (var i = 0; i < steps.Count - 1; i++)
        {
            if (steps[i].Method.Name == "Skip")
                body.AppendLine($"if (!__empty && __arg{i} > 0) {{ if (__arg{i} >= __count) __empty = true; else {{ {(kind == "Range" ? $"__start = unchecked(__start + __arg{i}); " : string.Empty)}__count -= __arg{i}; }} }}");
            else
                body.AppendLine($"if (__arg{i} <= 0) __empty = true; else if (!__empty && __arg{i} < __count) __count = __arg{i};");
        }
        string Element(string index) => kind == "Range" ? $"unchecked(__start + {index})" : kind == "Repeat" ? "__value" : "default!";
        var notFound = terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : "return default!;";
        var noElements = "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");";
        string returnType; string code;
        switch (terminal)
        {
            case "Count" when longCount: returnType = "long"; code = "return __empty ? 0L : (long)__count;"; break;
            case "Count": returnType = "int"; code = "return __empty ? 0 : __count;"; break;
            case "Any": returnType = "bool"; code = "return !__empty;"; break;
            case "First" or "FirstOrDefault": returnType = element; code = $"if (!__empty) return {Element("0")}; {(terminal == "First" ? noElements : "return default!;")}"; break;
            case "Last" or "LastOrDefault": returnType = element; code = $"if (!__empty) return {Element("(__count - 1)")}; {(terminal == "Last" ? noElements : "return default!;")}"; break;
            case "ElementAt" or "ElementAtOrDefault": returnType = element; code = $"if (!__empty && (uint)__arg < (uint)__count) return {Element("__arg")}; {notFound}"; break;
            case "Contains":
                returnType = "bool";
                code = kind == "Range" ? "return !__empty && unchecked((uint)(__arg - __start)) < (uint)__count;"
                    : kind == "Repeat" ? $"return !__empty && global::System.Collections.Generic.EqualityComparer<{element}>.Default.Equals(__value, __arg);"
                    : "return false;";
                break;
            case "ToArray":
                returnType = element + "[]";
                code = kind == "Range" ? $"if (__empty) return global::System.Array.Empty<{element}>(); var __array = new int[__count]; for (int __i = 0; __i < __array.Length; __i++) __array[__i] = unchecked(__start + __i); return __array;"
                    : kind == "Repeat" ? $"if (__empty) return global::System.Array.Empty<{element}>(); var __array = new {element}[__count]; {(alwaysNonNull ? "" : "if (__value is not null) ")}global::System.Array.Fill(__array, __value); return __array;"
                    : $"return global::System.Array.Empty<{element}>();";
                break;
            default:
                returnType = $"global::System.Collections.Generic.List<{element}>";
                code = kind == "Range" ? $"if (__empty) return new global::System.Collections.Generic.List<{element}>(); var __list = new global::System.Collections.Generic.List<int>(__count); for (int __i = 0; __i < __count; __i++) __list.Add(unchecked(__start + __i)); return __list;"
                    : kind == "Repeat" ? $"if (__empty) return new global::System.Collections.Generic.List<{element}>(); var __list = new global::System.Collections.Generic.List<{element}>(__count); for (int __i = 0; __i < __count; __i++) __list.Add(__value); return __list;"
                    : $"return new global::System.Collections.Generic.List<{element}>();";
                break;
        }
        body.Append(code);
        helper = $"internal static {returnType} Query{id}({string.Join(", ", parameters)})\n{{\n{body}\n}}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = $"{kind} answered as the BCL's {(kind == "Range" ? "RangeIterator" : kind == "Repeat" ? "RepeatIterator" : "empty array")} does (Range.SpeedOpt.cs, Repeat.SpeedOpt.cs)";
        return true;
    }
}
