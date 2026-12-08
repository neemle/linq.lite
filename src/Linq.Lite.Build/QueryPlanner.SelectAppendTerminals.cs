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
    // The Select iterator's own answers (IListSelectIterator reads the collection through Count and the indexer, IEnumerableSelectIterator through its enumerator; both apply the selectors to the elements they hand out only).
    private static string SelectView(bool isList, string sourceElement, string element, string collectionType, Func<string, string> chain)
    {
        var text = new StringBuilder();
        if (isList)
        {
            text.Append($"global::System.Collections.Generic.IList<{sourceElement}> __list = __source;\n");
            text.Append($"bool SFirst(out {element} v) {{ if (__list.Count != 0) {{ v = {chain("__list[0]")}; return true; }} v = default!; return false; }}\n");
            text.Append($"bool SLast(out {element} v) {{ int len = __list.Count; if (len != 0) {{ v = {chain("__list[len - 1]")}; return true; }} v = default!; return false; }}\n");
            text.Append($"bool SAt(int index, out {element} v) {{ if ((uint)index < (uint)__list.Count) {{ v = {chain("__list[index]")}; return true; }} v = default!; return false; }}\n");
            text.Append($"bool SContains({element} value) {{ int count = __list.Count; for (int i = 0; i < count; i++) {{ if (global::System.Collections.Generic.EqualityComparer<{element}>.Default.Equals({chain("__list[i]")}, value)) return true; }} return false; }}\n");
        }
        else
        {
            var enumerable = $"((global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source)";
            text.Append($"bool SFirst(out {element} v) {{ foreach (var x in {enumerable}) {{ v = {chain("x")}; return true; }} v = default!; return false; }}\n");
            text.Append($"bool SLast(out {element} v) {{ using var e = {enumerable}.GetEnumerator(); if (e.MoveNext()) {{ var last = e.Current; while (e.MoveNext()) last = e.Current; v = {chain("last")}; return true; }} v = default!; return false; }}\n");
            text.Append($"bool SAt(int index, out {element} v) {{ if (index >= 0) {{ foreach (var x in {enumerable}) {{ if (index == 0) {{ v = {chain("x")}; return true; }} index--; }} }} v = default!; return false; }}\n");
            text.Append($"bool SContains({element} value) {{ foreach (var x in {enumerable}) {{ if (global::System.Collections.Generic.EqualityComparer<{element}>.Default.Equals({chain("x")}, value)) return true; }} return false; }}\n");
        }
        return text.ToString();
    }

    private static bool TryRewriteSelectAppendTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, ITypeSymbol sourceType, SemanticModel model, int id, bool longCount, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        var terminalStep = steps[^1];
        var terminal = longCount ? "Count" : terminalStep.Method.Name;
        if (longCount || terminal is not ("ToArray" or "ToList" or "Count" or "First" or "FirstOrDefault" or "Last" or "LastOrDefault" or "ElementAt" or "ElementAtOrDefault" or "Any" or "Contains") || steps.Count < 3 || !(IsUserSealedCollection(sourceType) || IsListType(sourceType) && terminal != "Count") || !PlainType(sourceType)) return false;
        var selects = steps.TakeWhile(s => s.Method.Name == "Select").Count();
        var run = steps.Count - 1 - selects;
        if (selects < 1 || run < 1) return false;
        if (steps.Skip(selects).Take(run).Any(s => s.Method.Name is not ("Append" or "Prepend") || s.Args.Count != 1 || s.Args[0].NameColon != null || s.Parameters.Length != 1)) return false;
        if (steps.Take(selects).Any(s => s.Args.Count != 1 || s.Args[0].NameColon != null || s.Parameters.Length != 1 || s.Parameters[0].Type is not INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 } || !PlainType(s.Output))) return false;
        var indexed = terminal is "ElementAt" or "ElementAtOrDefault";
        var valued = terminal == "Contains";
        if (terminalStep.Args.Count != (indexed || valued ? 1 : 0) || terminalStep.Args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
        if (indexed && (terminalStep.Parameters.Length != 1 || terminalStep.Parameters[0].Type.SpecialType != SpecialType.System_Int32)) return false;
        if (valued && (terminalStep.Parameters.Length != 1 || !SymbolEqualityComparer.Default.Equals(terminalStep.Parameters[0].Type, steps[selects - 1].Output))) return false;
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
        if (indexed || valued) { parameters.Add($"{TypeName(terminalStep.Parameters[0].Type)} __arg{steps.Count - 1}_0"); arguments.Add(terminalStep.Args[0].Expression.ToString()); }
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
            case "First" or "FirstOrDefault" or "Last" or "LastOrDefault" or "ElementAt" or "ElementAtOrDefault" or "Any" or "Contains":
                returnType = terminal is "Any" or "Contains" ? "bool" : element;
                body.Append(SelectView(isList, sourceElement, element, collectionType, Chain));
                var arg = $"__arg{steps.Count - 1}_0";
                var notFound = terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : "return default!;";
                var noElements = terminal == "First" ? "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");" : "return default!;";
                // The logical sequence: the prepended items (latest first), the source through the Select iterator's enumerator, the appended items in call order.
                string Walk(Func<string, string> visit)
                {
                    var text = new StringBuilder();
                    foreach (var pr in prepends) text.Append(visit($"__arg{pr}_0")).Append('\n');
                    text.Append($"foreach (var __x in (global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source) {{ var __w = {Chain("__x")}; {visit("__w")} }}\n");
                    foreach (var ap in appends) text.Append(visit($"__arg{ap}_0")).Append('\n');
                    return text.ToString();
                }
                var appending = one && appends.Count == 1;
                var item = $"__arg{appendSteps[0]}_0";
                switch (terminal)
                {
                    case "First" or "FirstOrDefault":
                        if (appending) body.Append($"if (SFirst(out var __v)) return __v; return {item};");
                        else if (one) body.Append($"return {item};");
                        else body.Append(Walk(v => $"return {v};")).Append("return default!;");
                        break;
                    case "Last" or "LastOrDefault":
                        if (appending) body.Append($"return {item};");
                        else if (one) body.Append($"if (SLast(out var __v)) return __v; return {item};");
                        else body.Append($"{element} __r = default!;\n").Append(Walk(v => $"__r = {v};")).Append("return __r;");
                        break;
                    case "ElementAt" or "ElementAtOrDefault":
                        if (one && !appending) body.Append($"int __i = {arg}; if (__i == 0) return {item}; __i = unchecked(__i - 1); if (SAt(__i, out var __v)) return __v; {notFound}");
                        else
                        {
                            if (appending) body.Append($"if ({arg} == 0) {{ if (SFirst(out var __v)) return __v; return {item}; }}\n");
                            body.Append($"if ({arg} >= 0) {{\nint __i = {arg};\n").Append(Walk(v => $"if (__i == 0) return {v}; __i--;")).Append($"}}\n{notFound}");
                        }
                        break;
                    case "Any":
                        // GetCount(onlyIfCheap: true) is the collection's count plus the items for a Select over an IList (the answer is true), otherwise the Append iterator's TryGetFirst, which is found at the item at the latest.
                        if (isList) body.Append($"_ = (({collectionType})__source).Count; return true;");
                        else if (appending) body.Append("SFirst(out _); return true;");
                        else if (one) body.Append("return true;");
                        else body.Append(Walk(_ => "return true;")).Append("return true;");
                        break;
                    default:
                        // Contains: the items (the appended ones latest first, then the prepended ones latest first), then the Select iterator's own Contains.
                        foreach (var i in appends.AsEnumerable().Reverse().Concat(prepends)) body.Append($"if (global::System.Collections.Generic.EqualityComparer<{element}>.Default.Equals(__arg{i}_0, {arg})) return true;\n");
                        body.Append($"return SContains({arg});");
                        break;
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
