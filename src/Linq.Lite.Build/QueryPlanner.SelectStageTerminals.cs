using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq Select.SpeedOpt.cs (IEnumerableSelectIterator, IListSelectIterator: ToArray, ToList, GetCount, TryGetFirst, TryGetLast), DefaultIfEmpty.SpeedOpt.cs (DefaultIfEmptyIterator: ToArray,
// ToList, GetCount, TryGetFirst, TryGetLast) and Concat.SpeedOpt.cs (Concat2Iterator.ToArray, GetCount, ConcatIterator.ToList); MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// Select calls over a sealed collection of the project (or a List<T>), then one DefaultIfEmpty (only over a sealed collection that is no IList<T>), or one Concat of an array or a List<T>, directly before a terminal. The Select iterator is IListSelectIterator over an IList<T>
// (the count is the collection's Count and ToArray, ToList and the picks read it through the indexer) and IEnumerableSelectIterator over any other collection (everything enumerates). DefaultIfEmpty asks that iterator for its
// array, list, count, first or last element and adds the default when it found none; Concat asks it for its cheap count (only the IList one has it) and enumerates it, and returns the Select iterator itself when the operand is an empty array.
internal static partial class QueryPlanner
{
    private static bool TryRewriteSelectStageTerminal(IReadOnlyList<Step> steps, ExpressionSyntax cursor, ITypeSymbol sourceType, SemanticModel model, int id, bool longCount, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        var terminalStep = steps[^1];
        var terminal = longCount ? "Count" : terminalStep.Method.Name;
        if (longCount || steps.Count < 3 || terminalStep.Args.Count != 0 && terminal is not ("First" or "FirstOrDefault" or "Last" or "LastOrDefault") || !(IsUserSealedCollection(sourceType) || IsListType(sourceType)) || !PlainType(sourceType)) return false;
        var selects = steps.TakeWhile(s => s.Method.Name == "Select").Count();
        if (selects < 1 || steps.Count - 1 - selects != 1) return false;
        var stage = steps[selects];
        var isDefault = stage.Method.Name == "DefaultIfEmpty";
        var isConcat = stage.Method.Name == "Concat";
        if (!isDefault && !isConcat) return false;
        // Over a List<T> and a sealed IList<T> the DefaultIfEmpty after Select calls is the typed plan's (src/Core/Rules/DefaultIfEmptyAnswers.cs); only a sealed collection that is no IList<T> is left here.
        if (isDefault && (IsListType(sourceType) || IsUserSealedListCollection(sourceType) || terminal is not ("ToArray" or "ToList" or "Count" or "First" or "FirstOrDefault" or "Last" or "LastOrDefault") || stage.Args.Count > 1 || stage.Args.Count == 1 && (stage.Args[0].NameColon != null || stage.Parameters.Length != 1))) return false;
        if (isConcat && (terminal is not ("ToArray" or "ToList" or "Count") || stage.Args.Count != 1 || stage.Args[0].NameColon != null || stage.Parameters.Length != 1)) return false;
        if (terminal is "First" or "FirstOrDefault" or "Last" or "LastOrDefault" && terminalStep.Args.Count != 0) return false;
        if (steps.Take(selects).Any(s => s.Args.Count != 1 || s.Args[0].NameColon != null || s.Parameters.Length != 1 || s.Parameters[0].Type is not INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 } || !PlainType(s.Output))) return false;
        string TypeName(ITypeSymbol type) => type.ToDisplayString(TypeFormat);
        var sourceElement = TypeName(steps[0].Input);
        var element = TypeName(steps[selects - 1].Output);
        var isList = IsUserSealedListCollection(sourceType) || IsListType(sourceType);
        var parameters = new List<string> { $"{TypeName(sourceType)} __source" };
        var arguments = new List<string> { SourceText(cursor) };
        for (var i = 0; i < selects; i++) { parameters.Add($"{TypeName(steps[i].Parameters[0].Type)} __arg{i}_0"); arguments.Add(steps[i].Args[0].Expression.ToString()); }
        ITypeSymbol? operandType = null;
        if (isConcat)
        {
            operandType = model.GetTypeInfo(stage.Args[0].Expression).Type;
            if (operandType == null || !(operandType is IArrayTypeSymbol { Rank: 1 } || IsListType(operandType)) || !PlainType(operandType)) return false;
            var operandElement = operandType is IArrayTypeSymbol array ? array.ElementType : ((INamedTypeSymbol)operandType).TypeArguments[0];
            if (!SymbolEqualityComparer.Default.Equals(operandElement, steps[selects - 1].Output)) return false;
            parameters.Add($"{TypeName(operandType)} __second"); arguments.Add(stage.Args[0].Expression.ToString());
        }
        else if (stage.Args.Count == 1) { parameters.Add($"{TypeName(stage.Parameters[0].Type)} __default"); arguments.Add(stage.Args[0].Expression.ToString()); }
        string Chain(string value) { var text = value; for (var i = 0; i < selects; i++) text = $"__arg{i}_0({text})"; return text; }
        var collectionType = $"global::System.Collections.Generic.ICollection<{sourceElement}>";
        var enumerable = $"((global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source)";
        var body = new StringBuilder("global::System.ArgumentNullException.ThrowIfNull(__source, \"source\");\n");
        for (var i = 0; i < selects; i++) body.Append($"global::System.ArgumentNullException.ThrowIfNull(__arg{i}_0, \"selector\");\n");
        if (isConcat) body.Append("global::System.ArgumentNullException.ThrowIfNull(__second, \"second\");\n");
        body.Append(SelectView(isList, sourceElement, element, collectionType, Chain));
        var listType = $"global::System.Collections.Generic.List<{element}>";
        // The Select iterator's own ToArray, ToList and Count.
        string SelectArray() => isList
            ? $"int __n = (({collectionType})__source).Count; {element}[] __a; if (__n == 0) __a = global::System.Array.Empty<{element}>(); else {{ __a = new {element}[__n]; for (int __i = 0; __i < __n; __i++) __a[__i] = {Chain("__list[__i]")}; }}"
            : $"var __b = new global::LinqLiteArrayBuilder<{element}>(); {element}[] __a; try {{ foreach (var __x in {enumerable}) __b.Add({Chain("__x")}); __a = __b.ToArray(); }} finally {{ __b.Dispose(); }}";
        string SelectList() => isList
            ? $"int __n = (({collectionType})__source).Count; var __l = new {listType}(__n); if (__n != 0) {{ global::System.Runtime.InteropServices.CollectionsMarshal.SetCount(__l, __n); var __span = global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan(__l); for (int __i = 0; __i < __span.Length; __i++) __span[__i] = {Chain("__list[__i]")}; }}"
            : $"var __b = new global::LinqLiteArrayBuilder<{element}>(); {listType} __l; try {{ foreach (var __x in {enumerable}) __b.Add({Chain("__x")}); __l = new {listType}(__b.ToArray()); }} finally {{ __b.Dispose(); }}";
        string SelectCount() => isList
            ? $"int __n = (({collectionType})__source).Count; for (int __i = 0; __i < __n; __i++) {{ {Chain("__list[__i]")}; }}"
            : $"int __n = 0; foreach (var __x in {enumerable}) {{ {Chain("__x")}; checked {{ __n++; }} }}";
        string returnType;
        if (isDefault)
        {
            var d = stage.Args.Count == 1 ? "__default" : "default!";
            switch (terminal)
            {
                case "ToArray":
                    returnType = element + "[]";
                    body.Append($"{SelectArray()} return __a.Length == 0 ? new {element}[] {{ {d} }} : __a;");
                    break;
                case "ToList":
                    returnType = listType;
                    body.Append($"{SelectList()} if (__l.Count == 0) __l.Add({d}); return __l;");
                    break;
                case "Count":
                    returnType = "int";
                    body.Append($"{SelectCount()} return __n == 0 ? 1 : __n;");
                    break;
                case "First" or "FirstOrDefault":
                    returnType = element;
                    body.Append($"if (SFirst(out var __v)) return __v; return {d};");
                    break;
                default:
                    returnType = element;
                    body.Append($"if (SLast(out var __v)) return __v; return {d};");
                    break;
            }
        }
        else
        {
            var secondIsArray = operandType is IArrayTypeSymbol;
            var secondCollection = $"global::System.Collections.Generic.ICollection<{element}> __sc = __second;";
            // An empty array operand is returned as it is by Concat, so the terminal runs on the Select iterator.
            switch (terminal)
            {
                case "ToArray":
                    returnType = element + "[]";
                    if (secondIsArray) body.Append($"if (__second.Length == 0) {{ {SelectArray()} return __a; }}\n");
                    body.Append($"{secondCollection}\nint __sn = __sc.Count; var __items = new global::LinqLiteArrayBuilder<{element}>();\ntry {{\nforeach (var __x in {enumerable}) __items.Add({Chain("__x")});\nvar __r = __items.ToArray(__sn); __sc.CopyTo(__r, __r.Length - __sn); return __r;\n}} finally {{ __items.Dispose(); }}");
                    break;
                case "ToList":
                    returnType = listType;
                    if (secondIsArray) body.Append($"if (__second.Length == 0) {{ {SelectList()} return __l; }}\n");
                    body.Append($"{secondCollection}\n{(isList ? $"int __fc = (({collectionType})__source).Count; var __list2 = new {listType}(checked(__fc + __sc.Count));" : $"var __list2 = new {listType}();")}\n");
                    body.Append($"foreach (var __x in {enumerable}) __list2.Add({Chain("__x")});\n__list2.AddRange(__second); return __list2;");
                    break;
                default:
                    returnType = "int";
                    if (secondIsArray) body.Append($"if (__second.Length == 0) {{ {SelectCount()} return __n; }}\n");
                    body.Append($"{secondCollection}\n");
                    // The Select over an IList has a cheap count (no selector runs); the other one is counted by enumerating it and running the selectors.
                    if (isList) body.Append("int __fc = ((global::System.Collections.Generic.ICollection<" + sourceElement + ">)__source).Count; return checked(__fc + __sc.Count);");
                    else body.Append($"{{ {SelectCount()} return checked(__n + __sc.Count); }}");
                    break;
            }
        }
        helper = $"internal static {returnType} Query{id}({string.Join(", ", parameters)})\n{{\n{body}\n}}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = "Select over a collection, then DefaultIfEmpty or Concat, answered as the Select iterator and the stage's iterator answer it";
        return true;
    }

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
}
