using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Ported from dotnet/runtime v10.0.0 System.Linq Cast.cs, Cast.SpeedOpt.cs and OfType.cs (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md).
//
// Cast<T> over a source whose static type is a non-generic collection, and OfType<T> to a value type: both return the source itself when it already is an IEnumerable<T> at run time (Cast always, OfType when T cannot
// be null), and every operator after them then works on that runtime object. Anything else is an iterator over the non-generic enumerator (CastIterator, CastICollectionIterator, OfTypeIterator). The call is therefore
// compiled twice and chosen by the run-time type of the source: a chain over an IEnumerable<T> without the Cast, and the chain over the non-generic enumerator. Cast followed directly by Count, Any, ToArray or ToList stays on the BCL: the ICollection
// variant answers those from the count of the collection, and the typed branch of them is the BCL's own choice by runtime type.
internal static partial class QueryPlanner
{
    [ThreadStatic] private static InvocationExpressionSyntax? castTyped;
    // The Concat of the query being emitted adds its second operand with AddRange (ToList directly after it) instead of enumerating it into the loop.
    [ThreadStatic] private static bool concatRangeSecond;
    [ThreadStatic] private static bool listWindowSource;
    [ThreadStatic] private static bool listWindowIndexLoop;
    // The Union of the query being emitted fills a set with the default capacity (UnionIterator.FillSet, ToList directly after it) instead of the iterator's DefaultInternalSetCapacity.
    [ThreadStatic] private static bool unionFillSet;
    [ThreadStatic] private static InvocationExpressionSyntax? castUntyped;
    [ThreadStatic] private static ITypeSymbol? sourceTypeOverride;

