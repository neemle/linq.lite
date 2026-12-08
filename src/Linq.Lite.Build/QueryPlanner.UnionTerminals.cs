using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq Union.cs and Union.SpeedOpt.cs (UnionIterator: FillSet, GetCount, TryGetFirst, Contains), Iterator.SpeedOpt.cs (TryGetElementAt, TryGetLast of the base iterator),
// with First.cs, Last.cs, ElementAt.cs, Count.cs, AnyAll.cs and Contains.cs; MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// A single Union of two arrays or List<T>s directly before Count, Any, First, Last, ElementAt or Contains. UnionIterator answers Count from a HashSet filled by UnionWith over each operand (no initial capacity; GetCount(false)),
// First and Any from the first operand that has an element (TryGetFirst, with no set), Contains without a comparer from the operands one after the other (a comparer of the union could remove items, so with one the base iterator
// enumerates), and Last and ElementAt by enumerating through MoveNext, which keeps one set created with the capacity 7 (DefaultInternalSetCapacity); ElementAt of index 0 is TryGetFirst.
internal static partial class QueryPlanner
{
    private static bool TryRewriteUnionTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, ITypeSymbol sourceType, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        var terminalStep = steps[^1];
        var terminal = terminalStep.Method.Name;
        if (steps.Count != 2 || steps[0].Method.Name != "Union" || !AppendTerminalNames.Contains(terminal) || terminal is "ToArray" or "ToList" || !(sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType))) return false;
        var union = steps[0];
        if (union.Args.Count is < 1 or > 2 || union.Args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0) || union.Parameters.Length != union.Args.Count) return false;
        if (union.Args.Count == 2 && !IsEqualityComparer(union.Parameters[1].Type)) return false;
        var secondType = model.GetTypeInfo(union.Args[0].Expression).Type;
        if (secondType == null || !(secondType is IArrayTypeSymbol { Rank: 1 } || IsListType(secondType)) || !PlainType(secondType) || !PlainType(sourceType) || !PlainType(union.Input)) return false;
        string TypeName(ITypeSymbol type) => type.ToDisplayString(TypeFormat);
        ITypeSymbol? ElementOf(ITypeSymbol type)
        {
            if (type is IArrayTypeSymbol array) return array.ElementType;
            for (var current = type as INamedTypeSymbol; current != null; current = current.BaseType)
                if (current.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>") return current.TypeArguments[0];
            return null;
        }
        if (!SymbolEqualityComparer.Default.Equals(ElementOf(sourceType), union.Input) || !SymbolEqualityComparer.Default.Equals(ElementOf(secondType), union.Input)) return false;
        var indexed = terminal is "ElementAt" or "ElementAtOrDefault";
        var valued = terminal == "Contains";
        if (terminalStep.Args.Count != (indexed || valued ? 1 : 0) || terminalStep.Args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
        if (indexed && (terminalStep.Parameters.Length != 1 || terminalStep.Parameters[0].Type.SpecialType != SpecialType.System_Int32)) return false;
        var element = TypeName(union.Input);
        var comparer = union.Args.Count == 2;
        var parameters = new List<string> { $"{TypeName(sourceType)} __source", $"{TypeName(secondType)} __second" };
        var arguments = new List<string> { SourceText(cursor), union.Args[0].Expression.ToString() };
        if (comparer) { parameters.Add($"global::System.Collections.Generic.IEqualityComparer<{element}> __cmp"); arguments.Add(union.Args[1].Expression.ToString()); }
        if (indexed || valued) { parameters.Add($"{TypeName(terminalStep.Parameters[0].Type)} __arg1_0"); arguments.Add(terminalStep.Args[0].Expression.ToString()); }
        var comparerText = comparer ? "__cmp" : $"(global::System.Collections.Generic.IEqualityComparer<{element}>)null!";
        var noElements = "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");";
        var notFound = terminal is "First" or "Last" ? noElements : terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : "return default!;";
        var returnType = terminal switch { "Count" => "int", "Any" or "Contains" => "bool", _ => element };
        var enumerable = $"global::System.Collections.Generic.IEnumerable<{element}>";
        var firstOf = $"if (__fl.Count > 0) return __fl[0]; if (__sl.Count > 0) return __sl[0]; ";
        // The elements of the union in the order of MoveNext: one set with the capacity 7, the first operand and then the second.
        string Walk(string body) => $"var __set = new global::System.Collections.Generic.HashSet<{element}>(7, {comparerText}); foreach (var __x in ({enumerable})__source) {{ if (__set.Add(__x)) {{ {body} }} }} foreach (var __x in ({enumerable})__second) {{ if (__set.Add(__x)) {{ {body} }} }}";
        var code = terminal switch
        {
            "Count" => $"var __set = new global::System.Collections.Generic.HashSet<{element}>({comparerText}); __set.UnionWith(({enumerable})__source); __set.UnionWith(({enumerable})__second); return __set.Count;",
            "Any" => "return __fl.Count > 0 || __sl.Count > 0;",
            "First" or "FirstOrDefault" => firstOf + notFound,
            "Last" or "LastOrDefault" => $"bool __found = false; {element} __last = default!; {Walk("__last = __x; __found = true;")} if (__found) return __last; {notFound}",
            "ElementAt" or "ElementAtOrDefault" => $"int __i = __arg1_0; if (__i == 0) {{ {firstOf} }} else if (__i > 0) {{ {Walk("if (__i == 0) return __x; __i--;")} }} {notFound}",
            _ when comparer => $"{Walk($"if (global::System.Collections.Generic.EqualityComparer<{element}>.Default.Equals(__x, __arg1_0)) return true;")} return false;",
            _ => "return __fc.Contains(__arg1_0) || __sc.Contains(__arg1_0);",
        };
        var body = new StringBuilder("global::System.ArgumentNullException.ThrowIfNull(__source, \"first\");\nglobal::System.ArgumentNullException.ThrowIfNull(__second, \"second\");\n");
        if (code.Contains("__fl")) { body.AppendLine($"global::System.Collections.Generic.IList<{element}> __fl = __source;"); body.AppendLine($"global::System.Collections.Generic.IList<{element}> __sl = __second;"); }
        if (code.Contains("__fc")) { body.AppendLine($"global::System.Collections.Generic.ICollection<{element}> __fc = __source;"); body.AppendLine($"global::System.Collections.Generic.ICollection<{element}> __sc = __second;"); }
        body.Append(code);
        helper = $"internal static {returnType} Query{id}({string.Join(", ", parameters)})\n{{\n{body}\n}}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = "Union of two collections answered as UnionIterator does (the set filled by UnionWith for Count, the first operand with an element for First and Any, the enumeration for Last and ElementAt)";
        return true;
    }
}
