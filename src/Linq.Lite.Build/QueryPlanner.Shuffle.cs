using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Operators after Shuffle. Ported from dotnet/runtime v10.0.0 System.Linq Shuffle.cs and Shuffle.SpeedOpt.cs (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md):
//  - Count: ShuffleIterator.GetCount(onlyIfCheap: false) is `_source.Count()`, so the chain before Shuffle is counted as the BCL counts it (Shuffle is transparent).
//  - Any, First, FirstOrDefault, Last, LastOrDefault, ElementAt, ElementAtOrDefault: TryGetFirst, TryGetLast and TryGetElementAt(index) all end in TryGetElementAt: over a source that is an IList the element is
//    `list[Random.Shared.Next(0, count)]` when (uint)index < (uint)count; over a source that is an iterator without a cheap count (every Where iterator: GetCount(onlyIfCheap: true) is -1), or a
//    plain enumerable, a reservoir of one is sampled with SampleToList (NextInt64(i), then Random.Shared.Shuffle of the reservoir) and the element is found when index >= 0 && index < the number of elements read.
//  - Take(n) after Shuffle (with a source that has no cheap count) is ShuffleTakeIterator: ToArray, ToList and the element operators above sample a reservoir of n (SampleToList), the element operators with
//    `index < Math.Min(n, total)`; Count is `_source.Take(n).Count()`.
// The chain before Shuffle is planned as a ToList (the sampling reads it to its end, and the reservoir is built from that list with the SampleToList enumerable path: same reads of the source in the same order,
// same Random.Shared calls). A negative or non-constant index and a Take count that is not a positive constant decide whether the source is read at all in the BCL, so they are not compiled.
internal static partial class QueryPlanner
{
    private sealed record SampleShape(InvocationExpressionSyntax Terminal, InvocationExpressionSyntax? Take, InvocationExpressionSyntax Shuffle);
    [ThreadStatic] private static SampleShape? sampling;

    private static IMethodSymbol? LinqCall(ExpressionSyntax expression, SemanticModel model) =>
        Unparenthesized(expression) is InvocationExpressionSyntax call && !IsOverridden(call) && model.GetSymbolInfo(call).Symbol is IMethodSymbol { ContainingType: { } type } method && IsLinq(method) && type.ToDisplayString() == "System.Linq.Enumerable" ? method : null;

    // Where iterators (and the operators the BCL builds as a Where iterator or as a plain compiler iterator) have no cheap count and are no IList: the Shuffle iterator samples them.
    private static bool NoCheapCount(ExpressionSyntax source, SemanticModel model)
    {
        if (LinqCall(source, model) is not { } method) return false;
        var call = (InvocationExpressionSyntax)Unparenthesized(source);
        if (method.Name is "Where" or "TakeWhile" or "SkipWhile") return true;
        // Select straight after a Where is the WhereSelect iterator, which has no cheap count either.
        return method.Name == "Select" && ReceiverOf(call, method) is { } inner && LinqCall(inner, model) is { Name: "Where" };
    }

    private static bool Simple(ExpressionSyntax expression, SemanticModel model) =>
        model.GetConstantValue(expression).HasValue || Unparenthesized(expression) is IdentifierNameSyntax && model.GetSymbolInfo(expression).Symbol is ILocalSymbol or IParameterSymbol;

