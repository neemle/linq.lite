using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq AppendPrepend.cs and AppendPrepend.SpeedOpt.cs (AppendPrepend1Iterator, AppendPrependN), with Iterator.SpeedOpt.cs (the defaults of TryGetFirst, TryGetLast, TryGetElementAt
// and Contains), First.cs, Last.cs, ElementAt.cs, Count.cs, AnyAll.cs, Contains.cs and ToArray.cs; MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// A run of Append and Prepend calls over an array or a List<T>, directly followed by a terminal the BCL answers from the iterator. The BCL merges the run into one iterator over the source: AppendPrepend1Iterator for one call,
// AppendPrependN for more, the prepended items latest first before the source and the appended items in call order after it. Its overrides: GetCount(onlyIfCheap) is the Count of the source plus the number of items for a
// source that is an ICollection<T> (Count, Any, and the size of ToArray and ToList), ToArray copies the source with ICollection.CopyTo into an array of that size, ToList creates a List of that capacity and AddRange the source;
// TryGetFirst, TryGetLast and TryGetElementAt of AppendPrepend1Iterator ask the source (read as an IList<T>) only on the side where the item is not, the rest of the cases are the defaults of Iterator (enumerate the
// iterator: the prepended items, the source through its IEnumerable<T> enumerator, the appended items); Contains tests the items (appended ones first, latest first) and then the source's own Contains.
internal static partial class QueryPlanner
{
    private static readonly string[] AppendTerminalNames = ["Count", "Any", "First", "FirstOrDefault", "Last", "LastOrDefault", "ElementAt", "ElementAtOrDefault", "Contains", "ToArray", "ToList"];

    private static bool TryRewriteAppendTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, ITypeSymbol sourceType, SemanticModel model, int id, bool longCount, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        var terminalStep = steps[^1];
        var terminal = longCount ? "Count" : terminalStep.Method.Name;
        var run = steps.Count - 1;
        if (run < 1 || !AppendTerminalNames.Contains(terminal) || !(sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType) || IsUserSealedListCollection(sourceType) || IsUserSealedCollection(sourceType) && terminal is "Count" or "Any" or "Contains" or "ToArray" or "ToList")) return false;
        if (steps.Take(run).Any(s => s.Method.Name is not ("Append" or "Prepend") || s.Args.Count != 1 || s.Args[0].NameColon != null || s.Parameters.Length != 1)) return false;
        var indexed = terminal is "ElementAt" or "ElementAtOrDefault";
        var valued = terminal == "Contains";
        if (terminalStep.Args.Count != (indexed || valued ? 1 : 0) || terminalStep.Args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
        if (indexed && (terminalStep.Parameters.Length != 1 || terminalStep.Parameters[0].Type.SpecialType != SpecialType.System_Int32)) return false;
        if (!PlainType(sourceType) || !PlainType(steps[0].Input)) return false;
        string TypeName(ITypeSymbol type) => type.ToDisplayString(TypeFormat);
        var element = TypeName(steps[0].Input);
        var prepends = Enumerable.Range(0, run).Where(i => steps[i].Method.Name == "Prepend").Reverse().ToList(); // latest first
        var appends = Enumerable.Range(0, run).Where(i => steps[i].Method.Name == "Append").ToList();
        var one = run == 1;
        var appending = one && appends.Count == 1;
        var count = run;
        var parameters = new List<string> { $"{TypeName(sourceType)} __source" };
        var arguments = new List<string> { SourceText(cursor) };
        for (var i = 0; i < run; i++) { parameters.Add($"{TypeName(steps[i].Parameters[0].Type)} __arg{i}_0"); arguments.Add(steps[i].Args[0].Expression.ToString()); }
        if (indexed || valued) { parameters.Add($"{TypeName(terminalStep.Parameters[0].Type)} __arg{run}_0"); arguments.Add(terminalStep.Args[0].Expression.ToString()); }
        string Item(int i) => $"__arg{i}_0";
        // The logical sequence (the prepended items, the source through IEnumerable<T>, the appended items), each element given to the statement.
        string Walk(Func<string, string> visit)
        {
            var text = new StringBuilder();
            foreach (var p in prepends) text.Append(visit(Item(p))).Append('\n');
            text.Append($"foreach (var __x in (global::System.Collections.Generic.IEnumerable<{element}>)__source) {{ {visit("__x")} }}\n");
            foreach (var a in appends) text.Append(visit(Item(a))).Append('\n');
            return text.ToString();
        }
        var list = $"global::System.Collections.Generic.IList<{element}> __list = __source;";
        var collection = $"global::System.Collections.Generic.ICollection<{element}> __c = __source;";
        var body = new StringBuilder("global::System.ArgumentNullException.ThrowIfNull(__source, \"source\");\n");
        string returnType;
        var notFoundIndex = terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : "return default!;";
        switch (terminal)
        {
            case "Count" when longCount:
                returnType = "long";
                body.Append("long __count = 0;\n").Append(Walk(_ => "checked { __count++; }")).Append("return __count;");
                break;
            case "Count":
                returnType = "int";
                body.Append(collection).Append($"\nreturn __c.Count + {count};");
                break;
            case "Any":
                returnType = "bool";
                body.Append(collection).Append($"\nint __count = __c.Count + {count}; return __count != 0;");
                break;
            case "First" or "FirstOrDefault":
                returnType = element;
                if (one && !appending) body.Append($"return {Item(prepends[0])};");
                else if (appending) body.Append(list).Append($"\nif (__list.Count > 0) return __list[0];\nreturn {Item(appends[0])};");
                else body.Append(Walk(item => $"return {item};")).Append("return default!;");
                break;
            case "Last" or "LastOrDefault":
                returnType = element;
                if (appending) body.Append($"return {Item(appends[0])};");
                else if (one) body.Append(list).Append($"\nint __n = __list.Count; if (__n > 0) return __list[__n - 1];\nreturn {Item(prepends[0])};");
                else body.Append($"{element} __r = default!;\n").Append(Walk(item => $"__r = {item};")).Append("return __r;");
                break;
            case "ElementAt" or "ElementAtOrDefault":
                returnType = element;
                if (one && !appending)
                    body.Append(list).Append($"\nif ({Item(run)} == 0) return {Item(prepends[0])};\nint __i = unchecked({Item(run)} - 1);\nif ((uint)__i < (uint)__list.Count) return __list[__i];\n{notFoundIndex}");
                else
                {
                    if (appending) body.Append(list).Append($"\nif ({Item(run)} == 0) {{ if (__list.Count > 0) return __list[0]; return {Item(appends[0])}; }}\n");
                    body.Append($"if ({Item(run)} >= 0) {{\nint __i = {Item(run)};\n").Append(Walk(item => $"if (__i == 0) return {item}; __i--;")).Append($"}}\n{notFoundIndex}");
                }
                break;
            case "Contains":
                returnType = "bool";
                body.Append(collection).Append('\n');
                var order = appends.AsEnumerable().Reverse().Concat(prepends); // the appended items latest first, then the prepended ones latest first (AppendPrependN.Contains), one item for the one-item iterator
                foreach (var i in order) body.Append($"if (global::System.Collections.Generic.EqualityComparer<{element}>.Default.Equals({Item(i)}, {Item(run)})) return true;\n");
                body.Append($"return __c.Contains({Item(run)});");
                break;
            case "ToArray":
                returnType = element + "[]";
                body.Append(collection).Append($"\nint __count = __c.Count + {count};\n{element}[] __array = new {element}[__count];\n");
                if (appending) body.Append($"__c.CopyTo(__array, 0);\n__array[__array.Length - 1] = {Item(appends[0])};\n");
                else if (one) body.Append($"__array[0] = {Item(prepends[0])};\n__c.CopyTo(__array, 1);\n");
                else
                {
                    body.Append("int __index = 0;\n");
                    foreach (var p in prepends) body.Append($"__array[__index] = {Item(p)}; ++__index;\n");
                    body.Append("__c.CopyTo(__array, __index);\n__index = __array.Length;\n");
                    foreach (var a in appends.AsEnumerable().Reverse()) body.Append($"--__index; __array[__index] = {Item(a)};\n");
                }
                body.Append("return __array;");
                break;
            default: // ToList
                returnType = $"global::System.Collections.Generic.List<{element}>";
                body.Append(collection).Append($"\nint __count = __c.Count + {count};\n");
                if (one) body.Append($"if (__count == 1) return new global::System.Collections.Generic.List<{element}>(1) {{ {Item(appending ? appends[0] : prepends[0])} }};\n");
                body.Append($"var __result = new global::System.Collections.Generic.List<{element}>(__count);\n");
                foreach (var p in prepends) body.Append($"__result.Add({Item(p)});\n");
                body.Append("__result.AddRange(__source);\n");
                foreach (var a in appends) body.Append($"__result.Add({Item(a)});\n");
                body.Append("return __result;");
                break;
        }
        helper = $"internal static {returnType} Query{id}({string.Join(", ", parameters)})\n{{\n{body}\n}}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = "Append and Prepend run answered as the BCL iterator does (AppendPrepend.SpeedOpt.cs)";
        return true;
    }
}