    private static bool IsNonGenericCollection(ITypeSymbol? type) =>
        type is { IsReferenceType: true, TypeKind: not (TypeKind.Array or TypeKind.TypeParameter or TypeKind.Dynamic) }
        && (type.ToDisplayString() == "System.Collections.IEnumerable" || type.AllInterfaces.Any(t => t.ToDisplayString() == "System.Collections.IEnumerable"))
        && !type.AllInterfaces.Any(t => t.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.IEnumerable<T>")
        && type.OriginalDefinition.ToDisplayString() != "System.Collections.Generic.IEnumerable<T>";

    // A class, array or interface that is a sequence of something else: its static type is no IEnumerable<T> (variance included), so Cast<T> and OfType<T> read it through the non-generic enumerator unless its run-time object is also an IEnumerable<T>,
    // which the dispatch tests. (A struct is boxed by the call and is not taken here; an array of object is the case the planner compiles on its own.)
    private static bool IsOtherElementCollection(ITypeSymbol type, ITypeSymbol element, SemanticModel model) =>
        type is { IsReferenceType: true, TypeKind: not (TypeKind.TypeParameter or TypeKind.Dynamic) } && type is not IArrayTypeSymbol { Rank: 1, ElementType.SpecialType: SpecialType.System_Object } && PlainType(type)
        && (type.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T || type.AllInterfaces.Any(t => t.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T))
        && !model.Compilation.ClassifyConversion(type, model.Compilation.GetSpecialType(SpecialType.System_Collections_Generic_IEnumerable_T).Construct(element)).IsImplicit;

    // The Cast or OfType call at the bottom of the chain (its receiver is not a LINQ call), or null.
    private static InvocationExpressionSyntax? BottomCast(InvocationExpressionSyntax root, SemanticModel model)
    {
        ExpressionSyntax cursor = root;
        InvocationExpressionSyntax? found = null;
        while (true)
        {
            cursor = Unparenthesized(cursor);
            if (cursor is not InvocationExpressionSyntax call || IsOverridden(call) || model.GetSymbolInfo(call).Symbol is not IMethodSymbol method || !IsLinq(method) || method.ContainingType.ToDisplayString() != "System.Linq.Enumerable") return found;
            if (ReceiverOf(call, method) is not { } receiver) return found;
            if (method.Name is "Cast" or "OfType" && method.TypeArguments.Length == 1 && model.GetTypeInfo(Unparenthesized(receiver)).Type is { } receiverType && (IsNonGenericCollection(receiverType) || IsOtherElementCollection(receiverType, method.TypeArguments[0], model)) && LinqCall(receiver, model) == null) found = call;
            cursor = receiver;
        }
    }

    private static bool? TryRewriteCastDispatch(InvocationExpressionSyntax root, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = "unsupported query shape or overload";
        if (BottomCast(root, model) is not { } castCall) return null;
        var method = (IMethodSymbol)model.GetSymbolInfo(castCall).Symbol!;
        var element = method.TypeArguments[0];
        var isCast = method.Name == "Cast";
        // OfType to a reference type is OfTypeIterator whatever the source is (QueryPlanner.ListPartition.cs, NonGenericOfType); a nullable value type or a type that is not plain cannot be tested like this.
        if (!isCast && !element.IsValueType) return null;
        if (element is ITypeParameterSymbol || element.IsAnonymousType || !PlainType(element) || element.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T && !isCast) return null;
        var sourceExpression = ReceiverOf(castCall, method)!;
        if (isCast && root == castCall) return null;
        var typedEnumerable = model.Compilation.GetSpecialType(SpecialType.System_Collections_Generic_IEnumerable_T).Construct(element);
        var elementName = element.ToDisplayString(TypeFormat);
        // The branch for a source that is an IEnumerable<T>: the chain without the call, over that.
        ExpressionSyntax? typedReplacement; string? typedHelper; string typedReason;
        castTyped = castCall; sourceTypeOverride = typedEnumerable;
        var typedByBcl = false;
        try { if (!TryRewriteCore(root, model, id + 700000, out typedReplacement, out typedHelper, out typedReason)) { typedByBcl = true; typedReplacement = null; typedHelper = null; } }
        finally { castTyped = null; sourceTypeOverride = null; }
        ExpressionSyntax? untypedReplacement; string? untypedHelper; string untypedReason;
        castUntyped = castCall;
        try { if (!TryRewriteCore(root, model, id, out untypedReplacement, out untypedHelper, out untypedReason)) { reason = untypedReason; return false; } }
        finally { castUntyped = null; }
        if (untypedReplacement is not InvocationExpressionSyntax untypedCall || untypedCall.ArgumentList.Arguments.Count == 0) return false;
        if (!typedByBcl && (typedReplacement is not InvocationExpressionSyntax || ((InvocationExpressionSyntax)typedReplacement).ArgumentList.Arguments.Count == 0)) return false;
        var sourceName = $"__source{id}"; var typedName = $"__typed{id}";
        ExpressionSyntax WithFirst(InvocationExpressionSyntax call, string first) => call.WithArgumentList(call.ArgumentList.WithArguments(call.ArgumentList.Arguments.Replace(call.ArgumentList.Arguments[0], SyntaxFactory.Argument(SyntaxFactory.ParseExpression(first)))));
        // The branch for an IEnumerable<T> that the planner does not compile (a Skip or Take over an object that may be any LINQ iterator, a bare Sum, ...): the query itself with the Cast replaced by that object, which is what the BCL runs
        // when Cast hands the source back, so the typed branch is exact by construction.
        var typedText = typedByBcl ? root.ReplaceNode(castCall, SyntaxFactory.ParseExpression(typedName)).ToString() : WithFirst((InvocationExpressionSyntax)typedReplacement!, typedName).ToString();
        replacement = SyntaxFactory.ParseExpression($"((global::System.Collections.IEnumerable)({untypedCall.ArgumentList.Arguments[0]}) is var {sourceName} && {sourceName} is global::System.Collections.Generic.IEnumerable<{elementName}> {typedName} ? {typedText} : {WithFirst(untypedCall, sourceName)})");
        helper = typedByBcl ? untypedHelper : typedHelper + "\n" + untypedHelper;
        reason = $"{method.Name} over a non-generic source: the source itself when it already is an IEnumerable<{elementName}>, the non-generic enumerator otherwise";
        return true;
    }
}