    // null: not a Shuffle terminal shape. true/false: planned or declined (reason set).
    private static bool? TryRewriteShuffleTerminal(InvocationExpressionSyntax root, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = "unsupported query shape or overload";
        if (IsOverridden(root) || LinqCall(root, model) is not { } terminal) return null;
        var name = terminal.Name;
        if (name is not ("Count" or "Any" or "First" or "FirstOrDefault" or "Last" or "LastOrDefault" or "ElementAt" or "ElementAtOrDefault" or "ToArray" or "ToList")) return null;
        var reduced = terminal.ReducedFrom != null;
        var elementAt = name.StartsWith("ElementAt", StringComparison.Ordinal);
        if (root.ArgumentList.Arguments.Count != (reduced ? 0 : 1) + (elementAt ? 1 : 0)) return null;
        if (elementAt && terminal.Parameters[^1].Type.SpecialType != SpecialType.System_Int32) return null;
        if (ReceiverOf(root, terminal) is not { } received) return null;
        var cursor = Unparenthesized(received);
        InvocationExpressionSyntax? take = null;
        if (LinqCall(cursor, model) is { Name: "Take" } takeMethod && takeMethod.Parameters[^1].Type.SpecialType == SpecialType.System_Int32 && cursor is InvocationExpressionSyntax takeCall && ReceiverOf(takeCall, takeMethod) is { } afterTake)
        { take = takeCall; cursor = Unparenthesized(afterTake); }
        if (LinqCall(cursor, model) is not { Name: "Shuffle" } shuffleMethod || cursor is not InvocationExpressionSyntax shuffle || ReceiverOf(shuffle, shuffleMethod) is not { } upstreamReceived) return null;
        if (name is "ToArray" or "ToList" && take == null) return null; // Shuffle().ToArray() and ToList(): the existing plan
        var upstream = Unparenthesized(upstreamReceived);
        while (upstream is InvocationExpressionSyntax asEnumerable && !IsOverridden(asEnumerable) && model.GetSymbolInfo(asEnumerable).Symbol is IMethodSymbol { Name: "AsEnumerable" } transparent && IsLinq(transparent) && ReceiverOf(asEnumerable, transparent) is { } inner) upstream = Unparenthesized(inner);
        var sampled = NoCheapCount(upstream, model);

        if (name == "Count")
        {
            if (take != null && !sampled) { reason = "Count after Shuffle().Take(n): the BCL asks the source for its count and takes the Take branch by it (TryGetNonEnumeratedCount), which is the cheap count of the source iterator; only sources without one (Where) are compiled"; return false; }
            transparentShuffle = shuffle;
            try { return TryRewriteCore(root, model, id, out replacement, out helper, out reason); }
            finally { transparentShuffle = null; }
        }

        var takeCount = 0;
        if (take != null)
        {
            if (!sampled) { reason = "Take after Shuffle: the BCL takes the count of the source (TryGetNonEnumeratedCount) to choose between the shuffle iterator and its Take iterator; only sources without a cheap count (Where) are compiled"; return false; }
            if (take.ArgumentList.Arguments.Count == 0 || model.GetConstantValue(take.ArgumentList.Arguments[^1].Expression) is not { HasValue: true, Value: int n } || n <= 0)
            { reason = "Take(n) after Shuffle with an n that is not a positive constant: n <= 0 returns the empty array without the source being read (Take.cs)"; return false; }
            takeCount = n;
        }
        var index = 0;
        if (elementAt)
        {
            var indexExpression = root.ArgumentList.Arguments[^1].Expression;
            var indexValue = model.GetConstantValue(indexExpression);
            if (sampled)
            {
                if (indexValue.Value is not int constant || constant < 0) { reason = "ElementAt after Shuffle with an index that is not a non-negative constant: a negative index returns before the source is read (ShuffleIterator.TryGetElementAt)"; return false; }
                index = constant;
            }
        }

        if (sampled)
        {
            var shape = new SampleShape(root, take, shuffle);
            sampling = shape; transparentShuffle = shuffle;
            try { if (!TryRewriteCore(root, model, id, out replacement, out helper, out reason)) return false; }
            finally { sampling = null; transparentShuffle = null; }
            var list = "global::System.Collections.Generic.List<T>";
            var takeText = take != null ? takeCount.ToString(System.Globalization.CultureInfo.InvariantCulture) : "1";
            var limit = take != null ? $"global::System.Math.Min({takeText}, __total)" : "__total";
            var reservoir = $"internal static {list} Reservoir{id}<T>({list} __source, int __take, out long __total)\n{{\n" +
                $"    {list} __reservoir = null; __total = 0;\n" +
                "    if (__source.Count > 0)\n    {\n" +
                "        int __k = 1;\n" +
                $"        __reservoir = new {list}(global::System.Math.Min(__take, 4)) {{ __source[0] }};\n" +
                "        while (__reservoir.Count < __take)\n        {\n" +
                "            if (__k == __source.Count) { __total = __reservoir.Count; goto ReturnReservoir; }\n" +
                "            __reservoir.Add(__source[__k++]);\n        }\n" +
                "        long __i = __take;\n" +
                "        while (__k < __source.Count)\n        {\n" +
                "            __i++;\n            long __r = global::System.Random.Shared.NextInt64(__i);\n" +
                "            if (__r < __take) __reservoir[(int)__r] = __source[__k];\n            __k++;\n        }\n" +
                "        __total = __i;\n    }\n" +
                "ReturnReservoir:\n" +
                "    if ((object)__reservoir != null) global::System.Random.Shared.Shuffle(global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan(__reservoir));\n" +
                "    return __reservoir;\n}";
            string wrapper;
            switch (name)
            {
                case "ToArray": wrapper = $"internal static T[] Sampled{id}<T>({list} __list) {{ var __sample = Reservoir{id}(__list, {takeText}, out _); return __sample != null ? __sample.ToArray() : global::System.Array.Empty<T>(); }}"; break;
                case "ToList": wrapper = $"internal static {list} Sampled{id}<T>({list} __list) {{ return Reservoir{id}(__list, {takeText}, out _) ?? new {list}(); }}"; break;
                case "Any": wrapper = $"internal static bool Sampled{id}<T>({list} __list) {{ return Reservoir{id}(__list, 1, out _) != null; }}"; break;
                case "First" or "Last": wrapper = $"internal static T Sampled{id}<T>({list} __list) {{ var __sample = Reservoir{id}(__list, 1, out var __total); if (__sample != null && 0 < {limit}) return __sample[0]; throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); }}"; break;
                case "FirstOrDefault" or "LastOrDefault": wrapper = $"internal static T Sampled{id}<T>({list} __list) {{ var __sample = Reservoir{id}(__list, 1, out var __total); if (__sample != null && 0 < {limit}) return __sample[0]; return default!; }}"; break;
                case "ElementAt": wrapper = $"internal static T Sampled{id}<T>({list} __list) {{ var __sample = Reservoir{id}(__list, 1, out var __total); if (__sample != null && {index} < {limit}) return __sample[0]; throw new global::System.ArgumentOutOfRangeException(\"index\"); }}"; break;
                default: wrapper = $"internal static T Sampled{id}<T>({list} __list) {{ var __sample = Reservoir{id}(__list, 1, out var __total); if (__sample != null && {index} < {limit}) return __sample[0]; return default!; }}"; break;
            }
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Sampled{id}({replacement})");
            helper = helper + "\n" + reservoir + "\n" + wrapper;
            reason = "Shuffle sampled as the BCL shuffle iterator does (SampleToList reservoir over the chain)";
            return true;
        }

        // A source that is an array or a List<T> (an IList, never an iterator): `list[Random.Shared.Next(0, count)]` when (uint)index < (uint)count.
        var sourceType = model.GetTypeInfo(upstream).Type;
        if (LinqCall(upstream, model) != null || sourceType == null || !(sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType)) || name is "ToArray" or "ToList")
        {
            reason = $"{name} after Shuffle: the BCL reads the count and one element of the source iterator itself (Iterator.GetCount(onlyIfCheap) and TryGetElementAt of the iterator it is given), which depends on the iterator; only sources that are arrays or lists, or end in Where, are compiled";
            return false;
        }
        if (!UsableType(sourceType)) return false;
        ITypeSymbol element = terminal.TypeArguments[0];
        string pickIndex = "0";
        if (elementAt)
        {
            if (!Simple(root.ArgumentList.Arguments[^1].Expression, model)) { reason = "ElementAt after Shuffle with an index that is not a constant, a local or a parameter: the index is read after the Shuffle call refused a null source"; return false; }
            pickIndex = "__index";
        }
        var typeName = element.ToDisplayString(TypeFormat);
        var listType = $"global::System.Collections.Generic.IList<{typeName}>";
        var parameters = $"{listType} __list" + (elementAt ? ", int __index" : "");
        var pick = $"__list[global::System.Random.Shared.Next(0, __count)]";
        var body = $"global::System.ArgumentNullException.ThrowIfNull(__list, \"source\"); ";
        string text;
        switch (name)
        {
            case "Any": text = $"internal static bool Picked{id}({parameters}) {{ {body}return __list.Count != 0; }}"; break;
            case "First" or "Last": text = $"internal static {typeName} Picked{id}({parameters}) {{ {body}int __count = __list.Count; if ((uint)0 < (uint)__count) return {pick}; throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); }}"; break;
            case "FirstOrDefault" or "LastOrDefault": text = $"internal static {typeName} Picked{id}({parameters}) {{ {body}int __count = __list.Count; if ((uint)0 < (uint)__count) return {pick}; return default!; }}"; break;
            case "ElementAt": text = $"internal static {typeName} Picked{id}({parameters}) {{ {body}int __count = __list.Count; if ((uint){pickIndex} < (uint)__count) return {pick}; throw new global::System.ArgumentOutOfRangeException(\"index\"); }}"; break;
            default: text = $"internal static {typeName} Picked{id}({parameters}) {{ {body}int __count = __list.Count; if ((uint){pickIndex} < (uint)__count) return {pick}; return default!; }}"; break;
        }
        helper = text;
        reason = "Shuffle over an array or list answered as the BCL shuffle iterator does (random index into the IList)";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Picked{id}({upstream}{(elementAt ? ", " + root.ArgumentList.Arguments[^1].Expression : "")})");
        return true;
    }
}
