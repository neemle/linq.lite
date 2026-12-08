using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq Select.cs and Select.SpeedOpt.cs (IEnumerableSelectIterator, IListSelectIterator: GetCount and CombineSelectors), AppendPrepend.SpeedOpt.cs (AppendPrepend1Iterator and
// AppendPrependN: GetCount, ToArray, LazyToArray, ToList) and Count.cs; MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// Select calls over a sealed collection of the project (an ICollection<T>, or an IList<T>), then a run of Append and Prepend calls, directly before ToArray, ToList or Count. The BCL's Select over an IList<T> is IListSelectIterator
// (its GetCount(onlyIfCheap) is the Count of the collection, and with onlyIfCheap false it runs the selectors over the indexer); over any other collection it is IEnumerableSelectIterator (no cheap count, it enumerates).
// The Append iterator asks its source (the Select iterator, which is no ICollection) for the cheap count: with one the array or the list is created at that size and filled by enumerating the Select iterator (the
// collection's enumerator is taken when the first element is asked for, after the prepended items), without one the array is built by a builder with room for the appended items and the list grows as it is added to.
internal static partial class QueryPlanner
{
    private static bool TryRewriteSelectAppendTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, ITypeSymbol sourceType, SemanticModel model, int id, bool longCount, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        var terminalStep = steps[^1];
        var terminal = longCount ? "Count" : terminalStep.Method.Name;
        if (longCount || terminal is not ("ToArray" or "ToList" or "Count") || steps.Count < 3 || !(IsUserSealedCollection(sourceType) || IsListType(sourceType) && terminal != "Count") || !PlainType(sourceType)) return false;
        var selects = steps.TakeWhile(s => s.Method.Name == "Select").Count();
        var run = steps.Count - 1 - selects;
        if (selects < 1 || run < 1) return false;
        if (steps.Skip(selects).Take(run).Any(s => s.Method.Name is not ("Append" or "Prepend") || s.Args.Count != 1 || s.Args[0].NameColon != null || s.Parameters.Length != 1)) return false;
        if (steps.Take(selects).Any(s => s.Args.Count != 1 || s.Args[0].NameColon != null || s.Parameters.Length != 1 || s.Parameters[0].Type is not INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 } || !PlainType(s.Output))) return false;
        if (terminalStep.Args.Count != 0 || longCount && terminalStep.Method.ReturnType.SpecialType != SpecialType.System_Int64) return false;
        string TypeName(ITypeSymbol type) => type.ToDisplayString(TypeFormat);
        var sourceElement = TypeName(steps[0].Input);
        var element = TypeName(steps[selects - 1].Output);
        var isList = IsUserSealedListCollection(sourceType) || IsListType(sourceType);
        var appendSteps = Enumerable.Range(selects, run).ToList();
        var prepends = appendSteps.Where(i => steps[i].Method.Name == "Prepend").Reverse().ToList(); // latest first
        var appends = appendSteps.Where(i => steps[i].Method.Name == "Append").ToList();
        var one = run == 1;
        var parameters = new List<string> { $"{TypeName(sourceType)} __source" };
        var arguments = new List<string> { SourceText(cursor) };
        for (var i = 0; i < steps.Count - 1; i++) { parameters.Add($"{TypeName(steps[i].Parameters[0].Type)} __arg{i}_0"); arguments.Add(steps[i].Args[0].Expression.ToString()); }
        string Chain(string value) { var text = value; for (var i = 0; i < selects; i++) text = $"__arg{i}_0({text})"; return text; }
        var collectionType = $"global::System.Collections.Generic.ICollection<{sourceElement}>";
        var body = new StringBuilder("global::System.ArgumentNullException.ThrowIfNull(__source, \"source\");\n");
        for (var i = 0; i < selects; i++) body.Append($"global::System.ArgumentNullException.ThrowIfNull(__arg{i}_0, \"selector\");\n");
        string returnType;
        var items = new List<string>();
        switch (terminal)
        {
            case "Count":
                returnType = longCount ? "long" : "int";
                // Count.cs: the Append iterator's GetCount(onlyIfCheap: false) asks the Select iterator, which counts the collection and runs the selectors over the indexer (IList) or over the enumerator (any other).
                if (isList) body.Append($"global::System.Collections.Generic.IList<{sourceElement}> __list = __source;\nint __n = __list.Count; for (int __i = 0; __i < __n; __i++) {{ {Chain("__list[__i]")}; }}\n");
                else body.Append($"int __n = 0; foreach (var __x in (global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source) {{ {Chain("__x")}; checked {{ __n++; }} }}\n");
                body.Append(longCount ? $"return (long)__n + {run};" : $"return __n + {run};");
                break;
            case "ToArray":
                returnType = element + "[]";
                if (isList)
                {
                    // GetCount(onlyIfCheap: true) is the Count of the collection plus the items; the array is filled from the enumerated Select iterator, the appended items from the end.
                    body.Append($"int __count = (({collectionType})__source).Count + {run};\n{element}[] __array = new {element}[__count];\nint __index = 0;\n");
                    foreach (var p in prepends) body.Append($"__array[__index] = __arg{p}_0; ++__index;\n");
                    body.Append($"foreach (var __x in (global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source) {{ __array[__index] = {Chain("__x")}; ++__index; }}\n");
                    body.Append("__index = __array.Length;\n");
                    foreach (var a in appends.AsEnumerable().Reverse()) body.Append($"--__index; __array[__index] = __arg{a}_0;\n");
                    body.Append("return __array;");
                }
                else
                {
                    // LazyToArray: a builder takes the prepended items and the enumerated Select iterator, and the array it makes has room for the appended items.
                    body.Append($"var __items = new global::LinqLiteArrayBuilder<{element}>();\ntry {{\n");
                    foreach (var p in prepends) body.Append($"__items.Add(__arg{p}_0);\n");
                    body.Append($"foreach (var __x in (global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source) __items.Add({Chain("__x")});\n");
                    body.Append($"var __array = __items.ToArray({appends.Count});\nint __index = __array.Length;\n");
                    foreach (var a in appends.AsEnumerable().Reverse()) body.Append($"--__index; __array[__index] = __arg{a}_0;\n");
                    body.Append("return __array;\n} finally { __items.Dispose(); }");
                }
                break;
            default:
                returnType = $"global::System.Collections.Generic.List<{element}>";
                var listType = returnType;
                if (isList)
                {
                    body.Append($"int __count = (({collectionType})__source).Count + {run};\n");
                    // AppendPrepend1Iterator.ToList: a count of one means the source is empty and only the item is the list; AppendPrependN has no such case.
                    if (one) body.Append($"if (__count == 1) return new {listType}(1) {{ __arg{selects}_0 }};\n");
                    body.Append($"var __list = new {listType}(__count);\n");
                }
                else body.Append($"var __list = new {listType}();\n");
                if (one)
                {
                    if (prepends.Count == 1) body.Append($"__list.Add(__arg{prepends[0]}_0);\n");
                    body.Append($"foreach (var __x in (global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source) __list.Add({Chain("__x")});\n");
                    if (appends.Count == 1) body.Append($"__list.Add(__arg{appends[0]}_0);\n");
                }
                else
                {
                    // AppendPrependN.ToList: the prepended items fill a span of the list (the latest first), the source is added, the appended items fill the end of the list in call order.
                    if (prepends.Count != 0)
                    {
                        body.Append($"global::System.Runtime.InteropServices.CollectionsMarshal.SetCount(__list, {prepends.Count});\n{{ var __span = global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan(__list);\n");
                        for (var k = 0; k < prepends.Count; k++) body.Append($"__span[{k}] = __arg{prepends[k]}_0;\n");
                        body.Append("}\n");
                    }
                    body.Append($"foreach (var __x in (global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source) __list.Add({Chain("__x")});\n");
                    if (appends.Count != 0)
                    {
                        body.Append($"global::System.Runtime.InteropServices.CollectionsMarshal.SetCount(__list, __list.Count + {appends.Count});\n{{ var __span = global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan(__list);\nint __end = __span.Length;\n");
                        foreach (var a in appends.AsEnumerable().Reverse()) body.Append($"--__end; __span[__end] = __arg{a}_0;\n");
                        body.Append("}\n");
                    }
                }
                body.Append("return __list;");
                break;
        }
        helper = $"internal static {returnType} Query{id}({string.Join(", ", parameters)})\n{{\n{body}\n}}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = "Select over a collection of the project, then Append and Prepend, answered as the Select iterator and the Append iterator answer it";
        return true;
    }
}
