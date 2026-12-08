using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0, System.Linq Skip.cs, Take.cs, Skip.SpeedOpt.cs, Take.SpeedOpt.cs, SkipTake.SpeedOpt.cs (IListSkipTakeIterator) and Select.SpeedOpt.cs (IListSkipTakeSelectIterator),
// with the terminals that the BCL answers from those iterators (First.cs, Last.cs, ElementAt.cs, Single.cs, Count.cs, AnyAll.cs, ToArray.cs, ToCollection.cs); MIT, (c) .NET Foundation and Contributors, see THIRD-PARTY-NOTICES.md.
//
// Skip, Take and Select over a List<T> (batch 31). A leading run of Skip, Take and Select calls that starts with a Skip or a Take is, in the BCL, ONE partition iterator over the source seen as an IList<T>:
// a window [min, max] of indexes that is merged step by step (Skip.cs, Take.cs, IListSkipTakeIterator.Skip and .Take, with the same unchecked int arithmetic and unsigned comparisons; a window that becomes empty is
// the empty array, which no later step ever asks for anything), and a Select inside the run only composes onto the window (IListSkipTakeSelectIterator), so a skipped element is never selected. The iterator reads
// the source through the IList<T> interface and never looks at the List's version: every MoveNext asks the source for its Count again and reads the element by index, so a list that grows or shrinks during the
// query is seen as it is, and a List subclass that re-implements IList<T> is called through that implementation. The code generated here does exactly that: the window is computed when the query starts,
// the loop condition of the fused loop (QueryPlanner) is the BCL's MoveNext condition, and the terminals the BCL answers from the partition iterator (Count and Any from the count, First, Last, ElementAt
// from the window, ToArray and ToList by one Count and a fill) are emitted below with the source's reads in the BCL's order and number.
internal static partial class QueryPlanner
{
    // The static type is List<T> or a class derived from it: the BCL takes the IList<T> path for every such object. (For an IList<T> or IEnumerable<T> typed source the run-time object may be a private System.Linq
    // iterator whose own Skip and Take overrides merge their window with the new one, which generated code cannot reproduce without knowing it.)
    // OfType<T> to a reference type over a source whose static type is a non-generic collection (IEnumerable, ArrayList, ...), as the first stage. OfType.cs (v10.0.0): `default(TResult) is not null && source is IEnumerable<TResult>`
    // is the only shortcut, and it is for value types, so a reference-type OfType is always OfTypeIterator: it takes the non-generic enumerator with IEnumerable.GetEnumerator, skips what is not a TResult and
    // disposes the enumerator when it is IDisposable (what foreach over IEnumerable does).
    private static bool NonGenericOfType(Step step, ITypeSymbol sourceType, SemanticModel model) =>
        step.Method.Name == "OfType" && step.Args.Count == 0 && step.Output is { IsReferenceType: true, TypeKind: not TypeKind.TypeParameter }
        && sourceType is { IsReferenceType: true, TypeKind: not (TypeKind.Array or TypeKind.TypeParameter) }
        && (sourceType.ToDisplayString() == "System.Collections.IEnumerable" || sourceType.AllInterfaces.Any(t => t.ToDisplayString() == "System.Collections.IEnumerable"));

