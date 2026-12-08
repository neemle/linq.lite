using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq Concat.cs and Concat.SpeedOpt.cs (Concat, Concat2Iterator, ConcatNIterator, ConcatIterator.ToList); MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// Two or more Concat calls over arrays and List<T>s, directly before a terminal. Each Concat returns the other operand itself when one is an empty array, a ConcatIterator in front of it takes the next operand into
// its own list (ConcatNIterator), anything else makes a Concat2Iterator: the helper folds the operands in that order at run time (the emptiness of an array is a run-time fact) and then answers as the iterator it
// ended with does: a single operand runs the plain terminal, two operands are Concat2Iterator, three or more are ConcatNIterator (the same answers, ToArray of an empty result being the empty array, not a new one).
internal static partial class QueryPlanner
{
    private static bool TryRewriteConcatManyTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, ITypeSymbol sourceType, SemanticModel model, int id, bool longCount, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        var terminalStep = steps[^1];
        var terminal = longCount ? "Count" : terminalStep.Method.Name;
        var m = steps.Count; // operands: the source and one per Concat
        if (m < 3 || steps.Take(m - 1).Any(s => s.Method.Name != "Concat" || s.Args.Count != 1 || s.Args[0].NameColon != null || s.Parameters.Length != 1) || !AppendTerminalNames.Contains(terminal)) return false;
        if (!(sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType)) || !PlainType(sourceType) || !PlainType(steps[0].Input)) return false;
        ITypeSymbol? ElementOf(ITypeSymbol type)
        {
            if (type is IArrayTypeSymbol array) return array.ElementType;
            for (var current = type as INamedTypeSymbol; current != null; current = current.BaseType)
                if (current.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>") return current.TypeArguments[0];
            return null;
        }
        string TypeName(ITypeSymbol type) => type.ToDisplayString(TypeFormat);
        var elementType = steps[0].Input;
        if (!SymbolEqualityComparer.Default.Equals(ElementOf(sourceType), elementType)) return false;
        var operandTypes = new List<ITypeSymbol>();
        for (var i = 0; i < m - 1; i++)
        {
            var type = model.GetTypeInfo(steps[i].Args[0].Expression).Type;
            if (type == null || !(type is IArrayTypeSymbol { Rank: 1 } || IsListType(type)) || !PlainType(type) || !SymbolEqualityComparer.Default.Equals(ElementOf(type), elementType)) return false;
            operandTypes.Add(type);
        }
        var indexed = terminal is "ElementAt" or "ElementAtOrDefault";
        var valued = terminal == "Contains";
        if (terminalStep.Args.Count != (indexed || valued ? 1 : 0) || terminalStep.Args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
        if (indexed && (terminalStep.Parameters.Length != 1 || terminalStep.Parameters[0].Type.SpecialType != SpecialType.System_Int32)) return false;
        var element = TypeName(elementType);
        var parameters = new List<string> { $"{TypeName(sourceType)} __source" };
        var arguments = new List<string> { SourceText(cursor) };
        for (var i = 0; i < m - 1; i++) { parameters.Add($"{TypeName(operandTypes[i])} __operand{i + 1}"); arguments.Add(steps[i].Args[0].Expression.ToString()); }
        if (indexed || valued) { parameters.Add($"{TypeName(terminalStep.Parameters[0].Type)} __arg"); arguments.Add(terminalStep.Args[0].Expression.ToString()); }
        var notFound = terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : "return default!;";
        var returnType = terminal switch
        {
            "Count" when longCount => "long",
            "Count" => "int",
            "Any" or "Contains" => "bool",
            "ToArray" => element + "[]",
            "ToList" => $"global::System.Collections.Generic.List<{element}>",
            _ => element,
        };
        var collection = $"global::System.Collections.Generic.ICollection<{element}>";
        var list = $"global::System.Collections.Generic.IList<{element}>";
        var body = new StringBuilder("global::System.ArgumentNullException.ThrowIfNull(__source, \"first\");\n");
        for (var i = 1; i < m; i++) body.AppendLine($"global::System.ArgumentNullException.ThrowIfNull(__operand{i}, \"second\");");
        if (terminal == "Count" && longCount)
        {
            body.AppendLine("long __count = 0;");
            body.AppendLine($"foreach (var __x in (global::System.Collections.Generic.IEnumerable<{element}>)__source) {{ checked {{ __count++; }} }}");
            for (var i = 1; i < m; i++) body.AppendLine($"foreach (var __x in (global::System.Collections.Generic.IEnumerable<{element}>)__operand{i}) {{ checked {{ __count++; }} }}");
            body.Append("return __count;");
        }
        else
        {
            // The fold of Concat, Concat, ...: the operands the iterator ends with (a single one is the operand itself).
            body.AppendLine($"var __o = new {collection}[{m}]; int __cnt = 1; bool __iterator = false; __o[0] = __source;");
            for (var i = 1; i < m; i++)
                body.AppendLine($"if (!__iterator && (object)__o[0] is {element}[] __e{i} && __e{i}.Length == 0) {{ __o[0] = __operand{i}; }} else if (!((object)__operand{i} is {element}[] __f{i} && __f{i}.Length == 0)) {{ __o[__cnt++] = __operand{i}; __iterator = true; }}");
            string Plain(string terminalName)
            {
                var c = "__o[0]"; var l = $"(({list})__o[0])"; var x = $"(global::System.Collections.Generic.IEnumerable<{element}>)__o[0]";
                return PlainCollectionTerminal(terminalName, false, element, c, l, x, "__arg", notFound);
            }
            var plain = Plain(terminal);
            string many = terminal switch
            {
                "Count" => "int __sum = 0; for (int __k = 0; __k < __cnt; __k++) { checked { __sum += __o[__k].Count; } } return __sum;",
                "Any" => "int __sum = 0; for (int __k = 0; __k < __cnt; __k++) { checked { __sum += __o[__k].Count; } } return __sum != 0;",
                "First" or "FirstOrDefault" => $"for (int __k = 0; __k < __cnt; __k++) {{ {list} __l = ({list})__o[__k]; if (__l.Count > 0) return __l[0]; }} {(terminal == "First" ? "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");" : "return default!;")}",
                "Last" or "LastOrDefault" => $"for (int __k = __cnt - 1; __k >= 0; __k--) {{ {list} __l = ({list})__o[__k]; int __c = __l.Count; if (__c > 0) return __l[__c - 1]; }} {(terminal == "Last" ? "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");" : "return default!;")}",
                "ElementAt" or "ElementAtOrDefault" => $"int __i = __arg; if (__i >= 0) {{ for (int __k = 0; __k < __cnt; __k++) {{ int __c = __o[__k].Count; if (__i < __c) return (({list})__o[__k])[__i]; __i -= __c; }} }} {notFound}",
                "Contains" => "for (int __k = __cnt - 1; __k >= 0; __k--) { if (__o[__k].Contains(__arg)) return true; } return false;",
                "ToArray" => $"int __sum = 0; for (int __k = 0; __k < __cnt; __k++) {{ checked {{ __sum += __o[__k].Count; }} }} if (__cnt > 2 && __sum == 0) return global::System.Array.Empty<{element}>(); var __result = new {element}[__sum]; int __at = 0; for (int __k = 0; __k < __cnt; __k++) {{ int __c = __o[__k].Count; if (__c > 0) {{ __o[__k].CopyTo(__result, __at); __at += __c; }} }} return __result;",
                _ => $"int __sum = 0; for (int __k = 0; __k < __cnt; __k++) {{ checked {{ __sum += __o[__k].Count; }} }} var __result = new global::System.Collections.Generic.List<{element}>(__sum); for (int __k = 0; __k < __cnt; __k++) __result.AddRange((global::System.Collections.Generic.IEnumerable<{element}>)__o[__k]); return __result;",
            };
            body.Append($"if (!__iterator) {{ {plain} }}\n{{ {many} }}");
        }
        helper = $"internal static {returnType} Query{id}({string.Join(", ", parameters)})\n{{\n{body}\n}}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = "several Concat calls answered as ConcatIterator does (folded at run time as Concat folds them)";
        return true;
    }
}
