using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq SkipTake.SpeedOpt.cs (IListSkipTakeIterator: Count, TryGetLast, TryGetElementAt, IndexOf over the IList), Concat.SpeedOpt.cs (Concat2Iterator.TryGetLast, TryGetElementAt, Contains)
// with Last.cs, ElementAt.cs and Contains.cs; MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// A window of an array or a List<T> (Skip and Take with int counts) and one Concat of an array or a List<T>, directly before Last, ElementAt, Contains or their default forms. The BCL builds the IList partition iterator over the
// source and Concat2Iterator over it: Last asks the second operand and then the window (its last element is read by index, min(count - 1, last index)), ElementAt walks both by their counts (the window's count is the live
// count of the source clipped to the window), Contains asks the window (IndexOf over the span of the source) and then the second operand. A window the run made empty is the empty array, which Concat answers with the second
// operand itself; nothing in these answers runs user code but the equality of Contains.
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

    private static bool TryRewriteWindowConcatTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, ITypeSymbol sourceType, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        var terminalStep = steps[^1];
        var terminal = terminalStep.Method.Name;
        if (terminal is not ("Last" or "LastOrDefault" or "ElementAt" or "ElementAtOrDefault" or "Contains" or "Count" or "First" or "FirstOrDefault") || !(sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType))) return false;
        var windowEnd = steps.Count - 2;
        if (windowEnd < 1 || steps[windowEnd].Method.Name != "Concat" || !(steps.Take(windowEnd).All(IsIntWindowStep) || IsWindowSelectLead(steps, windowEnd))) return false;
        // Count and First over a plain window are the phase loop's (QueryPlanner.cs); with Select calls after the window the BCL answers them from the iterators without running the selectors but for the one it picks.
        var selects = steps.Take(windowEnd).Count(x => x.Method.Name == "Select");
        if (terminal is "Count" or "First" or "FirstOrDefault" && selects == 0) return false;
        var concat = steps[windowEnd];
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
        if (!SymbolEqualityComparer.Default.Equals(ElementOf(sourceType), steps[0].Input) || !SymbolEqualityComparer.Default.Equals(ElementOf(secondType), concat.Input)) return false;
        if (steps.Take(windowEnd).Any(x => x.Method.Name == "Select" && !PlainType(x.Output))) return false;
        var indexed = terminal is "ElementAt" or "ElementAtOrDefault";
        // LastOrDefault(defaultValue): the value comes back when nothing is found.
        var withDefault = terminal == "LastOrDefault" && terminalStep.Args.Count == 1 && terminalStep.Parameters.Length == 1 && SymbolEqualityComparer.Default.Equals(terminalStep.Parameters[0].Type, concat.Input);
        if (terminalStep.Args.Count != (indexed || terminal == "Contains" || withDefault ? 1 : 0) || terminalStep.Args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
        if (indexed && (terminalStep.Parameters.Length != 1 || terminalStep.Parameters[0].Type.SpecialType != SpecialType.System_Int32)) return false;
        if (terminal == "Contains" && terminalStep.Parameters.Length != 1) return false;
        var element = TypeName(concat.Input);
        var parameters = new List<string> { $"{TypeName(sourceType)} __source" };
        var arguments = new List<string> { SourceText(cursor) };
        for (var i = 0; i < windowEnd; i++) { parameters.Add($"{TypeName(steps[i].Parameters[0].Type)} __arg{i}_0"); arguments.Add(steps[i].Args[0].Expression.ToString()); }
        string Chain(string value) { var text = value; for (var i = 0; i < windowEnd; i++) if (steps[i].Method.Name == "Select") text = $"__arg{i}_0({text})"; return text; }
        var sourceElement = TypeName(steps[0].Input);
        parameters.Add($"{TypeName(secondType)} __second"); arguments.Add(concat.Args[0].Expression.ToString());
        if (indexed || terminal == "Contains" || withDefault) { parameters.Add($"{TypeName(terminalStep.Parameters[0].Type)} __targ"); arguments.Add(terminalStep.Args[0].Expression.ToString()); }
        var notFound = terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : withDefault ? "return __targ;" : "return default!;";
        var returnType = terminal == "Contains" ? "bool" : terminal == "Count" ? "int" : element;
        var firstSpan = sourceType is IArrayTypeSymbol ? "new global::System.ReadOnlySpan<" + element + ">(__source)" : $"global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan(__source)";
        var count = sourceType is IArrayTypeSymbol ? "__source.Length" : "__source.Count";
        var body = new StringBuilder("global::System.ArgumentNullException.ThrowIfNull(__source, \"source\");\n");
        for (var i = 0; i < windowEnd; i++) if (steps[i].Method.Name == "Select") body.Append($"global::System.ArgumentNullException.ThrowIfNull(__arg{i}_0, \"selector\");\n");
        body.Append("global::System.ArgumentNullException.ThrowIfNull(__second, \"second\");\n");
        body.Append(PartitionWindow(steps, windowEnd));
        body.AppendLine($"global::System.Collections.Generic.ICollection<{element}> __s = __second;");
        body.AppendLine($"global::System.Collections.Generic.IList<{element}> __sl = __second;");
        // The run that made the window empty returned the empty array: Concat returns the second operand and the terminal runs on it.
        body.AppendLine($"if (__pempty) {{ {PlainCollectionTerminal(terminal, false, element, "__s", "__sl", "__second", "__targ", notFound)} }}");
        // IListSkipTakeIterator.Count: GetAdjustedCount over the live count of the source.
        body.AppendLine($"int __wn = {count}; int __fc = __wn <= __pmin ? 0 : global::System.Math.Min(__wn - 1, __pmax) - __pmin + 1;");
        body.Append(terminal switch
        {
            "Last" or "LastOrDefault" => $"int __sn = __sl.Count; if (__sn > 0) return __sl[__sn - 1]; if (__fc > 0) return {Chain("__source[global::System.Math.Min(__wn - 1, __pmax)]")}; {(terminal == "Last" ? "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");" : withDefault ? "return __targ;" : "return default!;")}",
            "First" or "FirstOrDefault" => $"if (__fc > 0) return {Chain("__source[__pmin]")}; if (__sl.Count > 0) return __sl[0]; {(terminal == "First" ? "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");" : "return default!;")}",
            "Count" => "return checked(__fc + __s.Count);",
            "ElementAt" or "ElementAtOrDefault" => $"int __i = __targ; if (__i >= 0) {{ if (__i < __fc) return {Chain("__source[__pmin + __i]")}; __i -= __fc; int __c = __s.Count; if (__i < __c) return __sl[__i]; }} {notFound}",
            _ => $"for (int __k = 0; __k < __fc; __k++) if (global::System.Collections.Generic.EqualityComparer<{element}>.Default.Equals({Chain("__source[__pmin + __k]")}, __targ)) return true; return __s.Contains(__targ);",
        });
        helper = $"internal static {returnType} Query{id}({string.Join(", ", parameters)})\n{{\n{body}\n}}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = "Skip and Take window of a collection, then Concat of a collection, answered as IListSkipTakeIterator and Concat2Iterator answer it";
        return true;
    }
}