    // A sealed class of the project that implements IList<T> and is no List<T>: no BCL iterator can be that object and it cannot be a subclass, so the BCL takes the IList<T> partition path (SpeedOptimizedSkipIterator,
    // SpeedOptimizedTakeIterator), and it reads the source through the interface members exactly as it does a List<T>.
    private static bool IsUserSealedIList(ITypeSymbol? type) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Class, IsSealed: true } named && named.Locations.Any(l => l.IsInSource) && !IsListType(named)
        && named.AllInterfaces.Any(i => i.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.IList<T>");
    // A sealed class of the project that implements ICollection<T> (and maybe IList<T>) and is no List<T>: its run-time type is that class, so no BCL iterator can be the object and the BCL reads it through ICollection<T> (Count, CopyTo, Contains)
    // and, when it is an IList<T>, through the indexer. Terminals that only need the collection interface are ported for it; the ones that need the list are, only if it is one.
    private static bool IsUserSealedCollection(ITypeSymbol? type) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Class, IsSealed: true } named && named.Locations.Any(l => l.IsInSource) && !IsListType(named)
        && named.AllInterfaces.Any(i => i.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.ICollection<T>");
    private static bool IsUserSealedListCollection(ITypeSymbol? type) => IsUserSealedCollection(type) && type!.AllInterfaces.Any(i => i.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.IList<T>");
    private static bool IsListLike(ITypeSymbol? type) => IsListType(type) || IsUserSealedIList(type);

    private static bool IsListType(ITypeSymbol? type)
    {
        for (var current = type as INamedTypeSymbol; current != null; current = current.BaseType)
            if (current.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>") return true;
        return false;
    }

    // A class (not an interface, not a struct) that implements IList<T> and is no List<T>: the BCL takes the same IList<T> path for it, and every read goes through the interface, as in the generated partition. The object cannot be one of the private
    // System.Linq iterators that are IList<T> themselves, because those are not nameable types.
    private static bool IsIListClass(ITypeSymbol? type) =>
        type is INamedTypeSymbol { TypeKind: TypeKind.Class, IsAnonymousType: false } named && !IsListType(type) && named.AllInterfaces.Any(i => i.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.IList<T>");
    private static bool IsPartitionList(ITypeSymbol? type) => IsListType(type) || IsIListClass(type);

    // A Skip or Take with an int count, or a Select with a one-parameter selector: the steps of the partition run.
    private static bool IsIntWindowStep(Step x) => x.Method.Name is "Skip" or "Take" && x.Args.Count == 1 && x.Args[0].NameColon == null && x.Parameters.Length == 1 && x.Parameters[0].Type.SpecialType == SpecialType.System_Int32;

    // Skip and Take with int counts, then Select calls with a one-parameter selector (at least one window step in front): the run the BCL makes an IList skip-take (Select) iterator of.
    private static bool IsWindowSelectLead(IReadOnlyList<Step> steps, int count)
    {
        var w = 0;
        while (w < count && IsIntWindowStep(steps[w])) w++;
        if (w == 0) return false;
        for (var i = w; i < count; i++)
            if (!(steps[i].Method.Name == "Select" && steps[i].Args.Count == 1 && steps[i].Args[0].NameColon == null && steps[i].Parameters.Length == 1 && steps[i].Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 })) return false;
        return true;
    }

    private static bool IsPartitionStep(Step step) =>
        step.Method.Name is "Skip" or "Take" or "TakeLast"
            ? step.Args.Count == 1 && step.Args[0].NameColon == null && step.Parameters.Length == 1 && step.Parameters[0].Type.SpecialType == SpecialType.System_Int32
            : step.Method.Name == "Select" && step.Args.Count == 1 && step.Args[0].NameColon == null && step.Parameters.Length == 1 && step.Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 };

    private static readonly string[] PartitionTerminals = ["ToArray", "ToList", "Count", "Any", "First", "FirstOrDefault", "Last", "LastOrDefault", "ElementAt", "ElementAtOrDefault", "Single", "SingleOrDefault", "ToDictionary"];

    // The statements that merge the steps of the run into the window (the BCL merges them when the chain is built, which is when the query is evaluated here).
    // pmin, pmax: the first and last index of the window (pmax is int.MaxValue when there is no Take); pempty: the run produced the empty array.
    private static string PartitionWindow(IReadOnlyList<Step> steps, int runLength)
    {
        var window = new StringBuilder("int __pmin = 0, __pmax = int.MaxValue; bool __pempty = false;\n");
        var first = true;
        for (var i = 0; i < runLength; i++)
        {
            var name = steps[i].Method.Name;
            if (name == "Select") continue;
            var count = $"__arg{i}_0";
            if (name == "TakeLast")
            {
                // TakeLast.cs: a count of zero or less is the empty array; otherwise TakeRangeFromEndIterator reads the count of the source (TryGetNonEnumeratedCount: the Count of the list or array, or of the Select iterator over it, cheap
                // and without the selector) and takes the range [count - n, count) as the iterator's Take(end) followed by Skip(start): the window starts at count - n. Only as the first window step of the run.
                window.AppendLine($"if ({count} <= 0) __pempty = true; else __pmin = global::System.Math.Max(0, __plist.Count - {count});");
                first = false;
                continue;
            }
            if (name == "Skip")
                // Skip.cs: a count of zero or less skips nothing (the source of a first step is not an iterator, so it is wrapped; an iterator is returned as it is); IListSkipTakeIterator.Skip: the new first index, empty when it passes the last.
                window.AppendLine(first
                    ? $"__pmin = {count} <= 0 ? 0 : {count};"
                    : $"if (!__pempty && {count} > 0) {{ int __m{i} = unchecked(__pmin + {count}); if ((uint)__m{i} > (uint)__pmax) __pempty = true; else __pmin = __m{i}; }}");
            else
                // Take.cs: a count of zero or less is the empty array; IListSkipTakeIterator.Take: the new last index, the iterator itself when it does not shorten the window.
                window.AppendLine(first
                    ? $"if ({count} <= 0) __pempty = true; else __pmax = {count} - 1;"
                    : $"if ({count} <= 0) __pempty = true; else if (!__pempty) {{ int __x{i} = unchecked(__pmin + {count} - 1); if ((uint)__x{i} < (uint)__pmax) __pmax = __x{i}; }}");
            first = false;
        }
        return window.ToString();
    }

    private static bool PlainType(ITypeSymbol type) =>
        UsableType(type) && !type.IsAnonymousType && type is not ITypeParameterSymbol
        && (type is not IArrayTypeSymbol array || PlainType(array.ElementType))
        && (type is not INamedTypeSymbol named || named.TypeArguments.All(PlainType) && (named.ContainingType == null || PlainType(named.ContainingType)));

    // The run followed directly by a terminal the BCL answers from the partition iterator.
    private static bool TryRewriteListPartition(IReadOnlyList<Step> steps, int runLength, ExpressionSyntax cursor, ITypeSymbol sourceType, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        var terminalStep = steps[^1];
        var terminal = terminalStep.Method.Name;
        var indexed = terminal is "ElementAt" or "ElementAtOrDefault";
        if (terminal != "ToDictionary" && (terminalStep.Args.Count != (indexed ? 1 : 0) || indexed && (terminalStep.Args[0].NameColon != null || terminalStep.Parameters.Length != 1 || terminalStep.Parameters[0].Type.SpecialType != SpecialType.System_Int32)))
            return false; // a predicate, comparer or default value: the BCL enumerates, which the fused loop reproduces
        if (!PlainType(sourceType) || steps.Take(runLength).Any(s => !PlainType(s.Input) || !PlainType(s.Output)))
        { reason = "a type of the query is a type parameter, an anonymous type or not accessible: the Skip, Take and Select run is not compiled (BCL fallback)"; return false; }
        var projected = steps.Take(runLength).Any(s => s.Method.Name == "Select");
        if (projected && terminal is "Single" or "SingleOrDefault") { reason = string.Empty; return false; }
        string TypeName(ITypeSymbol type) => type.ToDisplayString(TypeFormat);
        var sourceElement = TypeName(steps[0].Input);
        var element = TypeName(steps[runLength - 1].Output);
        var inliner = new LambdaInliner(model, TypeName);
        var parameters = new List<string> { $"{TypeName(sourceType)} __source" };
        var arguments = new List<string> { SourceText(cursor) };
        var checks = new StringBuilder("global::System.ArgumentNullException.ThrowIfNull(__source, \"source\");\n");
        var captureParameters = new List<string>();
        var captureArguments = new List<string>();
        var inlinedCaptures = 0;
        for (var i = 0; i <= runLength; i++)
        {
            var step = steps[i == runLength ? steps.Count - 1 : i];
            if (i == runLength && !indexed) break;
            var argument = step.Args[0].Expression;
            var parameter = step.Parameters[0];
            if (step.Method.Name == "Select")
            {
                CountLambdaArgument();
                if (InlineLambdas && argument is LambdaExpressionSyntax lambda && parameter.Type is INamedTypeSymbol { DelegateInvokeMethod: { } invoke } && inliner.TryInline(lambda, invoke, $"__arg{i}_0") != null)
                {
                    CountLambdaInlined();
                    for (; inlinedCaptures < inliner.CapturedParameters.Count; inlinedCaptures++) { captureParameters.Add(inliner.CapturedParameters[inlinedCaptures].Parameter); captureArguments.Add(inliner.CapturedParameters[inlinedCaptures].Argument); }
                    continue;
                }
                checks.AppendLine($"global::System.ArgumentNullException.ThrowIfNull(__arg{i}_0, \"selector\");");
            }
            parameters.Add($"{TypeName(parameter.Type)} __arg{i}_0");
            arguments.Add(argument.ToString());
        }
        // ToDictionary (ToCollection.cs, v10.0.0): the BCL asks the source for its count without enumerating (TryGetNonEnumeratedCount: the count of the window, no selector of the run), returns the empty dictionary for a count of 0, sizes the table
        // with the count otherwise and adds the elements of the partition enumerator. The key (and element) selector and the comparer of the terminal are arguments of the helper.
        var dictionarySelectors = 0; var dictionaryComparerAt = -1;
        if (terminal == "ToDictionary")
        {
            (dictionarySelectors, dictionaryComparerAt) = DictionaryShape(terminalStep.Parameters);
            if (dictionarySelectors is not (1 or 2) || terminalStep.Parameters.Length != terminalStep.Args.Count || terminalStep.Args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
            if (!PlainType(terminalStep.Method.ReturnType) || !PlainType(terminalStep.Method.TypeArguments[1])) return false;
            for (var k = 0; k < terminalStep.Args.Count; k++)
            {
                var terminalArgument = terminalStep.Args[k].Expression;
                var terminalParameter = terminalStep.Parameters[k];
                if (k == dictionaryComparerAt)
                {
                    if (!(terminalArgument is IdentifierNameSyntax comparerName && model.GetSymbolInfo(comparerName).Symbol is ILocalSymbol or IParameterSymbol || IsNullOperand(terminalArgument) || IsFrameworkComparerMember(terminalArgument, model))) return false;
                    parameters.Add($"{TypeName(terminalParameter.Type)} __arg{runLength}_{k}");
                    arguments.Add(terminalArgument.ToString());
                    continue;
                }
                if (terminalParameter.Type is not INamedTypeSymbol { DelegateInvokeMethod: { } terminalInvoke }) return false;
                if (terminalArgument is not LambdaExpressionSyntax terminalLambda)
                {
                    // A delegate that is not a lambda: the BCL refuses a null one with the parameter's ArgumentNullException (after the source).
                    if (!DelegateOperand(terminalArgument, model)) return false;
                    checks.AppendLine($"global::System.ArgumentNullException.ThrowIfNull(__arg{runLength}_{k}, \"{terminalParameter.Name}\");");
                    parameters.Add($"{TypeName(terminalParameter.Type)} __arg{runLength}_{k}");
                    arguments.Add(terminalArgument.ToString());
                    continue;
                }
                CountLambdaArgument();
                if (InlineLambdas && inliner.TryInline(terminalLambda, terminalInvoke, $"__arg{runLength}_{k}") != null)
                {
                    CountLambdaInlined();
                    for (; inlinedCaptures < inliner.CapturedParameters.Count; inlinedCaptures++) { captureParameters.Add(inliner.CapturedParameters[inlinedCaptures].Parameter); captureArguments.Add(inliner.CapturedParameters[inlinedCaptures].Argument); }
                    continue;
                }
                parameters.Add($"{TypeName(terminalParameter.Type)} __arg{runLength}_{k}");
                arguments.Add(terminalArgument.ToString());
            }
        }
        parameters.AddRange(captureParameters);
        arguments.AddRange(captureArguments);
        var indexName = $"__arg{runLength}_0";
        // The element at a position of the source, through every selector of the run in order (one call each, as the combined selector of the BCL).
        string Element(string index)
        {
            var value = $"__plist[{index}]";
            for (var i = 0; i < runLength; i++) if (steps[i].Method.Name == "Select") value = $"__arg{i}_0({value})";
            return value;
        }
        const string Adjusted = "__Adjusted(__pmin, __pmax, __plist.Count)";
        var noElements = "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");";
        string ReturnType = terminal switch
        {
            "ToArray" => element + "[]",
            "ToList" => $"global::System.Collections.Generic.List<{element}>",
            "Count" => "int",
            "Any" => "bool",
            "ToDictionary" => TypeName(terminalStep.Method.ReturnType),
            _ => element,
        };
        var body = new StringBuilder(checks.ToString());
        body.AppendLine($"global::System.Collections.Generic.IList<{sourceElement}> __plist = __source;");
        body.AppendLine("static int __Adjusted(int min, int max, int count) => count <= min ? 0 : global::System.Math.Min(count - 1, max) - min + 1;");
        body.Append(PartitionWindow(steps, runLength));
        // The fill of the BCL (IListSkipTakeIterator.Fill): a list that is exactly a List<T> is copied as a span, anything else element by element through the indexer. The BCL's test is `source.GetType() == typeof(List<T>)`
        // (TryGetSpan, Enumerable.cs, v10.0.0). The generated code must hold no GetType call (the reflection gate scans the helper source), so the same exact-type test is made on the runtime type handles:
        // Type.GetTypeHandle(o) is o.GetType().TypeHandle without the Type object, and a List<T> subclass has another handle.
        string Fill(string destination) =>
            $"if (global::System.Type.GetTypeHandle(__plist).Equals(typeof(global::System.Collections.Generic.List<{sourceElement}>).TypeHandle)) global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan((global::System.Collections.Generic.List<{sourceElement}>)__plist).Slice(__pmin, __n).CopyTo({destination}); " +
            $"else for (int __i = 0, __s = __pmin; __i < __n; __i++, __s++) {destination}[__i] = __plist[__s];";
        switch (terminal)
        {
            case "ToArray" when !projected:
                body.AppendLine($"if (__pempty) return global::System.Array.Empty<{element}>(); int __n = {Adjusted}; if (__n == 0) return global::System.Array.Empty<{element}>(); var __array = new {element}[__n]; {Fill("__array")} return __array;");
                break;
            case "ToArray":
                body.AppendLine($"if (__pempty) return global::System.Array.Empty<{element}>(); int __n = {Adjusted}; if (__n == 0) return global::System.Array.Empty<{element}>(); var __array = new {element}[__n]; for (int __i = 0, __s = __pmin; __i < __n; __i++, __s++) __array[__i] = {Element("__s")}; return __array;");
                break;
            case "ToList" when !projected:
                body.AppendLine($"var __list = new global::System.Collections.Generic.List<{element}>(); if (__pempty) return __list; int __n = {Adjusted}; if (__n != 0) {{ global::System.Runtime.InteropServices.CollectionsMarshal.SetCount(__list, __n); var __span = global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan(__list); {Fill("__span")} }} return __list;");
                break;
            case "ToList":
                body.AppendLine($"if (__pempty) return new global::System.Collections.Generic.List<{element}>(); int __n = {Adjusted}; if (__n == 0) return new global::System.Collections.Generic.List<{element}>(); var __list = new global::System.Collections.Generic.List<{element}>(__n); global::System.Runtime.InteropServices.CollectionsMarshal.SetCount(__list, __n); var __span = global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan(__list); for (int __i = 0, __s = __pmin; __i < __n; __i++, __s++) __span[__i] = {Element("__s")}; return __list;");
                break;
            case "Count" when !projected:
                body.AppendLine($"if (__pempty) return 0; return {Adjusted};");
                break;
            case "Count":
                // GetCount(onlyIfCheap: false): the count first, then every selector once, over a range that was fixed by that count.
                body.AppendLine($"if (__pempty) return 0; int __n = {Adjusted}; int __end = __pmin + __n; for (int __i = __pmin; __i != __end; ++__i) {{ _ = {Element("__i")}; }} return __n;");
                break;
            case "Any":
                // A plain partition is an ICollection<T> (its Count), a projected one answers GetCount(onlyIfCheap: true): in both the count alone, no selector.
                body.AppendLine($"if (__pempty) return false; return {Adjusted} != 0;");
                break;
            case "First":
            case "FirstOrDefault":
                body.AppendLine($"if (!__pempty && __plist.Count > __pmin) return {Element("__pmin")}; " + (terminal == "First" ? noElements : "return default!;"));
                break;
            case "Last":
            case "LastOrDefault":
                body.AppendLine($"if (!__pempty) {{ int __last = __plist.Count - 1; if (__last >= __pmin) return {Element("global::System.Math.Min(__last, __pmax)")}; }} " + (terminal == "Last" ? noElements : "return default!;"));
                break;
            case "ElementAt" when !projected:
                // The partition iterator is an IList<T>, so ElementAt calls its indexer (a count read and a bounds check); the empty result is not a list, so it is the not-found exception.
                body.AppendLine($"if (__pempty) throw new global::System.ArgumentOutOfRangeException(\"index\"); if ((uint){indexName} >= (uint){Adjusted}) throw new global::System.ArgumentOutOfRangeException(\"index\"); return __plist[__pmin + {indexName}];");
                break;
            case "ElementAtOrDefault" when !projected:
                // list.Count, then the indexer, which reads the count of the source once more.
                body.AppendLine($"if (__pempty) return default!; if ((uint){indexName} < (uint){Adjusted}) {{ if ((uint){indexName} >= (uint){Adjusted}) throw new global::System.ArgumentOutOfRangeException(\"index\"); return __plist[__pmin + {indexName}]; }} return default!;");
                break;
            case "ElementAt" or "ElementAtOrDefault":
                // Iterator.TryGetElementAt of the projected partition; the empty result of an empty run is not an IList<T>: not found.
                body.AppendLine($"if (__pempty) {(terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : "return default!;")} " +
                    $"if ((uint){indexName} <= (uint)(__pmax - __pmin) && {indexName} < __plist.Count - __pmin) return {Element($"__pmin + {indexName}")}; " + (terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : "return default!;"));
                break;
            case "ToDictionary":
                {
                    var dictionaryType = TypeName(terminalStep.Method.ReturnType);
                    var keyType = TypeName(terminalStep.Method.TypeArguments[1]);
                    var comparerText = dictionaryComparerAt >= 0 ? $"__arg{runLength}_{dictionaryComparerAt}" : $"(global::System.Collections.Generic.IEqualityComparer<{keyType}>)null!";
                    var valueText = dictionarySelectors == 2 ? $"__arg{runLength}_1(__e)" : "__e";
                    body.AppendLine($"if (__pempty) return new {dictionaryType}({comparerText}); int __cap = {Adjusted}; if (__cap == 0) return new {dictionaryType}({comparerText}); var __d = new {dictionaryType}(__cap, {comparerText}); " +
                        $"for (int __i = __pmin; __i <= __pmax && __i < __plist.Count; __i++) {{ var __e = {Element("__i")}; __d.Add(__arg{runLength}_0(__e), {valueText}); }} return __d;");
                    break;
                }
            case "Single" or "SingleOrDefault":
                // TryGetSingle of an IList<T> (the plain partition is one): the count of the list, a single element through the indexer, otherwise more than one.
                body.AppendLine($"if (__pempty) {(terminal == "Single" ? noElements : "return default!;")} int __c = {Adjusted}; if (__c == 0) {(terminal == "Single" ? noElements : "return default!;")} " +
                    $"if (__c == 1) {{ if ((uint)0 >= (uint){Adjusted}) throw new global::System.ArgumentOutOfRangeException(\"index\"); return __plist[__pmin]; }} throw new global::System.InvalidOperationException(\"Sequence contains more than one element\");");
                break;
            default:
                reason = $"{terminal} is not answered from the partition iterator by this port";
                return false;
        }
        var declarations = string.Join(", ", parameters);
        helper = inliner.InsertInto($"internal static {ReturnType} Query{id}({declarations})\n{{\n{body}}}", id);
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = $"Skip, Take and Select over a List<T> as the BCL's partition iterator ({terminal} answered as the iterator answers it)";
        return true;
    }

    // The loop of a chain with one Append/Prepend run in the middle (AppendPrepend.cs, AppendPrependN: prepended items, then the source enumerated through GetEnumerator when they are used up, disposed when it ends,
    // then the appended items). The stages before the run see only the source's items (phase 1); every stage after it sees the merged item.
    // The window in front of the stage: a Take that has taken its count ends the phase of the source before the source is asked for another element.
    private static string MidRunHeaderGuarded(IReadOnlyList<Step> steps, int start, int end, string beforeOperations, string beforeCurrent, string mergedType, string sourceElement, bool upstream, string itemType, string secondType, string thirdType, bool arrayChunk = false, bool intSetUnion = false, bool arraySource = false)
    {
        var header = MidRunHeader(steps, start, end, beforeOperations, beforeCurrent, mergedType, sourceElement, upstream, itemType, secondType, thirdType, arrayChunk, intSetUnion, arraySource);
        var guard = string.Concat(steps.Take(start).Select((step, j) => step.Method.Name == "Take" ? $"__remaining{j} <= 0 || " : string.Empty));
        if (guard.Length != 0) header = header.Replace("!__en.MoveNext()", guard + "!__en.MoveNext()");
        if (!listWindowSource) return header;
        // SkipTake.SpeedOpt.cs (IListSkipTakeIterator.MoveNext): the window reads the list through its indexer while the index is below the list's current Count, so the list has no enumerator, no version and a change is seen.
        var source = $"((global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source).GetEnumerator()";
        var window = $"__window(__source).GetEnumerator()";
        return $"static global::System.Collections.Generic.IEnumerable<{sourceElement}> __window(global::System.Collections.Generic.List<{sourceElement}> __list) {{ for (int __wi = 0; __wi < __list.Count; __wi++) yield return __list[__wi]; }}\n" + header.Replace(source, window);
    }

    private static bool IsTripleZip(Step step) => step.Method.Name == "Zip" && step.Args.Count == 2 && step.Parameters.Length == 2 && step.Method.TypeArguments.Length == 3 && step.Parameters[1].Type.TypeKind != TypeKind.Delegate;

    private static string MidRunHeader(IReadOnlyList<Step> steps, int start, int end, string beforeOperations, string beforeCurrent, string mergedType, string sourceElement, bool upstream, string itemType, string secondType, string thirdType, bool arrayChunk = false, bool intSetUnion = false, bool arraySource = false)
    {
        var kind = steps[start].Method.Name;
        if (kind == "Chunk" && arrayChunk)
        {
            // Chunk.cs (ArrayChunkIterator, a compiler iterator over an array that is not empty): each chunk is the slice of the array that starts where the last one ended, copied into an array of its own
            // (ReadOnlySpan.ToArray), so the source has no enumerator and a chunk is exactly as long as the elements left allow.
            return $"global::System.Collections.Generic.IEnumerator<{sourceElement}> __en = null!; int __ci = 0;\ntry {{\nfor (;;) {{\n{itemType}[] __merged;\nif (__ci >= __source.Length) goto __end;\n__merged = new global::System.ReadOnlySpan<{itemType}>(__source, __ci, global::System.Math.Min(__chunkSize{start}, __source.Length - __ci)).ToArray(); __ci += __merged.Length;\n";
        }
        if (kind == "Chunk") mergedType = itemType + "[]";
        var header = new StringBuilder();
        header.AppendLine($"global::System.Collections.Generic.IEnumerator<{sourceElement}> __en = null!; int __ph = 0, __pn = 0;");
        if (kind is "Concat" or "Union" or "UnionBy") header.AppendLine($"global::System.Collections.Generic.IEnumerator<{mergedType}> __en2 = null!;");
        if (kind == "Zip") header.AppendLine($"global::System.Collections.Generic.IEnumerator<{secondType}> __en2 = null!;" + (thirdType.Length != 0 ? $" global::System.Collections.Generic.IEnumerator<{thirdType}> __en3 = null!;" : string.Empty));
        if (kind is "Union" or "UnionBy")
        {
            // Union.cs: one set over the first sequence and the operand (UnionIterator, UnionByIterator), the comparer of the call or none, created with DefaultInternalSetCapacity (7) as the BCL does (the same growth, the same allocation).
            var unionKey = kind == "Union" ? itemType : secondType;
            var comparer = kind == "Union" ? (steps[start].Args.Count == 2 ? $"__arg{start}_1" : "null!") : (steps[start].Args.Count == 3 ? $"__arg{start}_2" : "null!");
            // Over an int array and an int array operand, no comparer: the set is the bitmap set (the order of the result is the order of the sequences, the set only answers Add).
            header.AppendLine(intSetUnion ? $"var __set = global::LinqLiteIntSet.ForUnion(__source, (int[])__arg{start}_0);" : unionFillSet ? $"var __set = new global::System.Collections.Generic.HashSet<{unionKey}>((global::System.Collections.Generic.IEqualityComparer<{unionKey}>){comparer});" : $"var __set = new global::System.Collections.Generic.HashSet<{unionKey}>(7, (global::System.Collections.Generic.IEqualityComparer<{unionKey}>){comparer});");
        }
        if (kind == "Chunk") header.AppendLine($"{itemType}[] __chunk = null!; int __cn = 0; int __cap = global::System.Math.Min(__chunkSize{start}, 4);");
        header.AppendLine("try {");
        header.AppendLine("for (;;) {");
        header.AppendLine($"{mergedType} __merged;");
        // The stages before the stage take only the items of the source that pass them; an upstream iterator disposes the source enumerator when it ends, a source taken directly is held until the stage is done with it.
        var release = upstream ? "__en.Dispose(); __en = null!; " : string.Empty;
        if (kind == "DefaultIfEmpty")
        {
            // DefaultIfEmpty.cs: the enumerator is created by the first MoveNext; an empty source yields the default value and keeps the enumerator until the next MoveNext.
            var value = steps[start].Args.Count == 1 ? $"__arg{start}_0" : "default!";
            header.AppendLine($"if (__ph == 0) {{ __en = ((global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source).GetEnumerator(); __ph = 1; continue; }}");
            header.AppendLine("if (__ph == 1) {");
            header.AppendLine($"if (!__en.MoveNext()) {{ if (__pn != 0) goto __end; {release}__pn = 1; __ph = 2; __merged = {value}; }}");
            header.AppendLine("else {");
            header.AppendLine("var __item = __en.Current;");
            header.Append(beforeOperations);
            header.AppendLine($"__pn = 1; __merged = {beforeCurrent}; }} }}");
            header.AppendLine("else goto __end;");
            return header.ToString();
        }
        if (kind == "Chunk")
        {
            // Chunk.cs (EnumerableChunkIterator): the first element allocates min(size, 4), a full chunk is yielded at once (before the next MoveNext), the last partial chunk is trimmed and yielded when the source ends.
            var chunkElement = itemType;
            header.AppendLine($"if (__ph == 0) {{ __en = ((global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source).GetEnumerator(); __ph = 1; continue; }}");
            header.AppendLine("if (__ph == 1) {");
            header.AppendLine($"if (!__en.MoveNext()) {{ if (__cn == 0) goto __end; {release}global::System.Array.Resize(ref __chunk, __cn); __merged = __chunk; __cn = 0; __ph = 2; }}");
            header.AppendLine("else {");
            header.AppendLine("var __item = __en.Current;");
            header.Append(beforeOperations);
            header.AppendLine($"if (__cn == 0) __chunk = new {chunkElement}[__cap]; else if (__cn == __chunk.Length) {{ __cap = (int)global::System.Math.Min((uint)__chunkSize{start}, 2 * (uint)__chunk.Length); global::System.Array.Resize(ref __chunk, __cap); }}");
            header.AppendLine($"__chunk[__cn++] = {beforeCurrent}; if (__cn < __chunkSize{start}) goto __next; __merged = __chunk; __cn = 0; }} }}");
            header.AppendLine("else goto __end;");
            return header.ToString();
        }
        if (kind == "Zip")
        {
            // Zip.cs (ZipIterator): both enumerators are taken when the first MoveNext runs (the second before the first one's own when the first sequence is an iterator that enumerates lazily), the first is advanced, and only when it has
            // an item the second; either ending ends the sequence.
            var secondEnum = $"__en2 = ((global::System.Collections.Generic.IEnumerable<{secondType}>)__arg{start}_0).GetEnumerator();";
            var firstEnum = $"__en = ((global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source).GetEnumerator();";
            // The three-sequence overload (ZipIterator of Zip.cs with e3): all three enumerators at the first MoveNext in order, then e1.MoveNext() && e2.MoveNext() && e3.MoveNext().
            var triple = thirdType.Length != 0;
            var thirdEnum = triple ? $"__en3 = ((global::System.Collections.Generic.IEnumerable<{thirdType}>)__arg{start}_1).GetEnumerator();" : string.Empty;
            var selector = triple ? $"({beforeCurrent}, __en2.Current, __en3.Current)" : steps[start].Args.Count == 2 ? $"__arg{start}_1({beforeCurrent}, __en2.Current)" : $"({beforeCurrent}, __en2.Current)";
            header.AppendLine($"if (__ph == 0) {{ {(upstream ? secondEnum + " " + thirdEnum + " " + firstEnum : firstEnum + " " + secondEnum + " " + thirdEnum)} __ph = 1; continue; }}");
            header.AppendLine("if (!__en.MoveNext()) goto __end;");
            header.AppendLine("var __item = __en.Current;");
            header.Append(beforeOperations);
            header.AppendLine($"if (!__en2.MoveNext()) goto __end; {(triple ? "if (!__en3.MoveNext()) goto __end; " : string.Empty)}__merged = {selector};");
            return header.ToString();
        }
        if (kind is "Concat" or "Union" or "UnionBy")
        {
            // Concat.cs (Concat2Iterator, ConcatNIterator, ConcatIterator.MoveNext): the first sequence is enumerated, disposed when it ends, then each next operand in turn; every enumerator is created when the previous one is done.
            header.AppendLine($"if (__ph == 0) {{ __en = ((global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source).GetEnumerator(); __ph = 1; continue; }}");
            header.AppendLine("else if (__ph == 1) {");
            header.AppendLine("if (!__en.MoveNext()) { __en.Dispose(); __en = null!; __ph = 2; __pn = 0; continue; }");
            header.AppendLine("var __item = __en.Current;");
            header.Append(beforeOperations);
            header.AppendLine($"__merged = {beforeCurrent}; }}");
            if (kind == "Concat" && concatRangeSecond)
            {
                // ConcatIterator.ToList: AddRange of each operand, so the second one is added whole (the count and CopyTo of a collection, one growth) when the first is done.
                header.AppendLine($"else {{ __result.AddRange((global::System.Collections.Generic.IEnumerable<{mergedType}>)__arg{start}_0); goto __end; }}");
                return header.ToString();
            }
            header.AppendLine("else {");
            header.AppendLine("if (__en2 != null && __en2.MoveNext()) __merged = __en2.Current;");
            header.AppendLine("else { if (__en2 != null) { __en2.Dispose(); __en2 = null!; } switch (__pn++) {");
            for (var i = start; i < end; i++) header.AppendLine($"case {i - start}: __en2 = ((global::System.Collections.Generic.IEnumerable<{mergedType}>)__arg{i}_0).GetEnumerator(); break;");
            header.AppendLine("default: goto __end; } continue; } }");
            if (kind == "Union") header.AppendLine("if (!__set.Add(__merged)) goto __next;");
            if (kind == "UnionBy") header.AppendLine($"if (!__set.Add(__arg{start}_1(__merged))) goto __next;");
            return header.ToString();
        }
        var prepends = new List<string>();
        var appends = new List<string>();
        for (var i = start; i < end; i++)
            if (steps[i].Method.Name == "Prepend") prepends.Insert(0, $"__arg{i}_0"); else appends.Add($"__arg{i}_0");
        header.AppendLine("if (__ph == 0) { switch (__pn++) {");
        for (var k = 0; k < prepends.Count; k++) header.AppendLine($"case {k}: __merged = {prepends[k]}; break;");
        // The source is an array that is read directly (no stage before the run): the enumerator of an array reads the elements live, in order, and cannot fail, so the items are read by index (__pn counts them in phase 1)
        // and no enumerator is allocated; the items before it, the items after it and the stages behind the run are the same.
        if (arraySource && !upstream)
        {
            header.AppendLine("default: __ph = 1; __pn = 0; continue; } }");
            header.AppendLine("else if (__ph == 1) {");
            header.AppendLine("if (__pn >= __source.Length) { __ph = 2; __pn = 0; continue; }");
            header.AppendLine("var __item = __source[__pn++];");
        }
        else
        {
            header.AppendLine($"default: __ph = 1; __en = ((global::System.Collections.Generic.IEnumerable<{sourceElement}>)__source).GetEnumerator(); continue; }} }}");
            header.AppendLine("else if (__ph == 1) {");
            header.AppendLine("if (!__en.MoveNext()) { __en.Dispose(); __en = null!; __ph = 2; __pn = 0; continue; }");
            header.AppendLine("var __item = __en.Current;");
        }
        header.Append(beforeOperations);
        header.AppendLine($"__merged = {beforeCurrent}; }}");
        header.AppendLine("else { switch (__pn++) {");
        for (var k = 0; k < appends.Count; k++) header.AppendLine($"case {k}: __merged = {appends[k]}; break;");
        header.AppendLine("default: goto __end; } }");
        return header.ToString();
    }
}
