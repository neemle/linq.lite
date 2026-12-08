using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static partial class QueryPlanner
{
    private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat;
    // Framework LINQ is identified by the resolved symbol (FrameworkLinq: namespace, one of four classes, framework assembly, Microsoft key token), never by its display name,
    // so a type a project defines with the same name is its own code. IsFrameworkLinq is the audit predicate (FR-013: Generation, PLINQ, async and Queryable are LINQ too, called
    // or used as method groups); IsLinq is the planner predicate: generators have no sequence to take part in a chain, so the planner treats them as sources.
    internal static bool IsFrameworkLinq(ISymbol? symbol)
    {
        if (symbol is not IMethodSymbol { ContainingType: { } type } || type.ContainingNamespace is not { Name: "Linq", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } }) return false;
        return type.ContainingAssembly?.Identity is { } identity && FrameworkLinq.IsFramework(FrameworkLinq.Namespace, type.Name, identity.Name, identity.PublicKeyToken.AsSpan());
    }

    internal static string Family(IMethodSymbol method) => FrameworkLinq.Family(method.ContainingType.Name);

    // StringComparer.OrdinalIgnoreCase, EqualityComparer<T>.Default and the like: a read of a static member of a framework comparer type has no effect, so evaluating it ahead of the call changes nothing.
    // The type is recognised by its resolved symbol and the framework key token of its assembly, never by an assembly name.
    private static bool IsFrameworkComparerMember(ExpressionSyntax expression, SemanticModel model)
    {
        if (expression is not MemberAccessExpressionSyntax access || model.GetSymbolInfo(access.Expression).Symbol is not INamedTypeSymbol) return false;
        var symbol = model.GetSymbolInfo(expression).Symbol;
        if (symbol is not (IPropertySymbol { IsStatic: true } or IFieldSymbol { IsStatic: true }) || symbol.ContainingType is not { } type) return false;
        return (type.ContainingAssembly.Identity.PublicKeyToken.AsSpan().SequenceEqual(FrameworkLinq.KeyToken) || type.ContainingAssembly.Identity.PublicKeyToken.AsSpan().SequenceEqual(FrameworkLinq.CoreLibKeyToken))
            && type.OriginalDefinition.ToDisplayString() is "System.StringComparer" or "System.Collections.Generic.EqualityComparer<T>" or "System.Collections.Generic.Comparer<T>"
            && symbol.Name is "Default" or "Ordinal" or "OrdinalIgnoreCase" or "InvariantCulture" or "InvariantCultureIgnoreCase" or "CurrentCulture" or "CurrentCultureIgnoreCase";
    }
    // A delegate argument that is not a lambda: a local, parameter or field of delegate type, a method group (static, or on a local, parameter, field, this or a type), or a null of the delegate type. Reading one has no effect, so the helper may
    // take it as an argument evaluated at the call, in the order the BCL evaluates it; a null is refused by the generated code at the point the BCL's own operator refuses it (ArgumentNullException of the parameter).
    private static bool DelegateOperand(ExpressionSyntax expression, SemanticModel model)
    {
        switch (expression)
        {
            case IdentifierNameSyntax identifier: return model.GetSymbolInfo(identifier).Symbol is ILocalSymbol or IParameterSymbol or IMethodSymbol or IFieldSymbol;
            case MemberAccessExpressionSyntax access when access.IsKind(SyntaxKind.SimpleMemberAccessExpression):
                var symbol = model.GetSymbolInfo(access).Symbol;
                if (symbol is not (IMethodSymbol or IFieldSymbol)) return false;
                return access.Expression is ThisExpressionSyntax or PredefinedTypeSyntax || access.Expression is IdentifierNameSyntax or MemberAccessExpressionSyntax && model.GetSymbolInfo(access.Expression).Symbol is ILocalSymbol or IParameterSymbol or IFieldSymbol or INamedTypeSymbol;
            case LiteralExpressionSyntax literal: return literal.IsKind(SyntaxKind.NullLiteralExpression);
            case CastExpressionSyntax cast: return IsNullOperand(cast.Expression);
            case PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppressed: return DelegateOperand(suppressed.Operand, model);
            default: return false;
        }
    }
    private static bool IsNullOperand(ExpressionSyntax expression) => expression is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.NullLiteralExpression) || expression is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppressed && IsNullOperand(suppressed.Operand) || expression is ParenthesizedExpressionSyntax paren && IsNullOperand(paren.Expression);
    private static bool IsOrderStageOf(Step s) => s.Method.Name is "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending" or "Order" or "OrderDescending";
    private static bool PairType(ITypeSymbol type) => type is INamedTypeSymbol { TypeArguments.Length: 2 } pair && (pair.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.KeyValuePair<TKey, TValue>" || pair.IsTupleType);
    private static string PairKey(ITypeSymbol type, string item) => type.IsTupleType ? item + ".Item1" : item + ".Key";
    private static string PairValue(ITypeSymbol type, string item) => type.IsTupleType ? item + ".Item2" : item + ".Value";
    private static bool IsEqualityComparer(ITypeSymbol type) => type is INamedTypeSymbol { OriginalDefinition.MetadataName: "IEqualityComparer`1" };

    // Terminals that read the sequence once from the front (no count shortcut, no pick from the end): over a sequence the BCL also enumerates they are the loop itself.
    private static bool ConsumingTerminal(string terminal) => terminal is "Count" or "Any" or "All" or "First" or "FirstOrDefault" or "Single" or "SingleOrDefault" or "Sum" or "Min" or "Max" or "Average" or "Aggregate" or "Contains" or "ToHashSet" or "MinBy" or "MaxBy";
    private static bool IsNumericTerminal(string name) => name is "Sum" or "Average" or "Min" or "Max";

    // ToDictionary overloads: (key), (key, element), (key, comparer), (key, element, comparer). How many leading arguments are selectors and which argument, if any, is the comparer:
    // the one classification the argument gate and the emitters share.
    private static (int Selectors, int Comparer) DictionaryShape(IParameterSymbol[] parameters)
    {
        // The pair overloads have no selector: (), (comparer).
        if (!parameters.Any(p => p.Type.TypeKind == TypeKind.Delegate)) return (0, parameters.Length - 1);
        var comparer = parameters.Length > 1 && IsEqualityComparer(parameters[^1].Type) ? parameters.Length - 1 : -1;
        return (parameters.Length - (comparer < 0 ? 0 : 1), comparer);
    }

    // GroupBy overloads: the key selector first, then an optional element selector (one parameter) and an optional result selector (key and group), then an optional comparer.
    private static (int Element, int Result, int Comparer)? GroupByShape(IParameterSymbol[] parameters)
    {
        var comparer = parameters.Length > 1 && IsEqualityComparer(parameters[^1].Type) ? parameters.Length - 1 : -1;
        var lambdas = parameters.Length - (comparer < 0 ? 0 : 1);
        if (lambdas is < 1 or > 3) return null;
        int element = -1, result = -1;
        for (var k = 1; k < lambdas; k++)
        {
            if (parameters[k].Type is not INamedTypeSymbol { DelegateInvokeMethod: { } invoke }) return null;
            if (invoke.Parameters.Length == 1 && element < 0 && result < 0) element = k;
            else if (invoke.Parameters.Length == 2 && result < 0) result = k;
            else return null;
        }
        return (element, result, comparer);
    }

    // The group object a lambda receives (the IGrouping of a GroupBy stage, the group of a GroupJoin result selector) is the ported BCL grouping (LinqLiteGrouping: IList<T>, ICollection<T>, the same members and exceptions); the one thing
    // that differs is the runtime type itself, which is visible only through GetType (ToString answers the BCL's text). A lambda that calls GetType on its group stays on the BCL.
    private static bool GroupTypeObservable(LambdaExpressionSyntax lambda, int index, SemanticModel model)
    {
        var parameter = lambda switch { SimpleLambdaExpressionSyntax simple when index == 0 => simple.Parameter, ParenthesizedLambdaExpressionSyntax parenthesized when index < parenthesized.ParameterList.Parameters.Count => parenthesized.ParameterList.Parameters[index], _ => null };
        if (parameter == null || model.GetDeclaredSymbol(parameter) is not { } symbol) return true;
        foreach (var use in lambda.Body.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Where(n => SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(n).Symbol, symbol)))
        {
            // ToString of the generated grouping answers the BCL's own text (the type name System.Linq.Grouping`2[K,V]); GetType is the one thing it cannot answer.
            if (use.Parent is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "GetType" } access && access.Expression == use) return true;
        }
        return false;
    }

    // Operators whose BCL iterator reports a cheap count to ToDictionary (partitions, concatenations, ordering, ...): the BCL sizes the table from it and reads the source count first.
    private static readonly string[] CheapCountOperators = ["Skip", "Take", "SkipLast", "TakeLast", "Concat", "Append", "Prepend", "DefaultIfEmpty", "Chunk", "Reverse", "Order", "OrderDescending", "OrderBy", "OrderByDescending", "ThenBy", "ThenByDescending", "Cast", "OfType"];

    internal static bool IsLinq(ISymbol? symbol) => IsFrameworkLinq(symbol) && symbol is IMethodSymbol { Name: not ("Range" or "Repeat" or "Empty") };

    // The overload as the report names it: the declaring definition (a reduced extension call names the static method), type parameters left open, no namespaces.
    // Verify reads the same form from the System.Linq assemblies of the pinned SDK to build the conformance matrix.
    private static readonly SymbolDisplayFormat SignatureFormat = new(typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters, miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes | SymbolDisplayMiscellaneousOptions.ExpandValueTuple);

    internal static string Signature(IMethodSymbol method)
    {
        var definition = (method.ReducedFrom ?? method).OriginalDefinition;
        return definition.ContainingType.Name + "." + definition.Name + "(" + string.Join(", ", definition.Parameters.Select(p => p.Type.ToDisplayString(SignatureFormat))) + ")";
    }

    // What the chain is applied to, for the terminal coverage matrix: the static type of the base expression (array, List<T>, IEnumerable<T>, anything else).
    internal static string SourceKind(ExpressionSyntax node, SemanticModel model)
    {
        var cursor = node;
        while (true)
        {
            if (cursor is ParenthesizedExpressionSyntax paren) { cursor = paren.Expression; continue; }
            if (cursor is not InvocationExpressionSyntax call || model.GetSymbolInfo(call).Symbol is not IMethodSymbol method || !IsFrameworkLinq(method)) break;
            if (method.ReducedFrom != null && call.Expression is MemberAccessExpressionSyntax access) cursor = access.Expression;
            else if (method.ReducedFrom == null && call.ArgumentList.Arguments.Count > 0) cursor = call.ArgumentList.Arguments[0].Expression;
            else break;
        }
        var type = model.GetTypeInfo(cursor).Type;
        return type switch
        {
            IArrayTypeSymbol => "source-array",
            INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T } => "source-enumerable",
            INamedTypeSymbol named when named.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>" => "source-list",
            _ => "source-other",
        };
    }

    // Framework LINQ operators of a chain, source first: the report lists them so the conformance matrix knows which overloads each site exercised.
    internal static string[] Operators(ExpressionSyntax node, SemanticModel model)
    {
        var found = new List<string>();
        var cursor = node;
        while (true)
        {
            if (cursor is ParenthesizedExpressionSyntax paren) { cursor = paren.Expression; continue; }
            if (cursor is not InvocationExpressionSyntax call || model.GetSymbolInfo(call).Symbol is not IMethodSymbol method || !IsFrameworkLinq(method)) break;
            found.Add(Signature(method));
            if (method.ReducedFrom != null && call.Expression is MemberAccessExpressionSyntax access) cursor = access.Expression;
            else if (method.ReducedFrom == null && call.ArgumentList.Arguments.Count > 0) cursor = call.ArgumentList.Arguments[0].Expression;
            else break;
        }
        found.Reverse();
        return found.ToArray();
    }
    internal static bool UsableType(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array) return UsableType(array.ElementType);
        if (type is ITypeParameterSymbol) return true;
        if (type.IsAnonymousType) return true;
        if (type.IsRefLikeType || type.TypeKind is TypeKind.Dynamic or TypeKind.Error) return false;
        if (type is not INamedTypeSymbol named) return false;
        for (var parent = named; parent != null; parent = parent.ContainingType)
            if (parent.DeclaredAccessibility is Accessibility.Private or Accessibility.Protected or Accessibility.ProtectedAndInternal) return false;
        return (named.ContainingType == null || UsableType(named.ContainingType)) && named.TypeArguments.All(UsableType);
    }
    private static bool PureDefaultKey(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol n && n.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T) return PureDefaultKey(n.TypeArguments[0]);
        return type.TypeKind == TypeKind.Enum || type.SpecialType is SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_Byte or SpecialType.System_SByte or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal or SpecialType.System_String or SpecialType.System_DateTime || type.ToDisplayString() is "System.Guid" or "System.DateTimeOffset" or "System.TimeSpan";
    }
    // OrderBy, OrderByDescending, ThenBy, ThenByDescending (key, comparer) and Order, OrderDescending (comparer): the index of the IComparer<TKey> argument, or -1.
    private static int OrderComparerAt(Step step) => step.Method.Name is "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending" && step.Args.Count == 2 ? 1 : step.Method.Name is "Order" or "OrderDescending" && step.Args.Count == 1 ? 0 : -1;
    private sealed record Step(IMethodSymbol Method, InvocationExpressionSyntax Node, ITypeSymbol Input, ITypeSymbol Output, SeparatedSyntaxList<ArgumentSyntax> Args, IParameterSymbol[] Parameters);
    private static readonly string[] Terminals = { "Any", "All", "Count", "First", "FirstOrDefault", "Last", "LastOrDefault", "LongCount", "ElementAt", "ElementAtOrDefault", "ToHashSet", "Single", "SingleOrDefault", "Contains", "ToArray", "ToList", "Sum", "Min", "Max", "Average", "Aggregate", "ToDictionary", "MinBy", "MaxBy", "ToLookup", "SequenceEqual" };
    // Source text of chain bases that were already rewritten as nested terminal queries.
    [ThreadStatic] internal static Dictionary<SyntaxNode, string>? Overrides;
    internal static string SourceText(ExpressionSyntax node) => Overrides != null && Overrides.TryGetValue(node, out var text) ? text : node.ToString();
    internal static bool IsOverridden(SyntaxNode node) => Overrides != null && Overrides.ContainsKey(node);

    // A generated foreach binds the GetEnumerator member of the static source type, while BCL LINQ enumerates the IEnumerable<T> interface.
    // They are one sequence for arrays, interfaces that redeclare nothing, a short list of framework collections identified by their resolved symbol
    // (never by an assembly name a project can choose), types without a pattern method, and types whose public method implements the interface.
    private static readonly string[] FrameworkCollections =
        ["System.Collections.Generic.List`1", "System.Collections.Generic.Dictionary`2", "System.Collections.Generic.HashSet`1", "System.Collections.Generic.Queue`1",
         "System.Collections.Generic.Stack`1", "System.Collections.Generic.LinkedList`1", "System.Collections.Generic.SortedSet`1", "System.Collections.Generic.SortedDictionary`2"];

    internal static bool EnumeratesThroughOneSequence(ITypeSymbol source, Compilation compilation)
    {
        switch (source)
        {
            case IArrayTypeSymbol: return true;
            case ITypeParameterSymbol parameter: return parameter.ConstraintTypes.All(c => EnumeratesThroughOneSequence(c, compilation));
            case INamedTypeSymbol { TypeKind: TypeKind.Interface } contract:
                // Any GetEnumerator declared on the interface or one it inherits, other than the two framework declarations, is a hiding member that foreach would bind.
                return !contract.AllInterfaces.Add(contract).Any(i => i.OriginalDefinition.SpecialType is not (SpecialType.System_Collections_Generic_IEnumerable_T or SpecialType.System_Collections_IEnumerable)
                    && i.GetMembers("GetEnumerator").OfType<IMethodSymbol>().Any(m => m.Parameters.Length == 0));
            case INamedTypeSymbol named:
                if (named.SpecialType == SpecialType.System_String) return true;
                if (FrameworkCollections.Any(n => compilation.GetTypeByMetadataName(n) is { } known && SymbolEqualityComparer.Default.Equals(known, named.OriginalDefinition) && !known.Locations.Any(l => l.IsInSource))) return true;
                IMethodSymbol? pattern = null;
                for (INamedTypeSymbol? type = named; type != null && pattern == null; type = type.BaseType)
                    pattern = type.GetMembers("GetEnumerator").OfType<IMethodSymbol>().FirstOrDefault(m => !m.IsStatic && m.Parameters.Length == 0 && m.TypeParameters.Length == 0 && m.DeclaredAccessibility == Accessibility.Public && m.ExplicitInterfaceImplementations.Length == 0);
                if (pattern == null) return true;
                foreach (var contract in named.AllInterfaces.Where(i => i.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T))
                    if (contract.GetMembers("GetEnumerator").FirstOrDefault() is not { } member || named.FindImplementationForInterfaceMember(member) is not { } implementation || !SymbolEqualityComparer.Default.Equals(implementation.OriginalDefinition, pattern.OriginalDefinition))
                        return false;
                return true;
            default: return true;
        }
    }

    // A terminal operator in the middle of a chain (for example ToDictionary followed by OrderBy) is rewritten as
    // its own query; the rest of the chain then treats its result as the source.
    // The lambdas of a compiled query become local functions of its helper when they pass the rules of LambdaInliner. The rewrite loop switches this off to retry a site whose inlined helper did not compile.
    internal static bool InlineLambdas { get; set; } = true;

    // What became of the lambda arguments of the helpers planned since the last reset (the report field `lambdas`): none, inlined (every one moved into its helper), delegate (every one kept as a delegate), partial.
    [ThreadStatic] private static int lambdaArguments;
    [ThreadStatic] private static int lambdasInlined;
    internal static void ResetLambdaStrategy() { lambdaArguments = 0; lambdasInlined = 0; }
    internal static void CountLambdaArgument() => lambdaArguments++;
    internal static void CountLambdaInlined() => lambdasInlined++;
    internal static string LambdaStrategy => lambdaArguments == 0 ? "none" : lambdasInlined == lambdaArguments ? "inlined" : lambdasInlined == 0 ? "delegate" : "partial";

    internal static bool TryRewrite(InvocationExpressionSyntax root, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = "unsupported query shape or overload";
        if (transparentShuffle == null && sampling == null && TryRewriteShuffleTerminal(root, model, id, out replacement, out helper, out reason) is { } shuffled) return shuffled;
        if (transparentShuffle == null && ShuffleBeforeTerminal(root, model) is { } shuffle)
        {
            var shuffleMethod = (IMethodSymbol)model.GetSymbolInfo(shuffle).Symbol!;
            var upstream = ReceiverOf(shuffle, shuffleMethod) is { } received ? Unparenthesized(received) : null;
            while (upstream is InvocationExpressionSyntax asEnumerable && model.GetSymbolInfo(asEnumerable).Symbol is IMethodSymbol { Name: "AsEnumerable" } transparent && ReceiverOf(asEnumerable, transparent) is { } inner) upstream = Unparenthesized(inner);
            if (upstream is not InvocationExpressionSyntax stage || model.GetSymbolInfo(stage).Symbol is not IMethodSymbol stageMethod || !IsLinq(stageMethod) || stageMethod.ContainingType.ToDisplayString() != "System.Linq.Enumerable")
            { reason = "Shuffle directly on a source: the BCL copies the source with ToArray (or ToList) and shuffles the copy, so there is nothing to fuse (BCL fallback)"; return false; }
            var toList = ((IMethodSymbol)model.GetSymbolInfo(root).Symbol!).Name == "ToList";
            transparentShuffle = shuffle;
            try { if (!TryRewrite(root, model, id, out replacement, out helper, out reason)) return false; }
            finally { transparentShuffle = null; }
            // The BCL: ToArray is `array = source.ToArray(); Random.Shared.Shuffle(array)`, ToList is `list = source.ToList(); Random.Shared.Shuffle(CollectionsMarshal.AsSpan(list))`.
            var shuffleHelper = toList
                ? $"internal static global::System.Collections.Generic.List<T> Shuffled{id}<T>(global::System.Collections.Generic.List<T> __list) {{ global::System.Random.Shared.Shuffle(global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan(__list)); return __list; }}"
                : $"internal static T[] Shuffled{id}<T>(T[] __array) {{ global::System.Random.Shared.Shuffle(__array); return __array; }}";
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Shuffled{id}({replacement})");
            helper = helper + "\n" + shuffleHelper;
            return true;
        }
        if (transparentShuffle == null && sampling == null && castTyped == null && castUntyped == null && TryRewriteCastDispatch(root, model, id, out replacement, out helper, out reason) is { } dispatched) return dispatched;
        if (TryTakeBeyondElementAt(root, model, id, out replacement, out helper)) return true;
        if (TrySplitBeforeOrdering(root, model, id, out replacement, out helper, out reason)) return true;
        // CountBy and AggregateBy anywhere in the chain are replaced first by a generated method that reproduces the BCL iterator (KeyedProducerPlanner); the rest of the chain is then planned over that call.
        var producer = FindProducer(root, model);
        if (producer != null)
        {
            if (!KeyedProducerPlanner.TryRewrite(producer, model, id + 500000, out var producerExpression, out var producerHelper, out reason)) return false;
            if (producer == root) { replacement = producerExpression; helper = producerHelper; return true; }
            var savedOverrides = Overrides;
            Overrides = new Dictionary<SyntaxNode, string>(savedOverrides ?? new Dictionary<SyntaxNode, string>()) { [producer] = producerExpression!.ToString() };
            try
            {
                if (!TryRewrite(root, model, id, out replacement, out helper, out reason))
                {
                    if (reason == "unsupported query shape or overload") reason = $"{producer.Expression} is compiled only when the rest of the chain is compiled with it: this chain is not (BCL fallback)";
                    return false;
                }
            }
            finally { Overrides = savedOverrides; }
            helper = producerHelper + "\n" + helper;
            return true;
        }
        ExpressionSyntax walk = root;
        InvocationExpressionSyntax? nested = null;
        while (true)
        {
            if (walk is ParenthesizedExpressionSyntax paren) { walk = paren.Expression; continue; }
            if (walk is not InvocationExpressionSyntax call || model.GetSymbolInfo(call).Symbol is not IMethodSymbol m || !IsLinq(m) || m.ContainingType.ToDisplayString() != "System.Linq.Enumerable") break;
            if (call != root && Terminals.Contains(m.Name)) { nested = call; break; }
            if (m.ReducedFrom != null && call.Expression is MemberAccessExpressionSyntax access) walk = access.Expression;
            else if (m.ReducedFrom == null && call.ArgumentList.Arguments.Count > 0) walk = call.ArgumentList.Arguments[0].Expression;
            else break;
        }
        if (nested == null) return TryRewriteCore(root, model, id, out replacement, out helper, out reason);
        ExpressionSyntax? innerExpression = null; string? innerHelper = null;
        var nestedShuffle = transparentShuffle == null && sampling == null ? TryRewriteShuffleTerminal(nested, model, id + 100000, out innerExpression, out innerHelper, out reason) : null;
        if (!(nestedShuffle ?? (TryRewriteCore(nested, model, id + 100000, out innerExpression, out innerHelper, out reason) || TrySplitBeforeOrdering(nested, model, id + 100000, out innerExpression, out innerHelper, out reason)))) return false;
        var saved = Overrides;
        Overrides = new Dictionary<SyntaxNode, string>(saved ?? new Dictionary<SyntaxNode, string>()) { [nested] = innerExpression!.ToString() };
        try
        {
            if (!TryRewriteCore(root, model, id, out replacement, out helper, out reason)) return false;
        }
        finally { Overrides = saved; }
        helper = innerHelper + "\n" + helper;
        return true;
    }

    // Ported from dotnet/runtime v10.0.0 System.Linq Shuffle.cs and Shuffle.SpeedOpt.cs (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md).
    // `X.Shuffle().ToArray()` and `X.Shuffle().ToList()`: the BCL's ShuffleIterator answers ToArray and ToList by taking the array (or list) of its source and shuffling that with Random.Shared (Shuffle.SpeedOpt.cs, System.Linq
    // 10.0.0), so the chain X is planned as an ordinary chain ending in ToArray or ToList (the Shuffle call is transparent for that plan) and the result is shuffled by a generated method with the same call. While that plan runs,
    // this holds the Shuffle call.
    [ThreadStatic] private static InvocationExpressionSyntax? transparentShuffle;

    // A Join, GroupJoin, LeftJoin, RightJoin or GroupBy in front of an ordering, with a terminal that sorts the whole sequence before it reads (ToArray, ToList, Sum, Aggregate, ToDictionary, ...): the BCL's OrderedIterator takes the
    // source with _source.ToArray() first, so the stages in front of the ordering run to the end before any key selector is called. The chain is planned as `<stages in front>.ToArray()` (a nested terminal) and the ordering over that array.
    private static readonly string[] BufferedOrderTerminals = { "ToArray", "ToList", "ToHashSet", "ToDictionary", "Aggregate", "All", "Sum", "Min", "Max", "Average", "MinBy", "MaxBy", "Single", "SingleOrDefault" };

    private static bool TrySplitBeforeOrdering(InvocationExpressionSyntax root, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = string.Empty;
        var spine = new List<(InvocationExpressionSyntax Call, IMethodSymbol Method)>();
        ExpressionSyntax cursor = root;
        while (true)
        {
            cursor = Unparenthesized(cursor);
            if (cursor is not InvocationExpressionSyntax call || IsOverridden(call) || model.GetSymbolInfo(call).Symbol is not IMethodSymbol method || !IsLinq(method) || method.ContainingType.ToDisplayString() != "System.Linq.Enumerable" || call.Expression is not MemberAccessExpressionSyntax) break;
            spine.Add((call, method));
            if (ReceiverOf(call, method) is not { } received) return false;
            cursor = received;
        }
        spine.Reverse();
        if (spine.Take(spine.Count - 1).Any(x => Terminals.Contains(x.Method.Name))) return false;
        // A GroupBy without a result selector directly in front of the ordering builds its lookup before the first group is yielded and calls nothing afterwards, so every terminal sees the same calls over the groups in an array,
        // except Any (the BCL asks the group iterator for a cheap count, finds none and scans with the keys; over an array it is the length). Any directly after the ordering is planned over the array with that scan (anyScanOverGroups).
        bool PlainGroupBy(int at) => at >= 0 && spine[at].Method.Name == "GroupBy" && !spine[at].Method.Parameters.Any(p => p.Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 2 });
        // A GroupBy directly over a GroupBy without a result selector (Lookup.Create reads the whole group iterator on the first MoveNext: the first lookup is complete, with every key and element selector of the first GroupBy called, before the first
        // call of the second key selector): the first GroupBy and what is in front of it is planned as `ToArray()` (a nested terminal) and the second GroupBy over that array. Stages after the second GroupBy that could skip it (Take) are not planned this way.
        var overGroups = Enumerable.Range(1, Math.Max(spine.Count - 1, 0)).FirstOrDefault(k => spine[k].Method.Name == "GroupBy" && PlainGroupBy(k - 1));
        if (overGroups >= 1 && !spine.Take(overGroups).Any(x => Terminals.Contains(x.Method.Name) || x.Method.Name is "AsEnumerable") && spine.Skip(overGroups + 1).Take(spine.Count - overGroups - 2).All(x => x.Method.Name is "Where" or "Select" or "SelectMany" or "Skip" or "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending"))
            return SplitOver(root, ReceiverOf(spine[overGroups].Call, spine[overGroups].Method)!, model, id, out replacement, out helper, out reason);
        var orderAt = spine.FindIndex(x => x.Method.Name is "OrderBy" or "OrderByDescending" or "Order" or "OrderDescending" or "Reverse");
        var anyDirect = spine.Count > 0 && spine[^1].Method.Name == "Any" && spine.Count == orderAt + 2 && spine[^1].Call.ArgumentList.Arguments.Count == (spine[^1].Method.ReducedFrom != null ? 0 : 1);
        var plainGroups = orderAt >= 1 && PlainGroupBy(orderAt - 1) && (spine[^1].Method.Name != "Any" || anyDirect);
        if (spine.Count < 3 || !(plainGroups || BufferedOrderTerminals.Contains(spine[^1].Method.Name))) return false;
        var order = spine.FindIndex(x => x.Method.Name is "OrderBy" or "OrderByDescending" or "Order" or "OrderDescending" or "Reverse");
        if (order < 1 || spine.Take(order).Any(x => Terminals.Contains(x.Method.Name) || x.Method.Name is "AsEnumerable")) return false;
        if (!spine.Take(order).Any(x => x.Method.Name is "Join" or "GroupJoin" or "LeftJoin" or "RightJoin" or "GroupBy")) return false;
        var receiver = ReceiverOf(spine[order].Call, spine[order].Method)!;
        var tree = root.SyntaxTree;
        var mark = new SyntaxAnnotation();
        var marked = tree.GetRoot().ReplaceNode(root, root.WithAdditionalAnnotations(mark));
        var markedRoot = marked.GetAnnotatedNodes(mark).OfType<InvocationExpressionSyntax>().Single();
        var target = markedRoot.DescendantNodesAndSelf().OfType<ExpressionSyntax>().First(n => n.Span == receiver.Span && n.GetType() == receiver.GetType());
        var wrapped = SyntaxFactory.ParseExpression($"global::System.Linq.Enumerable.ToArray({receiver.ToString()})").WithTriviaFrom(target);
        var changed = tree.WithRootAndOptions(marked.ReplaceNode(target, wrapped), tree.Options);
        var splitModel = model.Compilation.ReplaceSyntaxTree(tree, changed).GetSemanticModel(changed);
        var splitRoot = changed.GetRoot().GetAnnotatedNodes(mark).OfType<InvocationExpressionSyntax>().Single();
        anyScanOverGroups = anyDirect;
        try { return TryRewrite(splitRoot, splitModel, id, out replacement, out helper, out reason); }
        finally { anyScanOverGroups = false; }
    }

    private static bool SplitOver(InvocationExpressionSyntax root, ExpressionSyntax receiver, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        var tree = root.SyntaxTree;
        var mark = new SyntaxAnnotation();
        var marked = tree.GetRoot().ReplaceNode(root, root.WithAdditionalAnnotations(mark));
        var markedRoot = marked.GetAnnotatedNodes(mark).OfType<InvocationExpressionSyntax>().Single();
        var target = markedRoot.DescendantNodesAndSelf().OfType<ExpressionSyntax>().First(n => n.Span == receiver.Span && n.GetType() == receiver.GetType());
        var wrapped = SyntaxFactory.ParseExpression($"global::System.Linq.Enumerable.ToArray({receiver.ToString()})").WithTriviaFrom(target);
        var changed = tree.WithRootAndOptions(marked.ReplaceNode(target, wrapped), tree.Options);
        var splitModel = model.Compilation.ReplaceSyntaxTree(tree, changed).GetSemanticModel(changed);
        var splitRoot = changed.GetRoot().GetAnnotatedNodes(mark).OfType<InvocationExpressionSyntax>().Single();
        return TryRewrite(splitRoot, splitModel, id, out replacement, out helper, out reason);
    }

    // Set while the array of groups made by the split is planned for Any: a GroupBy iterator has no cheap count (GroupByIterator.GetCount(onlyIfCheap: true) is -1), so the BCL's Any scans the ordering with TryGetFirst, which calls the key
    // selector for every group; an array would answer from its length.
    [ThreadStatic] private static bool anyScanOverGroups;

    // Take(n).ElementAt(k) and ElementAtOrDefault(k) with literal n >= 0 and k >= n (OrderedEnumerable.SpeedOpt.cs, SkipTake.SpeedOpt.cs, v10.0.0: every partition iterator checks the index against its limit in TryGetElementAt before it reads
    // anything): the sequence is never enumerated, no lambda runs. What the BCL still does is what happens when the chain is built: the source and the operands of the stages are evaluated and null-checked in order, then ElementAt throws
    // ArgumentOutOfRangeException("index") or ElementAtOrDefault returns default. Only stages whose arguments are lambdas (never null) and the inner operand of a join are planned this way.
    private static bool TryTakeBeyondElementAt(InvocationExpressionSyntax root, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper)
    {
        replacement = null; helper = null;
        if (model.GetSymbolInfo(root).Symbol is not IMethodSymbol { Name: "ElementAt" or "ElementAtOrDefault" } terminal || !IsLinq(terminal)) return false;
        var spine = new List<(InvocationExpressionSyntax Call, IMethodSymbol Method)>();
        ExpressionSyntax cursor = root;
        while (true)
        {
            cursor = Unparenthesized(cursor);
            if (cursor is not InvocationExpressionSyntax call || IsOverridden(call) || model.GetSymbolInfo(call).Symbol is not IMethodSymbol method || !IsLinq(method) || method.ContainingType.ToDisplayString() != "System.Linq.Enumerable" || call.Expression is not MemberAccessExpressionSyntax) break;
            spine.Add((call, method));
            if (ReceiverOf(call, method) is not { } received) return false;
            cursor = received;
        }
        spine.Reverse();
        if (spine.Count < 3 || spine[^1].Method.Name is not ("ElementAt" or "ElementAtOrDefault") || spine[^2].Method.Name != "Take") return false;
        IEnumerable<ArgumentSyntax> ArgumentsOf(int at) => spine[at].Method.ReducedFrom != null ? spine[at].Call.ArgumentList.Arguments : spine[at].Call.ArgumentList.Arguments.Skip(1);
        var elementArgs = ArgumentsOf(spine.Count - 1).ToList();
        var takeArgs = ArgumentsOf(spine.Count - 2).ToList();
        if (elementArgs.Count != 1 || takeArgs.Count != 1 || takeArgs[0].Expression is not LiteralExpressionSyntax { Token.Value: int limit } || elementArgs[0].Expression is not LiteralExpressionSyntax { Token.Value: int index } || limit < 0 || index < limit) return false;
        if (spine[^1].Method.Parameters.Last().Type.SpecialType != SpecialType.System_Int32 || spine[^2].Method.Parameters.Last().Type.SpecialType != SpecialType.System_Int32) return false;
        bool Plain(ITypeSymbol type) => UsableType(type) && !type.IsAnonymousType && !ContainsTypeParameter(type);
        static bool ContainsTypeParameter(ITypeSymbol type) => type is ITypeParameterSymbol || type is IArrayTypeSymbol array && ContainsTypeParameter(array.ElementType) || type is INamedTypeSymbol named && (named.TypeArguments.Any(ContainsTypeParameter) || named.TypeArguments.Any(t => t.IsAnonymousType));
        string Name(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var sourceType = model.GetTypeInfo(cursor).Type;
        if (sourceType == null || !Plain(sourceType) || model.GetTypeInfo(root).Type is not { } resultType || !Plain(resultType)) return false;
        var parameters = new List<string> { $"{Name(sourceType)} __source" };
        var arguments = new List<string> { SourceText(cursor) };
        var checks = new List<string> { $"global::System.ArgumentNullException.ThrowIfNull(__source, \"{(spine[0].Method.ReducedFrom ?? spine[0].Method).Parameters[0].Name}\");" };
        for (var at = 0; at < spine.Count - 2; at++)
        {
            var method = spine[at].Method; var args = ArgumentsOf(at).ToList();
            if (args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
            switch (method.Name)
            {
                case "Where" or "Select" or "SelectMany" or "GroupBy" or "Distinct":
                    if (args.Any(a => a.Expression is not LambdaExpressionSyntax) || method.Name == "Distinct" && args.Count != 0 || method.Name == "GroupBy" && args.Count is < 1 or > 3 || method.Name is "Where" or "Select" && args.Count != 1 || method.Name == "SelectMany" && args.Count is < 1 or > 2) return false;
                    break;
                case "Skip" or "Take":
                    if (args.Count != 1 || args[0].Expression is not LiteralExpressionSyntax { Token.Value: int }) return false;
                    break;
                case "Join" or "GroupJoin" or "LeftJoin":
                    if (args.Count != 4 || args.Skip(1).Any(a => a.Expression is not LambdaExpressionSyntax) || args[0].Expression is LambdaExpressionSyntax || args[0].Expression.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Any(n => IsFrameworkLinq(model.GetSymbolInfo(n).Symbol)) || model.GetTypeInfo(args[0].Expression).Type is not { } innerType || !Plain(innerType)) return false;
                    parameters.Add($"{Name(innerType)} __inner{at}");
                    arguments.Add(args[0].Expression.ToString());
                    checks.Add($"global::System.ArgumentNullException.ThrowIfNull(__inner{at}, \"inner\");");
                    break;
                default: return false;
            }
        }
        var body = spine[^1].Method.Name == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : "return default!;";
        helper = $"internal static {Name(resultType)} Query{id}({string.Join(", ", parameters)}) {{ {string.Join(" ", checks)} {body} }}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        return true;
    }

    private static ExpressionSyntax? ReceiverOf(InvocationExpressionSyntax call, IMethodSymbol method) =>
        method.ReducedFrom != null && call.Expression is MemberAccessExpressionSyntax access ? access.Expression : method.ReducedFrom == null && call.ArgumentList.Arguments.Count > 0 ? call.ArgumentList.Arguments[0].Expression : null;

    // One bound of a range expression: absent (the start is 0, the end is ^0), an int literal, or ^ an int literal.
    private static bool RangeBound(ExpressionSyntax? bound, int absentValue, out int value, out bool fromEnd, bool absentFromEnd = false)
    {
        value = absentValue; fromEnd = absentFromEnd;
        if (bound == null) return true;
        if (bound is LiteralExpressionSyntax { Token.Value: int literal and >= 0 }) { value = literal; fromEnd = false; return true; }
        if (bound is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression, Operand: LiteralExpressionSyntax { Token.Value: int fromEndLiteral and >= 0 } }) { value = fromEndLiteral; fromEnd = true; return true; }
        return false;
    }
    private static ExpressionSyntax Unparenthesized(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax paren) expression = paren.Expression;
        return expression;
    }
    // The expression without parentheses and without the null-forgiving operator (which has no effect at run time): a local or parameter read as `source!` is still that local.
    private static ExpressionSyntax Unsuppressed(ExpressionSyntax expression)
    {
        while (true)
        {
            expression = Unparenthesized(expression);
            if (expression is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppressed) expression = suppressed.Operand; else return expression;
        }
    }

    // The Shuffle call that is the direct receiver of the ToArray or ToList at the root, or null.
    private static InvocationExpressionSyntax? ShuffleBeforeTerminal(InvocationExpressionSyntax root, SemanticModel model)
    {
        if (model.GetSymbolInfo(root).Symbol is not IMethodSymbol { Name: "ToArray" or "ToList" } terminal || !IsLinq(terminal) || terminal.ContainingType.ToDisplayString() != "System.Linq.Enumerable" || ReceiverOf(root, terminal) is not { } receiver) return null;
        return Unparenthesized(receiver) is InvocationExpressionSyntax shuffle && !IsOverridden(shuffle) && model.GetSymbolInfo(shuffle).Symbol is IMethodSymbol { Name: "Shuffle" } method && IsLinq(method) && method.ContainingType.ToDisplayString() == "System.Linq.Enumerable" ? shuffle : null;
    }

    // The first CountBy or AggregateBy call on the receiver spine of the chain (outermost first), not looking into arguments and not past a call that was already replaced.
    private static InvocationExpressionSyntax? FindProducer(InvocationExpressionSyntax root, SemanticModel model)
    {
        ExpressionSyntax cursor = root;
        while (true)
        {
            if (cursor is ParenthesizedExpressionSyntax paren) { cursor = paren.Expression; continue; }
            if (cursor is not InvocationExpressionSyntax call || IsOverridden(call) || model.GetSymbolInfo(call).Symbol is not IMethodSymbol method || !IsLinq(method)) return null;
            if (KeyedProducerPlanner.IsProducer(method)) return call;
            if (method.ReducedFrom != null && call.Expression is MemberAccessExpressionSyntax access) cursor = access.Expression;
            else if (method.ReducedFrom == null && call.ArgumentList.Arguments.Count > 0) cursor = call.ArgumentList.Arguments[0].Expression;
            else return null;
        }
    }

    // A type of the generated support code (the helpers accepted so far, added to the model of an outer site that is planned again) is not the user's own type of that name.
    private static bool UserDeclares(SemanticModel model, string metadataName) =>
        model.Compilation.GetTypeByMetadataName(metadataName) is { } type && !type.Locations.All(l => l.SourceTree?.FilePath is "LinqLiteHelpers.g.cs" or "LinqLiteTrial.g.cs");

    private static bool TryRewriteCore(InvocationExpressionSyntax root, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = "unsupported query shape or overload";
        foreach (var lambda in root.Ancestors().OfType<LambdaExpressionSyntax>())
            if (model.GetTypeInfo(lambda).ConvertedType is INamedTypeSymbol type && type.OriginalDefinition.ToDisplayString() == "System.Linq.Expressions.Expression<TDelegate>")
            { reason = "query occurs in an expression tree"; return false; }
        var steps = new List<Step>();
        ExpressionSyntax cursor = root;
        while (true)
        {
            if (cursor is ParenthesizedExpressionSyntax parentheses) { cursor = parentheses.Expression; continue; }
            if (cursor is not InvocationExpressionSyntax call || IsOverridden(call) || model.GetSymbolInfo(call).Symbol is not IMethodSymbol method || !IsLinq(method)) break;
            if (method.ContainingType.ToDisplayString() != "System.Linq.Enumerable" || call.Expression is not MemberAccessExpressionSyntax member) return false;
            var reduced = method.ReducedFrom != null;
            // AsEnumerable returns its argument itself and the BCL operators downstream look at the runtime type of that object, never at the static type AsEnumerable gave it: in the middle of a chain it is transparent, so the chain
            // is planned from the expression it was called on. As the whole site (the root) there is nothing to fuse; that is reported below.
            if (castTyped != null && call == castTyped)
            {
                cursor = ReceiverOf(call, method)!;
                continue;
            }
            if (call == transparentShuffle && method.Name == "Shuffle" || sampling is { } sample && (call == sample.Terminal || call == sample.Take))
            {
                cursor = ReceiverOf(call, method)!;
                continue;
            }
            if (method.Name == "AsEnumerable" && call != root && method.TypeArguments.Length == 1 && call.ArgumentList.Arguments.Count == (reduced ? 0 : 1))
            {
                cursor = reduced ? member.Expression : call.ArgumentList.Arguments[0].Expression;
                continue;
            }
            if (!reduced && call.ArgumentList.Arguments.Count == 0) return false;
            var definition = method.ReducedFrom ?? method;
            // ToDictionary(IEnumerable<KeyValuePair<K,V>>[, comparer]) and the (K, V) tuple overloads: the elements are the pairs, not the type arguments of the call.
            var pairForm = method.Name == "ToDictionary" && !definition.Parameters.Skip(1).Any(parameter => parameter.Type.TypeKind == TypeKind.Delegate);
            var input = pairForm ? ((INamedTypeSymbol)(reduced ? method.ReceiverType! : method.Parameters[0].Type)).TypeArguments[0] : method.Name is "OfType" or "Cast" ? model.Compilation.GetSpecialType(SpecialType.System_Object) : method.TypeArguments.Length != 0 ? method.TypeArguments[0] : ((INamedTypeSymbol)definition.Parameters[0].Type).TypeArguments[0];
            var output = method.Name is "OfType" or "Cast" ? method.TypeArguments[0] : method.Name is "Select" or "SelectMany" && method.TypeArguments.Length == 2 ? method.TypeArguments[1] : method.Name == "SelectMany" && method.TypeArguments.Length == 3 ? method.TypeArguments[2] : method.Name == "Zip" && method.ReturnType is INamedTypeSymbol { TypeArguments: [{ IsTupleType: true } zipTuple] } ? zipTuple : method.Name == "Zip" && method.TypeArguments.Length == 3 ? method.TypeArguments[2] : method.Name == "GroupBy" && method.ReturnType is INamedTypeSymbol groupReturn && groupReturn.TypeArguments.Length == 1 ? groupReturn.TypeArguments[0] : method.Name is "Join" or "GroupJoin" or "LeftJoin" or "RightJoin" && method.TypeArguments.Length == 4 ? method.TypeArguments[3] : input;
            var args = reduced ? call.ArgumentList.Arguments : SyntaxFactory.SeparatedList(call.ArgumentList.Arguments.Skip(1));
            var stepParameters = reduced ? method.Parameters.ToArray() : method.Parameters.Skip(1).ToArray();
            steps.Add(new Step(method, call, input, output, args, stepParameters));
            cursor = reduced ? member.Expression : call.ArgumentList.Arguments[0].Expression;
        }
        steps.Reverse();
        // Sampling after Shuffle (QueryPlanner.Shuffle.cs): the chain before Shuffle is planned as a ToList, which the sampling helper reads.
        if (sampling != null && steps.Count > 0)
        {
            var listMethod = model.Compilation.GetTypeByMetadataName("System.Linq.Enumerable")!.GetMembers("ToList").OfType<IMethodSymbol>().First(m => m.TypeParameters.Length == 1 && m.Parameters.Length == 1).Construct(steps[^1].Output);
            steps.Add(new Step(listMethod, sampling.Shuffle, steps[^1].Output, listMethod.ReturnType, default, []));
        }
        if (steps.Count == 0)
        {
            if (model.GetSymbolInfo(root).Symbol is IMethodSymbol { Name: "AsEnumerable" }) reason = "AsEnumerable returns its source unchanged: there is nothing to fuse, and the operators downstream see the runtime type of that object (BCL fallback)";
            return false;
        }
        // Operators whose BCL implementation is an iterator of its own that a generated loop would have to copy exactly (or cannot reproduce at all): a designed reason, so none of them is reported as unsupported without one.
        var kept = steps.Select(s => s.Method.Name).FirstOrDefault(name => name is "CountBy" or "AggregateBy" or "Shuffle");
        if (kept is "CountBy" or "AggregateBy")
        { reason = $"{kept} is compiled as a deferred producer that reproduces the BCL iterator, in a chain that starts with it over a source that is not a query; this shape is not that (BCL fallback)"; return false; }
        if (kept == "Shuffle")
        { reason = "after Shuffle only ToArray and ToList are compiled (over a chain, not over a bare source): the BCL answers Count from the count of the source, picks First, Last and ElementAt by a random index or by reservoir sampling, samples Take with a reservoir and enumerates the rest, so each reads the source in its own way (BCL fallback)"; return false; }
        var sourceType = sourceTypeOverride ?? model.GetTypeInfo(cursor).Type;
        if (sourceType == null || !UsableType(sourceType)) return false;
        var longCount = steps[^1].Method.Name == "LongCount";
        var terminal = longCount ? "Count" : steps[^1].Method.Name;
        var syntheticArguments = new HashSet<SyntaxNode>();
        // Reverse followed by First, Last, Count or Contains (ReverseIterator, Reverse.SpeedOpt.cs, v10.0.0): TryGetFirst asks the source for its last element (the source's TryGetLast, the last item of an IList, or the end of its enumeration), TryGetLast
        // asks for its first, GetCount(false) is _source.Count() and Contains is _source.Contains(value): each is the opposite or the same terminal on the source of the Reverse, whatever that source is, so the query is that one.
        // (Any, ElementAt and a predicate or a default value are not: Any asks for the cheap count first, ElementAt copies a source that is no IList, and a predicate runs after the copy.)
        if (steps.Count >= 2 && steps[^2].Method.Name == "Reverse" && steps[^2].Args.Count == 0 && steps[^1].Args.Count == (steps[^1].Method.Name == "Contains" ? 1 : 0) && steps[^1].Args.All(x => x.NameColon == null)
            && steps[^1].Method.Name is "First" or "FirstOrDefault" or "Last" or "LastOrDefault" or "Count" or "Contains" && steps[^1].Method.ContainingType.ToDisplayString() == "System.Linq.Enumerable")
        {
            var terminalName = steps[^1].Method.Name switch { "First" => "Last", "Last" => "First", "FirstOrDefault" => "LastOrDefault", "LastOrDefault" => "FirstOrDefault", var same => same };
            var opposite = model.Compilation.GetTypeByMetadataName("System.Linq.Enumerable")!.GetMembers(terminalName).OfType<IMethodSymbol>().FirstOrDefault(m => m.Parameters.Length == steps[^1].Parameters.Length + 1 && m.TypeParameters.Length == 1 && m.Parameters[^1].Type.TypeKind != TypeKind.Delegate)?.Construct(steps[^1].Method.TypeArguments[0]);
            if (opposite != null && opposite.Parameters.Skip(1).Zip(steps[^1].Parameters, (x, y) => SymbolEqualityComparer.Default.Equals(x.Type, y.Type)).All(x => x))
            {
                var reverseTerminal = steps[^1];
                steps.RemoveRange(steps.Count - 2, 2);
                steps.Add(reverseTerminal with { Method = opposite, Parameters = opposite.Parameters.Skip(1).ToArray() });
                terminal = terminalName;
            }
        }
        // Reverse, then one or more Select calls, then First or Last: the Select iterator over the ReverseIterator asks its source for the first or last element and runs the selectors on that one element (IteratorSelectIterator.TryGetFirst,
        // TryGetLast, with the selectors combined), so the query is the Select calls over the source of the Reverse with the opposite terminal, whose iterator does the same with the other end. (Count, Any and Contains are not: they enumerate the reversed
        // sequence and run the selectors in reverse order.)
        if (steps.Count >= 3 && steps[^1].Args.Count == 0 && steps[^1].Method.Name is "First" or "FirstOrDefault" or "Last" or "LastOrDefault" && steps[^1].Method.ContainingType.ToDisplayString() == "System.Linq.Enumerable" && steps[^1].Parameters.Length == 0)
        {
            var reverseAt = steps.Count - 2;
            while (reverseAt > 0 && steps[reverseAt].Method.Name == "Select" && steps[reverseAt].Parameters.Length == 1 && steps[reverseAt].Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 }) reverseAt--;
            // (Over a source that is no array or List<T>, ReverseIterator.TryGetFirst enumerates it and disposes the enumerator before the selector runs, where the Select over that source runs it inside the enumeration: the order is seen.)
            if (reverseAt < steps.Count - 2 && steps[reverseAt].Method.Name == "Reverse" && steps[reverseAt].Args.Count == 0 && (sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType)) && steps.Take(reverseAt).All(x => x.Method.Name is "Where" or "Select" && x.Parameters.Length == 1 && x.Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 }))
            {
                var terminalName = steps[^1].Method.Name switch { "First" => "Last", "Last" => "First", "FirstOrDefault" => "LastOrDefault", _ => "FirstOrDefault" };
                var opposite = model.Compilation.GetTypeByMetadataName("System.Linq.Enumerable")!.GetMembers(terminalName).OfType<IMethodSymbol>().FirstOrDefault(m => m.Parameters.Length == 1 && m.TypeParameters.Length == 1)?.Construct(steps[^1].Method.TypeArguments[0]);
                if (opposite != null)
                {
                    var selectTerminal = steps[^1];
                    steps.RemoveAt(steps.Count - 1);
                    steps.RemoveAt(reverseAt);
                    steps.Add(selectTerminal with { Method = opposite, Parameters = opposite.Parameters.Skip(1).ToArray() });
                    terminal = terminalName;
                }
            }
        }
        if (TryVectorPredicate(steps, terminal, sourceType, cursor, model, id, longCount, out var vectorReplacement, out var vectorHelper, out var vectorReason)) { helper = vectorHelper; replacement = vectorReplacement; reason = vectorReason; return true; }
        if (!longCount && TryChunkCount(steps, terminal, sourceType, cursor, model, id, out var chunkReplacement, out var chunkHelper, out var chunkReason)) { helper = chunkHelper; replacement = chunkReplacement; reason = chunkReason; return true; }
        // Take(range) directly on an array or a List<T>, with literal bounds (a, ^a, or none) (Take.cs, Take.SpeedOpt.cs, v10.0.0): a range that is empty by its bounds is the empty sequence; two bounds from the start are the IList skip-take partition of [a, b),
        // which is what Skip(a) followed by Take(b - a) builds; a bound from the end is turned into an index with the count of the source (an array or a List is countable: TryGetNonEnumeratedCount), as TakeRangeFromEndIterator does
        // when it enumerates, and then it is the same partition. The count is read from the source variable, which has no effect; a null source is refused by the helper before the arguments are read.
        // Select stages in front of the range (Select.SpeedOpt.cs: the Select iterators of an array and a List<T> take the range as a partition with the selector composed): a range from the start is the same Skip and Take run, one with an end from the end reads
        // the count of the Select iterator (cheap, no selector) and takes the range in an iterator of its own, which ToArray, ToList, First and FirstOrDefault read element by element like the partition does.
        var rangeLead = 0;
        while (rangeLead < steps.Count - 1 && steps[rangeLead].Method.Name == "Select" && steps[rangeLead].Parameters.Length == 1 && steps[rangeLead].Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 }) rangeLead++;
        if (rangeLead < steps.Count - 1 && steps[rangeLead].Method.Name == "Take" && steps[rangeLead].Parameters.Length == 1 && steps[rangeLead].Parameters[0].Type is { Name: "Range" } rangeType && rangeType.ContainingNamespace.ToDisplayString() == "System" && steps[rangeLead].Args.Count == 1
            && steps[rangeLead].Args[0].Expression is RangeExpressionSyntax range && steps.Count > 1 && (sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType))
            && RangeBound(range.LeftOperand, 0, out var rangeStart, out var startFromEnd) && RangeBound(range.RightOperand, 0, out var rangeEnd, out var endFromEnd, absentFromEnd: true)
            && (rangeLead == 0 || !startFromEnd && !endFromEnd || terminal is "ToArray" or "ToList" or "First" or "FirstOrDefault"))
        {
            var enumerable = model.Compilation.GetTypeByMetadataName("System.Linq.Enumerable")!;
            IMethodSymbol Constructed(string operatorName) => enumerable.GetMembers(operatorName).OfType<IMethodSymbol>().First(m => m.Parameters.Length == 2 && m.Parameters[1].Type.SpecialType == SpecialType.System_Int32).Construct(steps[rangeLead].Input);
            Step Counted(IMethodSymbol method, string expression)
            {
                var argument = SyntaxFactory.ParseExpression(expression);
                syntheticArguments.Add(argument);
                return new Step(method, steps[rangeLead].Node, steps[rangeLead].Input, steps[rangeLead].Output, SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Argument(argument)), method.Parameters.Skip(1).ToArray());
            }
            var take = Constructed("Take");
            List<Step>? replacementSteps = null;
            if (startFromEnd ? rangeStart == 0 || endFromEnd && rangeEnd >= rangeStart : !endFromEnd && rangeStart >= rangeEnd) replacementSteps = [Counted(take, "0")];
            else if (!startFromEnd && !endFromEnd) replacementSteps = rangeStart == 0 ? [Counted(take, rangeEnd.ToString(System.Globalization.CultureInfo.InvariantCulture))] : [Counted(Constructed("Skip"), rangeStart.ToString(System.Globalization.CultureInfo.InvariantCulture)), Counted(take, (rangeEnd - rangeStart).ToString(System.Globalization.CultureInfo.InvariantCulture))];
            else if (Unsuppressed(cursor) is IdentifierNameSyntax sourceVariable && model.GetSymbolInfo(sourceVariable).Symbol is ILocalSymbol or IParameterSymbol)
            {
                var count = $"({sourceVariable.Identifier.ValueText} == null ? 0 : {sourceVariable.Identifier.ValueText}.{(sourceType is IArrayTypeSymbol ? "Length" : "Count")})";
                var from = $"global::System.Math.Max(0, {(startFromEnd ? $"{count} - {rangeStart}" : rangeStart.ToString(System.Globalization.CultureInfo.InvariantCulture))})";
                var to = $"global::System.Math.Min({count}, {(endFromEnd ? $"{count} - {rangeEnd}" : rangeEnd.ToString(System.Globalization.CultureInfo.InvariantCulture))})";
                replacementSteps = [Counted(Constructed("Skip"), from), Counted(take, $"global::System.Math.Max(0, {to} - {from})")];
            }
            if (replacementSteps != null)
            {
                steps.RemoveAt(rangeLead);
                steps.InsertRange(rangeLead, replacementSteps);
            }
        }
        // Take(range) with a Range held in a variable, directly on an array or a List<T> held in a variable: the same bounds as above, decided when the query runs (Take.cs: the ends of the range are an Index each, from the start or from the end of
        // a source whose count is known). The empty ranges of TakeRangeFromEndIterator (^0 start, an end from the end that does not leave the start) come out as a window whose end is not past its start.
        if (steps[0].Method.Name == "Take" && steps[0].Parameters.Length == 1 && steps[0].Parameters[0].Type is { Name: "Range" } rangeVariableType && rangeVariableType.ContainingNamespace.ToDisplayString() == "System" && steps[0].Args.Count == 1 && steps.Count > 1
            && steps[0].Args[0].Expression is IdentifierNameSyntax rangeName && model.GetSymbolInfo(rangeName).Symbol is ILocalSymbol or IParameterSymbol && Unparenthesized(cursor) is IdentifierNameSyntax rangeSource && model.GetSymbolInfo(rangeSource).Symbol is ILocalSymbol or IParameterSymbol
            && (sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType)))
        {
            var enumerable = model.Compilation.GetTypeByMetadataName("System.Linq.Enumerable")!;
            IMethodSymbol Constructed(string operatorName) => enumerable.GetMembers(operatorName).OfType<IMethodSymbol>().First(m => m.Parameters.Length == 2 && m.Parameters[1].Type.SpecialType == SpecialType.System_Int32).Construct(steps[0].Input);
            Step Counted(IMethodSymbol method, string expression)
            {
                var argument = SyntaxFactory.ParseExpression(expression);
                syntheticArguments.Add(argument);
                return new Step(method, steps[0].Node, steps[0].Input, steps[0].Output, SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Argument(argument)), method.Parameters.Skip(1).ToArray());
            }
            var r = rangeName.Identifier.ValueText; var s = rangeSource.Identifier.ValueText;
            var count = $"({s} == null ? 0 : {s}.{(sourceType is IArrayTypeSymbol ? "Length" : "Count")})";
            var from = $"global::System.Math.Max(0, {r}.Start.IsFromEnd ? {count} - {r}.Start.Value : {r}.Start.Value)";
            var to = $"global::System.Math.Min({count}, {r}.End.IsFromEnd ? {count} - {r}.End.Value : {r}.End.Value)";
            var windowSteps = new List<Step> { Counted(Constructed("Skip"), from), Counted(Constructed("Take"), $"global::System.Math.Max(0, {to} - {from})") };
            steps.RemoveAt(0);
            steps.InsertRange(0, windowSteps);
        }
        // Take(a..b) after Where stages (an iterator): the BCL takes the range of an iterator as Take(b) followed by Skip(a) (TakeIteratorRange), over the same first b elements of the Where, whatever the source is.
        var rangeAt = steps.FindIndex(s => s.Method.Name == "Take" && s.Parameters.Length == 1 && s.Parameters[0].Type is { Name: "Range" } rt && rt.ContainingNamespace.ToDisplayString() == "System");
        if (rangeAt > 0 && steps.Take(rangeAt).All(s => s.Method.Name == "Where") && steps[rangeAt].Args.Count == 1 && steps[rangeAt].Args[0].Expression is RangeExpressionSyntax laterRange && rangeAt < steps.Count - 1
            && RangeBound(laterRange.LeftOperand, 0, out var laterStart, out var laterStartFromEnd) && RangeBound(laterRange.RightOperand, 0, out var laterEnd, out var laterEndFromEnd, absentFromEnd: true)
            && (!laterStartFromEnd && !laterEndFromEnd || laterStartFromEnd && laterEndFromEnd && laterEnd == 0))
        {
            var enumerable = model.Compilation.GetTypeByMetadataName("System.Linq.Enumerable")!;
            IMethodSymbol Constructed(string operatorName) => enumerable.GetMembers(operatorName).OfType<IMethodSymbol>().First(m => m.Parameters.Length == 2 && m.Parameters[1].Type.SpecialType == SpecialType.System_Int32).Construct(steps[rangeAt].Input);
            Step Literal(IMethodSymbol method, int value) => new Step(method, steps[rangeAt].Node, steps[rangeAt].Input, steps[rangeAt].Output, SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Argument(SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(value)))), method.Parameters.Skip(1).ToArray());
            syntheticArguments.Add(steps[rangeAt].Node);
            // ^s.. after Where stages (no count): TakeRangeFromEndIterator with a start and an end from the end of 0, which is the iterator TakeLast(s) is made of (TakeLast.cs).
            var laterSteps = laterStartFromEnd ? (laterStart == 0 ? [Literal(Constructed("Take"), 0)] : [Literal(Constructed("TakeLast"), laterStart)]) : laterStart >= laterEnd ? [Literal(Constructed("Take"), 0)] : laterStart == 0 ? [Literal(Constructed("Take"), laterEnd)] : new List<Step> { Literal(Constructed("Take"), laterEnd), Literal(Constructed("Skip"), laterStart) };
            steps.RemoveAt(rangeAt);
            steps.InsertRange(rangeAt, laterSteps);
        }
        // GroupBy, Join, ... .Take(n).ElementAt(k) with literal n and k < n: IEnumerableSkipTakeIterator.TryGetElementAt checks the index against the limit before it reads anything, and for an index inside it asks the iterator in front for the
        // element at min + index: the same as ElementAt(k) of that iterator, so the Take is not part of the query. (An index outside the limit answers without reading the source, which is not planned here.)
        if (terminal is "ElementAt" or "ElementAtOrDefault" && steps.Count >= 3 && steps[^2].Method.Name == "Take" && steps[^2].Args.Count == 1 && steps[^1].Args.Count == 1 && steps[^2].Args[0].Expression is LiteralExpressionSyntax { Token.Value: int takeLimit }
            && steps[^1].Args[0].Expression is LiteralExpressionSyntax { Token.Value: int elementIndex } && elementIndex >= 0 && elementIndex < takeLimit && steps[^2].Parameters[0].Type.SpecialType == SpecialType.System_Int32
            && steps.Take(steps.Count - 2).Any(x => x.Method.Name is "GroupBy" or "Join" or "GroupJoin" or "LeftJoin" or "RightJoin") && steps.Take(steps.Count - 2).All(x => x.Method.Name is "GroupBy" or "Join" or "GroupJoin" or "LeftJoin" or "RightJoin" or "Where" or "Select" or "SelectMany"))
            steps.RemoveAt(steps.Count - 2);
        // OrderBy(...).Contains(value) (OrderedEnumerable.SpeedOpt.cs, v10.0.0: OrderedIterator.Contains is `_source.Contains(value)`): the ordering is never run, no key selector is called, so the ordering stages are not part of the query.
        if (terminal == "Contains" && steps[^1].Args.Count == 1 && steps.Count >= 2 && IsOrderStageOf(steps[^2]))
        {
            var orderStart = steps.Count - 1;
            while (orderStart > 0 && IsOrderStageOf(steps[orderStart - 1])) orderStart--;
            if (steps[orderStart].Method.Name is not ("ThenBy" or "ThenByDescending") && steps.Skip(orderStart).Take(steps.Count - 1 - orderStart).All(s => s.Args.All(a => a.Expression is LambdaExpressionSyntax || a.Expression is IdentifierNameSyntax || IsFrameworkComparerMember(a.Expression, model))))
                steps.RemoveRange(orderStart, steps.Count - 1 - orderStart);
        }
        // ElementAt(Index) after Select stages over an array or a List<T> held in a local (ElementAt.cs, Select.SpeedOpt.cs, v10.0.0): an Index from the start is the int overload, one from the end asks the source of the projection for its count (the Select iterators
        // of an array and a List<T> have a cheap one, and it calls no selector) and calls the int overload with count - value, which selects only the element it returns. So the stage is the int overload with that position.
        if (steps.Count >= 2 && terminal is "ElementAt" or "ElementAtOrDefault" && steps[^1].Args.Count == 1 && steps[^1].Args[0].NameColon == null && steps[^1].Parameters[0].Type is { Name: "Index" } selectIndexType && selectIndexType.ContainingNamespace.ToDisplayString() == "System"
            && IndexOperand(steps[^1].Args[0].Expression) && steps.Take(steps.Count - 1).All(s => s.Method.Name == "Select" && s.Parameters.Length == 1 && s.Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 } || s.Method.Name is "Skip" or "Take" && s.Args.Count == 1 && s.Args[0].NameColon == null && (s.Args[0].Expression is LiteralExpressionSyntax || s.Args[0].Expression is IdentifierNameSyntax))
            && (sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType)) && Unparenthesized(cursor) is IdentifierNameSyntax selectSource && model.GetSymbolInfo(selectSource).Symbol is ILocalSymbol or IParameterSymbol)
        {
            var lastStep = steps[^1];
            var intOverload = model.Compilation.GetTypeByMetadataName("System.Linq.Enumerable")!.GetMembers(terminal).OfType<IMethodSymbol>().First(m => m.Parameters.Length == 2 && m.Parameters[1].Type.SpecialType == SpecialType.System_Int32).Construct(lastStep.Input);
            // The count of the partition the Skip and Take stages make (their windows fold over the count of the source; a count of zero or less skips nothing and takes nothing).
            var windowCount = $"({selectSource.Identifier.ValueText} == null ? 0 : {selectSource.Identifier.ValueText}.{(sourceType is IArrayTypeSymbol ? "Length" : "Count")})";
            foreach (var windowStep in steps.Take(steps.Count - 1).Where(s => s.Method.Name is "Skip" or "Take"))
                windowCount = windowStep.Method.Name == "Skip" ? $"global::System.Math.Max(0, {windowCount} - global::System.Math.Max(0, {windowStep.Args[0].Expression}))" : $"global::System.Math.Min({windowCount}, global::System.Math.Max(0, {windowStep.Args[0].Expression}))";
            var position = SyntaxFactory.ParseExpression($"(({lastStep.Args[0].Expression}).IsFromEnd ? {windowCount} - ({lastStep.Args[0].Expression}).Value : ({lastStep.Args[0].Expression}).Value)");
            syntheticArguments.Add(position);
            steps[^1] = new Step(intOverload, lastStep.Node, lastStep.Input, lastStep.Output, SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Argument(position)), intOverload.Parameters.Skip(1).ToArray());
        }
        if (steps.Count >= 3 && TryRewriteSelectStageTerminal(steps, cursor, sourceType!, model, id, longCount, out replacement, out helper, out reason)) return true;
        if (steps.Count >= 3 && TryRewriteSelectAppendTerminal(steps, cursor, sourceType!, model, id, longCount, out replacement, out helper, out reason)) return true;
        // A run of Append and Prepend over an array or a List<T> directly before a terminal the BCL answers from the iterator (QueryPlanner.AppendTerminals.cs).
        if (steps.Count >= 2 && steps.Take(steps.Count - 1).All(s => s.Method.Name is "Append" or "Prepend") && TryRewriteAppendTerminal(steps, cursor, sourceType!, model, id, longCount, out replacement, out helper, out reason)) return true;
        if (TryRewriteRangeTerminal(steps, cursor, model, id, longCount, out replacement, out helper, out reason)) return true;
        if (steps.Count >= 3 && !longCount && TryRewriteStageTerminal(steps, cursor, sourceType!, model, id, out replacement, out helper, out reason)) return true;
        if (steps.Count >= 3 && steps[0].Method.Name == "Concat" && TryRewriteConcatManyTerminal(steps, cursor, sourceType!, model, id, longCount, out replacement, out helper, out reason)) return true;
        if (steps.Count >= 3 && !longCount && TryRewriteWindowConcatTerminal(steps, cursor, sourceType!, model, id, out replacement, out helper, out reason)) return true;
        if (steps.Count == 2 && steps[0].Method.Name == "Concat" && TryRewriteConcatTerminal(steps, cursor, sourceType!, model, id, longCount, out replacement, out helper, out reason)) return true;
        if (steps.Count == 2 && !longCount && steps[0].Method.Name == "Reverse" && TryRewriteReverseTerminal(steps, cursor, sourceType!, id, out replacement, out helper, out reason)) return true;
        if (steps.Count == 1 && steps[0].Method.Name == "SequenceEqual" && TryRewriteSequenceEqualTerminal(steps, cursor, model, id, out replacement, out helper, out reason)) return true;
        if (steps.Count == 2 && !longCount && steps[0].Method.Name == "Union" && TryRewriteUnionTerminal(steps, cursor, sourceType!, model, id, out replacement, out helper, out reason)) return true;
        if (steps.Count == 2 && steps[0].Method.Name == "DefaultIfEmpty" && TryRewriteDefaultTerminal(steps, cursor, sourceType!, model, id, longCount, out replacement, out helper, out reason)) return true;
        // OrderBy(...).Count() (OrderedEnumerable.SpeedOpt.cs, v10.0.0: OrderedIterator.GetCount(false) is the count of the iterator in front, or _source.Count()): no key selector is called, so the ordering stages are not part of the query.
        // OrderBy(...).Any() asks GetCount(onlyIfCheap: true): over an array or List<T> with only Select stages in front that is the count, again without the ordering (a Where in front gives -1, and the BCL scans with TryGetFirst: the scan below).
        if (steps[^1].Method.Name == "Count" && steps[^1].Args.Count == 0 && steps.Count >= 2 && IsOrderStageOf(steps[^2]) || steps[^1].Method.Name == "Any" && steps[^1].Args.Count == 0 && steps.Count >= 2 && IsOrderStageOf(steps[^2]) && !anyScanOverGroups && (sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType)))
        {
            var orderStart = steps.Count - 1;
            while (orderStart > 0 && IsOrderStageOf(steps[orderStart - 1])) orderStart--;
            if (steps[orderStart].Method.Name is not ("ThenBy" or "ThenByDescending") && steps.Skip(orderStart).Take(steps.Count - 1 - orderStart).All(s => s.Args.All(a => a.Expression is LambdaExpressionSyntax || a.Expression is IdentifierNameSyntax || IsFrameworkComparerMember(a.Expression, model))) &&
                (steps[^1].Method.Name == "Count" || steps.Take(orderStart).All(s => s.Method.Name == "Select")))
                steps.RemoveRange(orderStart, steps.Count - 1 - orderStart);
        }
        // A List<T> source whose chain starts with Skip or Take: the leading run of Skip, Take and Select is the BCL's IList partition iterator (QueryPlanner.ListPartition.cs).
        var runLength = 0;
        // An array is an IList<T> to the BCL too: Last, ElementAt and their default forms read the window of the partition by index (an array source is otherwise the fused loop, which reproduces the other terminals).
        // Select stages first, then a Skip or a Take (Select.SpeedOpt.cs: ArraySelectIterator and ListSelectIterator turn Skip and Take into the same IList skip-take partition with the selector composed onto it, so a skipped element is never
        // selected): over an array or a List<T> that is the same run as one that starts with the Skip or Take.
        var selectLead = 0;
        while (selectLead < steps.Count - 1 && steps[selectLead].Method.Name == "Select" && IsPartitionStep(steps[selectLead])) selectLead++;
        var windowAfterSelect = selectLead > 0 && selectLead < steps.Count - 1 && steps[selectLead].Method.Name is "Skip" or "Take" or "TakeLast" && (IsPartitionList(sourceType) || sourceType is IArrayTypeSymbol { Rank: 1 }) && (terminal is "ToArray" or "ToList" or "First" or "FirstOrDefault" || !steps.Any(s => s.Method.Name == "TakeLast"));
        if ((IsPartitionList(sourceType) || sourceType is IArrayTypeSymbol { Rank: 1 } && terminal is "Last" or "LastOrDefault" or "ElementAt" or "ElementAtOrDefault" or "ToDictionary") && steps[0].Method.Name is "Skip" or "Take" || (steps[0].Method.Name == "TakeLast" && steps.Count > 1 && (IsPartitionList(sourceType) || sourceType is IArrayTypeSymbol { Rank: 1 }) && terminal is not ("ToArray" or "ToList")) || windowAfterSelect)
            while (runLength < steps.Count - 1 && IsPartitionStep(steps[runLength]) && (steps[runLength].Method.Name != "TakeLast" || steps.Take(runLength).All(q => q.Method.Name == "Select"))) runLength++;
        // A List<T> window of Skip and Take (nothing else) directly before Append, Prepend, DefaultIfEmpty, Chunk, Concat, Union, UnionBy or Zip is the same IList partition iterator as over an array (SkipTake.SpeedOpt.cs
        // IListSkipTakeIterator over the list: the count is the live Count of the list, the copy a slice of its span): the phase loop below takes the window as its upstream, as it does for an array.
        if (runLength > 0 && (IsListType(sourceType) || sourceType is IArrayTypeSymbol { Rank: 1 }) && runLength < steps.Count - 1 && steps[runLength].Method.Name is "Append" or "Prepend" or "DefaultIfEmpty" or "Chunk" or "Concat" or "Union" or "UnionBy" or "Zip" && IsWindowSelectLead(steps, runLength)) runLength = 0;
        if (runLength > 0)
        {
            if (steps.Count - 1 == runLength && !longCount && PartitionTerminals.Contains(terminal))
            {
                if (TryRewriteListPartition(steps, runLength, cursor, sourceType!, model, id, out replacement, out helper, out reason)) return true;
                if (reason.Length != 0) return false;
            }
            var other = steps.Skip(runLength).Take(steps.Count - 1 - runLength).FirstOrDefault(x => x.Method.Name is not ("Where" or "Select" or "Skip" or "Take"));
            if (other != null)
            { reason = $"{other.Method.Name} after a Skip, Take and Select run over a List<T>: the BCL asks the partition iterator for its count (TryGetNonEnumeratedCount, GetCount) or copies from it before it enumerates (BCL fallback)"; return false; }
            if (steps.Count - 1 == runLength && (longCount || terminal is "Contains" or "ToHashSet" or "ToDictionary"))
            { reason = $"{(longCount ? "LongCount" : terminal)} directly after a Skip, Take and Select run over a List<T> is answered by the BCL from the partition iterator (ICollection.Contains and IndexOf, the HashSet and Dictionary capacity from Count): not ported yet (BCL fallback)"; return false; }
        }
        // One run of Append and Prepend calls in the middle of a chain (batch A2): the BCL's AppendPrependIterator yields the prepended items, then enumerates its source (created only then), then yields the appended
        // items; the stages after it see all of them. The loop below is a three-phase state machine over exactly that (QueryPlanner "mid-run"), for array and List<T> sources whose stages before the run are Where or Select
        // and whose stages after it are Where, Skip and Take (and Select when the terminal only consumes): those iterators enumerate through MoveNext.
        var midRunStart = -1; var midRunEnd = -1;
        var chunkDirect = false;
        var concatToList = false;
        var unionToList = false;
        var midStageDirect = false;
        {
            var first = steps.FindIndex(s => s.Method.Name is "Append" or "Prepend" or "DefaultIfEmpty" or "Chunk" or "Concat" or "Union" or "UnionBy" or "Zip");
            // A Concat first over arrays with an array second operand keeps its loop over the operands (below); everything else is the phase loop.
            var keepsArrayConcat = first == 0 && steps[0].Method.Name is "Concat" or "Union" or "UnionBy" or "Zip" && sourceType is IArrayTypeSymbol && steps[0].Args.Count >= 1 && (steps[0].Method.Name != "Zip" || steps[0].Args.Count == 2 && steps[0].Method.TypeArguments.Length == 3 && steps[0].Parameters[^1].Type.TypeKind == TypeKind.Delegate) && model.GetTypeInfo(steps[0].Args[0].Expression).Type is IArrayTypeSymbol && steps.Count <= 2 && (terminal is "ToArray" or "ToList" || ConsumingTerminal(terminal) && steps[0].Method.Name is "Concat" or "Zip")
                || first >= 0 && steps[first].Method.Name == "Zip" && steps[first].Args.Count is < 1 or > 2
                || first >= 0 && steps[first].Method.Name is "Union" or "UnionBy" && steps.Count(x => x.Method.Name is "Union" or "UnionBy") > 1;
            if (first >= 0 && !keepsArrayConcat && (sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType) || first == 0) && runLength == 0)
            {
                var end = first;
                if (steps[first].Method.Name is "DefaultIfEmpty" or "Chunk" or "Union" or "UnionBy" or "Zip") end = first + 1;
                else if (steps[first].Method.Name == "Concat") while (end < steps.Count - 1 && steps[end].Method.Name == "Concat" && steps[end].Args.Count == 1) end++;
                else while (end < steps.Count - 1 && steps[end].Method.Name is "Append" or "Prepend") end++;
                var downstream = steps.Skip(end).Take(Math.Max(steps.Count - 1 - end, 0)).ToList();
                // A window in front of the stage (Skip and Take of an array, nothing else): the BCL builds a partition iterator over the array, whose elements, counts and ends are those of the array, so the stage sees the elements of the window and
                // nothing else can be told apart. A Take that has taken its count ends the phase of the source before the next MoveNext (IEnumerableSkipTakeIterator) and a count of zero or less never enumerates the source.
                var windowPrefix = first > 0 && (sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType)) && steps.Take(first).All(IsIntWindowStep);
                // A window followed by Select calls (the IList skip-take Select iterator): the stage after it enumerates that iterator, which applies the selectors to the elements of the window only, in order, so the stage sees the window
                // through the loop below with the selectors after the counters; Count and the other terminals the BCL answers from its count are not the loop (the stage terminals above take those).
                var windowSelect = first > 0 && !windowPrefix && (sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType)) && IsWindowSelectLead(steps, first) && steps[first].Method.Name is "Concat" or "Append" or "Prepend" && terminal is "ToArray" or "ToList";
                var upstreamOnly = windowPrefix || windowSelect || steps.Take(first).All(x => x.Method.Name is "Where" or "Select");
                var consumesAll = terminal is "Sum" or "Min" or "Max" or "Average" or "Aggregate" or "All";
                var predicateTerminal = terminal is "Count" or "Any" or "First" or "FirstOrDefault" or "Single" or "SingleOrDefault" or "Last" or "LastOrDefault" && steps[^1].Parameters.Length > 0 && steps[^1].Parameters[0].Type.TypeKind == TypeKind.Delegate;
                // A Select directly after an iterator (Append, Prepend, DefaultIfEmpty) is the BCL's IteratorSelectIterator, which presizes from the count; after a Where it is fused into it, and after a Chunk (a C# iterator) it is plain.
                var kindIsChunk = steps[first].Method.Name is "Chunk" or "Zip";
                var stageKinds = steps[first].Method.Name is "Append" or "Prepend" or "DefaultIfEmpty" or "Concat" or "Chunk";
                bool SelectsOk() => kindIsChunk || downstream.Count == 0 || downstream.Select((x, k) => x.Method.Name != "Select" || k > 0 && downstream[0].Method.Name == "Where").All(ok => ok);
                var plainTerminal = terminal is "ToArray" or "ToList" && SelectsOk()
                    || terminal is "Count" or "Any" or "First" or "FirstOrDefault" or "Single" or "SingleOrDefault" && steps[^1].Args.Count == 0 && downstream.All(x => x.Method.Name == "Where")
                    // A single Select after the stage (IteratorSelectIterator): Count enumerates the stage and runs the selector on every item, First asks the stage for its first element and runs the selector on it.
                    || terminal is "Count" or "First" or "FirstOrDefault" && steps[^1].Args.Count == 0 && downstream.Count == 1 && downstream[0].Method.Name == "Select" && stageKinds;
                var downstreamOnly = downstream.All(x => x.Method.Name == "Where" || x.Method.Name is "Skip" or "Take" || x.Method.Name == "Select" && (consumesAll || predicateTerminal || SelectsOk() || downstream.Count == 1 && terminal is "Count" or "First" or "FirstOrDefault" && steps[^1].Args.Count == 0));
                var noneElse = !steps.Where((x, i) => (i < first || i >= end) && x.Method.Name is "Append" or "Prepend" or "DefaultIfEmpty" or "Chunk" or "Concat" or "Union" or "UnionBy" or "Zip").Any();
                // The stage directly before a terminal that only enumerates (the BCL has no override for it on these iterators): the same phase loop with nothing after the stage.
                // DefaultIfEmpty returns a non-empty array itself, and the BCL scans an IList from its end for Last with a predicate (Last.cs TryGetLast): the prelude of that scan is emitted below for an array source with
                // nothing before the stage and nothing after it; every other source reaches Last as an iterator, which is scanned forward.
                var lastOverDefault = false;
                // Chunk is a compiler iterator, not an Iterator<T>: Count, LongCount, Any, First, Last, ElementAt and Contains have no override for it, so they enumerate it (Count.cs, AnyAll.cs, First.cs, Last.cs, ElementAt.cs, Contains.cs:
                // TryGetFirstNonIterator, TryGetLastNonIterator, TryGetElementAtNonIterator, ContainsIterate).
                chunkDirect = steps[first].Method.Name == "Chunk" && (sourceType is not IArrayTypeSymbol || first == 0 && sourceType is IArrayTypeSymbol { Rank: 1 }) && !(terminal is "Count" or "Any" && steps.Count == 2 && sourceType is IArrayTypeSymbol) && (terminal is "Count" or "Any" or "First" or "FirstOrDefault" or "Last" or "LastOrDefault" && steps[^1].Args.Count == 0 || terminal is "ElementAt" or "ElementAtOrDefault" or "Contains" && steps[^1].Args.Count == 1 && steps[^1].Args[0].NameColon == null && (terminal == "Contains" || steps[^1].Parameters[0].Type.SpecialType == SpecialType.System_Int32));
                // ToDictionary right after the stage (nothing before it): the BCL asks the iterator for its cheap count (TryGetNonEnumeratedCount) and sizes the table with it; the capacity is computed in the init below.
                var dictionaryDirect = terminal == "ToDictionary" && (first == 0 || windowPrefix) && (sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType) || first == 0 && steps[0].Method.Name == "Chunk" && IsUserSealedCollection(sourceType)) && (steps[first].Method.Name is "Append" or "Prepend" or "DefaultIfEmpty" or "Chunk" && (first == 0 || steps[first].Method.Name != "Chunk")
                    || steps[first].Method.Name == "Concat" && end == first + 1 && steps[first].Args.Count == 1 && model.GetTypeInfo(steps[first].Args[0].Expression).Type is { } concatOperand && (concatOperand is IArrayTypeSymbol { Rank: 1 } || IsListType(concatOperand)));
                // A stage with a Where or Select in front of it, directly before Count, LongCount, First, Any or ElementAt: the iterators in front hand the terminal to their source in a way that is the same reads in the same order as the loop
                // (GetCount(false) of AppendPrepend, DefaultIfEmpty, Concat and of the Where and Select iterators enumerates and runs every predicate and selector; TryGetFirst asks the source for its first element, a Select runs one selector).
                // Any over a Select asks for the cheap count (no selector runs) and Last is answered from the end or from the item, and Contains tests the added items first: those are not the loop.
                var firstArgument = steps[^1].Args.Count == 1 && steps[^1].Args[0].NameColon == null;
                var upstreamWhereOnly = windowPrefix || steps.Take(first).All(x => x.Method.Name == "Where");
                // Concat asks its operands for TryGetNonEnumeratedCount, so a Select in front of it answers Count from its cheap count and runs no selector: that is the helper of QueryPlanner.StageTerminals.cs, not the loop.
                var stageDirect = first > 0 && stageKinds && (terminal == "Count" && steps[^1].Args.Count == 0 && !(steps[first].Method.Name == "Concat" && !upstreamWhereOnly) || terminal is "First" or "FirstOrDefault" && steps[^1].Args.Count == 0
                    || terminal == "Any" && steps[^1].Args.Count == 0 && upstreamWhereOnly
                    || terminal is "ElementAt" or "ElementAtOrDefault" && firstArgument && steps[^1].Parameters[0].Type.SpecialType == SpecialType.System_Int32 && (steps[first].Method.Name == "Chunk" || upstreamWhereOnly)
                    // Chunk is a compiler iterator: Last and Contains have no override for it and enumerate it, whatever is in front.
                    || steps[first].Method.Name == "Chunk" && (terminal is "Last" or "LastOrDefault" && steps[^1].Args.Count == 0 || terminal == "Contains" && firstArgument));
                // Zip and UnionBy are compiler iterators (ZipIterator, UnionByIterator): no Iterator<T> override answers anything for them, so every terminal enumerates them, whatever is in front.
                var enumeratesAll = steps[first].Method.Name is "Zip" or "UnionBy";
                // UnionIterator (Union.SpeedOpt.cs) enumerates for Last (the base TryGetLast) and Count (FillSet); First, Any, ElementAt and Contains ask its operands, which is QueryPlanner.UnionTerminals.cs.
                var zipDirect = steps[first].Method.Name == "Union" && terminal is "Count" or "Last" or "LastOrDefault" && steps[^1].Args.Count == 0 || enumeratesAll && (terminal is "ToArray" or "ToList" or "Count" or "LongCount" or "Any" or "First" or "FirstOrDefault" or "Last" or "LastOrDefault" && steps[^1].Args.Count == 0 || terminal is "ElementAt" or "ElementAtOrDefault" or "Contains" && firstArgument && (terminal == "Contains" || steps[^1].Parameters[0].Type.SpecialType == SpecialType.System_Int32));
                midStageDirect = stageDirect || zipDirect;
                // Concat2Iterator.ToArray and UnionIterator.ToArray enumerate the operands in order (the one that is no collection through the builder, the others copied) and return an array of exactly the elements: the loop reads the same elements in the same order.
                var arrayOfStage = first > 0 && terminal == "ToArray" && steps[first].Method.Name is "Concat" or "Union";
                // ToList directly after a Concat behind Where and Select stages (ConcatIterator.ToList, Concat.SpeedOpt.cs): a list of the cheap count of both operands when both have one (a Select over an array or a List counts without running the selector, a Where has none),
                // an empty one otherwise, then each operand added with AddRange (a collection is copied by its count and CopyTo in one growth). The operand is an array or a List<T>, so its count is cheap; the source an array or a List<T>.
                concatToList = first > 0 && terminal == "ToList" && steps[first].Method.Name == "Concat" && steps[first].Args.Count == 1 && (sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType))
                    && (windowPrefix || windowSelect || steps.Take(first).All(x => x.Method.Name is "Where" or "Select" && x.Parameters.Length == 1 && x.Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 }))
                    && model.GetTypeInfo(steps[first].Args[0].Expression).Type is { } concatListOperand && (concatListOperand is IArrayTypeSymbol { Rank: 1 } || IsListType(concatListOperand));
                // UnionIterator.ToList is `new List<T>(FillSet())`: a set filled by UnionWith over the operands in order (no initial capacity), then a list of exactly its elements in the order the set holds them (the order they were added).
                unionToList = first > 0 && terminal == "ToList" && steps[first].Method.Name == "Union";
                var directGeneric = stageDirect || zipDirect || arrayOfStage || concatToList || unionToList || dictionaryDirect || chunkDirect || consumesAll || predicateTerminal || terminal is "MinBy" or "MaxBy" or "ToHashSet" or "Single" or "SingleOrDefault" || terminal == "Contains" && steps[^1].Args.Count == 2;
                // Select calls after Chunk or Zip (compiler iterators, so the Select is IEnumerableSelectIterator): GetCount(true) is -1, so Any asks TryGetFirst and runs the selector on the first element; Contains, ToHashSet, MinBy, MaxBy,
                // First, Single and the default-value forms enumerate the Select iterator and run the selector on every element they read, which is the loop. (Last, ElementAt and Count after them are picked or counted by that iterator itself.)
                var selectsOnly = downstream.Count > 0 && downstream.All(x => x.Method.Name == "Select");
                // ToDictionary asks the Select iterator over a compiler iterator for its count (TryGetNonEnumeratedCount: GetCount(true) is -1), finds none and enumerates into a table of the default size; Last and ElementAt are picked by that iterator
                // (IEnumerableSelectIterator.TryGetLast and TryGetElementAt read the source and apply the selectors to the picked element only: the pick below).
                var chunkSelectTerminal = kindIsChunk && selectsOnly && (terminal is "Any" or "First" or "FirstOrDefault" or "Single" or "SingleOrDefault" or "ToHashSet" or "Contains" or "MinBy" or "MaxBy" or "ToDictionary"
                    || terminal is "Last" or "LastOrDefault" && steps[^1].Args.Count == 0 || terminal is "ElementAt" or "ElementAtOrDefault" && firstArgument && steps[^1].Parameters[0].Type.SpecialType == SpecialType.System_Int32);
                if (!lastOverDefault && end < steps.Count - 1 && upstreamOnly && downstreamOnly && noneElse && (consumesAll || predicateTerminal || plainTerminal || chunkSelectTerminal) || !lastOverDefault && end == steps.Count - 1 && upstreamOnly && noneElse && directGeneric) { midRunStart = first; midRunEnd = end; }
            }
        }
        var midRun = midRunStart >= 0;
        listWindowSource = midRun && midRunStart > 0 && IsListType(sourceType) && IsWindowSelectLead(steps, midRunStart);
        chunkDirect &= midRun && midRunEnd == steps.Count - 1;
        concatToList &= midRun && midRunEnd == steps.Count - 1;
        unionToList &= midRun && midRunEnd == steps.Count - 1;
        unionFillSet = unionToList;
        concatRangeSecond = concatToList;
        midStageDirect &= midRun && midRunEnd == steps.Count - 1;
        // FirstOrDefault, LastOrDefault and SingleOrDefault take an optional predicate and an optional default value (a last parameter that is not a delegate).
        var terminalStep = steps[^1];
        var defaultAt = terminal is "FirstOrDefault" or "LastOrDefault" or "SingleOrDefault" && terminalStep.Parameters.Length != 0 && terminalStep.Parameters[^1].Type.TypeKind != TypeKind.Delegate ? terminalStep.Parameters.Length - 1 : -1;
        var predCount = terminalStep.Args.Count - (defaultAt >= 0 ? 1 : 0);
        var defaultValue = defaultAt >= 0 ? $"__arg{steps.Count - 1}_{defaultAt}" : "default!";
        // After a Join, LeftJoin, RightJoin, GroupJoin (C# iterator methods), or a Distinct, DistinctBy, Intersect, Except, IntersectBy, ExceptBy (set iterators that enumerate), and Where stages only, the BCL reaches the end or the index by enumerating:
        // Last and ElementAt are the loop itself (a Select or a partition in between lets the BCL skip selector or partition work).
        var plainHead = steps.Count >= 2 && steps[0].Method.Name is "Join" or "LeftJoin" or "RightJoin" or "GroupJoin" or "GroupBy" or "Distinct" or "DistinctBy" or "Intersect" or "Except" or "IntersectBy" or "ExceptBy" && steps.Skip(1).Take(steps.Count - 2).All(p => p.Method.Name == "Where");
        // Select stages directly before the terminal. The BCL's Select iterators (System.Linq Select.SpeedOpt.cs, Where.SpeedOpt.cs) answer Last, ElementAt and First by picking the element first and applying the selectors to that one element only
        // (Array and List sources read the end or the index directly, a Where in front scans from the end for Last), Any of a Select over an array or List from the count (GetCount(onlyIfCheap: true)) and Count by calling the selectors for every element.
        // Stages in front of a join that only filter or skip the elements the join takes one at a time (Distinct and DistinctBy keep their set, Skip and Take count): the JoinIterator reads the iterator they make element by element.
        static bool JoinPrefixStage(Step stage) => PlainStage(stage) || stage.Method.Name is "Distinct" or "DistinctBy" or "Skip" or "Take";
        static bool LoopPrefixStage(Step stage) => PlainStage(stage) || stage.Method.Name == "SelectMany";
        static bool PlainStage(Step stage) => stage.Method.Name is "Where" or "Select" && stage.Parameters.Length == 1 && stage.Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 };
        // Last of a GroupBy (an Iterator<T>) followed by Select and Take stages: IteratorSelectIterator.Take(count) hands the Take to the iterator under the Select (Select.SpeedOpt.cs, v10.0.0), so the Takes run first and the selectors only see the
        // element TryGetLast picks: the chain is planned with the Take stages in front of the Select stages.
        if (terminal is "Last" or "LastOrDefault" && steps[^1].Args.Count == 0 && steps[0].Method.Name == "GroupBy" && steps.Count >= 4 && steps.Take(steps.Count - 1).Skip(1).All(s => PlainStage(s) && s.Method.Name == "Select" || s.Method.Name == "Take" && s.Args.Count == 1 && s.Parameters[0].Type.SpecialType == SpecialType.System_Int32)
            && steps.Skip(1).Take(steps.Count - 2).Any(s => s.Method.Name == "Take") && steps.Skip(1).Take(steps.Count - 2).Any(s => s.Method.Name == "Select"))
        {
            var selectInput = steps.Skip(1).First(s => s.Method.Name == "Select").Input;
            var middle = steps.Skip(1).Take(steps.Count - 2).ToList();
            var takes = middle.Where(s => s.Method.Name == "Take").Select(s => s with { Method = s.Method.ConstructedFrom.Construct(selectInput), Input = selectInput, Output = selectInput }).ToList();
            var selects = middle.Where(s => s.Method.Name == "Select").ToList();
            var reordered = new List<Step> { steps[0] };
            reordered.AddRange(takes); reordered.AddRange(selects); reordered.Add(steps[^1]);
            steps.Clear(); steps.AddRange(reordered);
        }
        var selectTail = 0;
        while (selectTail < steps.Count - 1 && steps[steps.Count - 2 - selectTail].Method.Name == "Select" && PlainStage(steps[steps.Count - 2 - selectTail])) selectTail++;
        var preSelect = steps.Count - 1 - selectTail;
        var groupAt = steps.FindIndex(s => s.Method.Name == "GroupBy");
        var joinAt = steps.FindIndex(s => s.Method.Name is "Join" or "GroupJoin" or "LeftJoin" or "RightJoin");
        // A second Join, LeftJoin or GroupJoin after the first one (and Where and Select stages between them): the JoinIterator of the second reads the iterator of the first one element at a time, so the second join is
        // emitted inside the match loop of the first (its own lookup, built when its first outer element arrives, after the first element went through every stage in front of it).
        var join2At = joinAt >= 0 && groupAt < 0 && steps[joinAt].Method.Name != "RightJoin" ? steps.FindIndex(joinAt + 1, s => s.Method.Name is "Join" or "GroupJoin" or "LeftJoin" or "RightJoin") : -1;
        if (join2At >= 0 && (steps[join2At].Method.Name == "RightJoin" || !steps.Skip(joinAt + 1).Take(join2At - joinAt - 1).All(x => PlainStage(x) || x.Method.Name is "Take" or "Skip" or "SelectMany") || steps.Skip(join2At + 1).Take(steps.Count - join2At - 2).Any(s => s.Method.Name is "Join" or "GroupJoin" or "LeftJoin" or "RightJoin" or "GroupBy"))) join2At = -1;
        var join2Used = false;
        // The loops that the stages after the head open inside the main loop (a SelectMany, the match loop of a second Join or LeftJoin): a stage jumps to the end of the body of the loop it is in, the last level is __next.
        var loopsTotal = steps.Where((x, k) => x.Method.Name == "SelectMany" && k > (groupAt >= 0 ? groupAt : joinAt < 0 ? -1 : joinAt) || k == join2At && x.Method.Name != "GroupJoin").Count();
        var loopsOpened = 0;
        // The same for the stages in front of a join or a GroupBy: the loops they open (a SelectMany) are around the join or the group fill, and each of those stages jumps to the end of its own loop body (__pfx{level}).
        var prefixEnd = joinAt > 0 ? joinAt : groupAt > 0 ? groupAt : 0;
        var prefixLoopsTotal = steps.Where((x, k) => k < prefixEnd && x.Method.Name == "SelectMany").Count();
        var prefixLoopsOpened = 0;
        var prefixLoopCloses = new List<string>();
        // The end of the prefix stages, innermost loop first: its label, the closer of each loop, the label of the level around it (the single label of the stages before it when no loop was opened).
        string PrefixEnd(string legacy)
        {
            if (prefixLoopsTotal == 0) return legacy + ":;\n";
            var text = new StringBuilder($"__pfx{prefixLoopCloses.Count}:;\n");
            for (var level = prefixLoopCloses.Count - 1; level >= 0; level--) text.Append(prefixLoopCloses[level]).Append($"\n__pfx{level}:;\n");
            return text.ToString();
        }
        var loopCloses = new List<string>();
        var takeLevels = new Dictionary<int, int>();
        // A GroupBy after a join (and Where and Select between them): the BCL's Lookup.Create enumerates the join iterator, so the lookup is filled inside the match loop of the join, the groups are read afterwards.
        var joinGroup = joinAt >= 0 && groupAt > joinAt && steps[groupAt].Method.Name == "GroupBy" && (steps[joinAt].Method.Name != "RightJoin" || joinAt == 0) && steps.Skip(joinAt + 1).Take(groupAt - joinAt - 1).All(PlainStage);
        var betweenOps = new StringBuilder();
        // Concat after a join (and Where and Select stages between them and after): the ConcatIterator reads the join to its end, then the second sequence; the stages and the terminal after the Concat are emitted twice, once inside the
        // loops of the join and once in a loop over the second sequence.
        var concatAt = steps.FindIndex(x => x.Method.Name == "Concat");
        var joinConcat = joinAt >= 0 && concatAt > joinAt && groupAt < 0 && join2At < 0 && steps[joinAt].Method.Name != "RightJoin" && steps.Count(x => x.Method.Name == "Concat") == 1 && steps[concatAt].Args.Count == 1 && !steps.Take(concatAt).Any(x => x.Method.Name is "SelectMany")
            && (model.GetTypeInfo(steps[concatAt].Args[0].Expression).Type is IArrayTypeSymbol || model.GetTypeInfo(steps[concatAt].Args[0].Expression).Type is INamedTypeSymbol { OriginalDefinition.MetadataName: "List`1" }) && steps.Take(joinAt).All(PlainStage)
            && steps.Skip(joinAt + 1).Take(concatAt - joinAt - 1).All(PlainStage) && steps.Skip(concatAt + 1).Take(steps.Count - concatAt - 2).All(x => PlainStage(x) || x.Method.Name == "SelectMany") && (terminal is "ToArray" or "ToList" || ConsumingTerminal(terminal) && terminal is not ("Single" or "SingleOrDefault" or "MinBy" or "MaxBy"));
        var concatSplit = -1;
        var concatCurrent = "";
        var concatTail = "";
        var headAt = groupAt >= 0 ? groupAt : joinAt;
        var headIsGrouped = steps[0].Method.Name is "GroupBy" or "Join" or "GroupJoin" or "LeftJoin" or "RightJoin" || headAt > 0 && steps.Take(headAt).All(PlainStage);
        var rootIsIndexed = sourceType is IArrayTypeSymbol { Rank: 1 } || sourceType is INamedTypeSymbol rootNamed && SymbolEqualityComparer.Default.Equals(rootNamed.OriginalDefinition, model.Compilation.GetTypeByMetadataName("System.Collections.Generic.List`1"));
        var rootIsArray = sourceType is IArrayTypeSymbol;
        var prefixStart = headAt > 0 && headIsGrouped ? headAt + 1 : headIsGrouped ? 1 : 0;
        var wherePrefixOk = preSelect >= prefixStart && steps.Skip(prefixStart).Take(preSelect - prefixStart).All(w => w.Method.Name == "Where" && PlainStage(w));
        var chainRootOk = headIsGrouped || rootIsIndexed;
        var pickTerminal = terminal is "Last" or "LastOrDefault" && predCount == 0 || terminal is "ElementAt" or "ElementAtOrDefault";
        // A Where behind a Select stage reads the Select iterator by enumerating it (IEnumerableWhereIterator), so Last and ElementAt over such a chain are the forward loop; only the trailing Select stages still wait for the picked element.
        var forwardChain = !headIsGrouped && rootIsIndexed && preSelect >= 1 && steps.Take(preSelect).All(PlainStage) && steps.Take(preSelect).Select((w, k) => w.Method.Name == "Where" && steps.Take(k).Any(q => q.Method.Name == "Select")).Any(x => x);
        var takesBeforeSelect = steps[0].Method.Name == "GroupBy" && terminal is "Last" or "LastOrDefault" && predCount == 0 && selectTail > 0 && steps.Skip(1).Take(preSelect - 1).All(s => s.Method.Name == "Take" && s.Parameters[0].Type.SpecialType == SpecialType.System_Int32) && preSelect > 1;
        var midPick = midRun && selectTail > 0 && steps[midRunStart].Method.Name is "Chunk" or "Zip" && midRunEnd == preSelect && pickTerminal;
        var pickSelect = selectTail > 0 && chainRootOk && (wherePrefixOk || forwardChain || takesBeforeSelect) && pickTerminal || midPick;
        var reverseLast = !headIsGrouped && rootIsIndexed && terminal is "Last" or "LastOrDefault" && predCount == 0 && wherePrefixOk && steps.Count >= 2;
        var indexElementAt = !headIsGrouped && rootIsIndexed && terminal is "ElementAt" or "ElementAtOrDefault" && selectTail > 0 && preSelect == 0;
        var pickForward = pickSelect && !reverseLast && !indexElementAt;
        // Last of Take over a group or join head: IEnumerableSkipTakeIterator.TryGetLast finds no cheap count in the iterator in front and reads it forward through its enumerator, at most Take elements.
        var headTakeLast = headIsGrouped && terminal is "Last" or "LastOrDefault" && steps.Take(steps.Count - 1).Where((_, k) => k != headAt).Any(w => w.Method.Name == "Take") && steps.Take(steps.Count - 1).Select((w, k) => (w, k)).Where(t => t.k != headAt).All(t => PlainStage(t.w) && (t.k < headAt || t.w.Method.Name != "Select" || takesBeforeSelect && t.k >= preSelect) || t.w.Method.Name == "Take" && t.w.Parameters[0].Type.SpecialType == SpecialType.System_Int32);
        var headForward = headIsGrouped && (headTakeLast || steps.Take(steps.Count - 1).Where((_, k) => k != headAt).All(PlainStage)) && (terminal == "ToDictionary" || terminal is "Last" or "LastOrDefault" or "ElementAt" or "ElementAtOrDefault" && (selectTail == 0 || terminal is "Last" or "LastOrDefault" && predCount == 1 || pickSelect));
        plainHead |= headForward || forwardChain && (selectTail == 0 || pickSelect) && terminal is "Last" or "LastOrDefault" or "ElementAt" or "ElementAtOrDefault";
        // ElementAt(index) of an ordering (OrderedEnumerable.SpeedOpt.cs, v10.0.0: TryGetElementAt): a negative index is refused at once, index 0 is TryGetFirst (one scan, the selector called once per element), a larger index
        // reads the source into an array and, only when the index is inside it, computes every key and selects by the sorted map (an index past the end calls no selector). With the default comparer the element at the position of
        // the stable sorted order is the same value, with the same selector calls, whichever way it is found. Several keys are not ported: TryGetFirst of a ThenBy chain compares through a CachingComparer that asks later keys only for ties.
        bool IsOrderStage(Step s) => s.Method.Name is "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending" or "Order" or "OrderDescending";
        var orderedElementAt = terminal is "ElementAt" or "ElementAtOrDefault" && steps.Count >= 2 && IsOrderStage(steps[^2]) && steps[^1].Parameters.Length == 1 && steps[^1].Parameters[0].Type.SpecialType == SpecialType.System_Int32
            && (steps.Take(steps.Count - 1).Count(IsOrderStage) == 1 && steps.Take(steps.Count - 1).All(s => !IsOrderStage(s) || OrderComparerAt(s) < 0 && s.Method.Name is "OrderBy" or "OrderByDescending" or "Order" or "OrderDescending")
                // A literal index above 0 with ThenBy levels: the sorted map of every level (all keys are computed, whichever way the BCL selects), no scan.
                || steps[^1].Args[0].Expression is LiteralExpressionSyntax { Token.Value: > 0 } && steps.Take(steps.Count - 1).Count(IsOrderStage) == steps.Count - 1 - steps.FindIndex(IsOrderStage) && steps[steps.FindIndex(IsOrderStage)].Method.Name is "OrderBy" or "OrderByDescending" or "Order" or "OrderDescending" && steps.Take(steps.Count - 1).All(s => !IsOrderStage(s) || OrderComparerAt(s) < 0));
        // ElementAt(0) and ElementAtOrDefault(0) of an ordering is TryGetFirst (OrderedEnumerable.SpeedOpt.cs: index 0 is the scan): the same scan as First, which only a literal index selects at plan time.
        // SelectMany (the single-selector iterator and the plain C# iterators of the other overloads) has no TryGetLast or TryGetElementAt: Last and ElementAt enumerate it forward through MoveNext, as the loop does, and so does a Where
        // after it (IEnumerableWhereIterator scans forward); a Select after it asks the source for the one element (IteratorSelectIterator), which is not the loop, and a Skip or Take has its own iterator.
        var manyForward = terminal is "Last" or "LastOrDefault" or "ElementAt" or "ElementAtOrDefault" && steps.Count >= 2 && steps.Take(steps.Count - 1).Any(x => x.Method.Name == "SelectMany")
            && (terminal is "Last" or "LastOrDefault" ? steps[^1].Args.Count == 0 : steps[^1].Args.Count == 1 && steps[^1].Args[0].NameColon == null && steps[^1].Parameters[0].Type.SpecialType == SpecialType.System_Int32)
            && steps.Take(steps.Count - 1).All(x => x.Method.Name is "Where" or "Select" or "SelectMany")
            && steps.Take(steps.Count - 1).SkipWhile(x => x.Method.Name != "SelectMany").All(x => x.Method.Name is "Where" or "SelectMany");
        // Count and Any after a SelectMany and a Select: the Select over the SelectMany iterator (IteratorSelectIterator, or the fused where-select iterator) counts by enumerating the source and running the selector on each item, and Any
        // asks for the first item and runs the selector on it, which is what the loop does.
        var manySelect = terminal is "Count" or "Any" && steps[^1].Args.Count == 0 && steps.Count >= 3 && steps[^2].Method.Name == "Select" && steps[^3].Method.Name is "SelectMany" or "Where"
            && steps.Take(steps.Count - 1).Any(x => x.Method.Name == "SelectMany") && steps.Take(steps.Count - 1).All(x => x.Method.Name is "Where" or "Select" or "SelectMany")
            && steps.Take(steps.Count - 2).Select((x, k) => x.Method.Name == "SelectMany" || steps.Take(k).Any(q => q.Method.Name == "SelectMany") ? 1 : 0).Any(v => v == 1) && steps.Take(steps.Count - 2).Reverse().SkipWhile(x => x.Method.Name == "Where").FirstOrDefault()?.Method.Name == "SelectMany";
        var elementAtZero = terminal is "ElementAt" or "ElementAtOrDefault" && steps[^1].Args.Count == 1 && steps[^1].Parameters[0].Type.SpecialType == SpecialType.System_Int32 && steps[^1].Args[0].Expression is LiteralExpressionSyntax { Token.Value: 0 } && steps.Count >= 2 && IsOrderStage(steps[^2]);
        var lastOrderStage = steps.Take(steps.Count - 1).ToList().FindLastIndex(IsOrderStage);
        var orderThenWhere = lastOrderStage >= 0 && lastOrderStage < steps.Count - 2 && steps.Skip(lastOrderStage + 1).Take(steps.Count - 2 - lastOrderStage).All(s => s.Method.Name == "Where");
        // Last, ElementAt of a SelectMany chain: SelectManySingleSelectorIterator has no TryGetLast or TryGetElementAt of its own, the iterators after it that matter are Where (an IEnumerable iterator) and a Take (its count is not cheap
        // over a SelectMany), so the terminal reads the chain forward; a Select behind the SelectMany would apply its selector to the picked element only, and a Take in front of ElementAt decides by the index before reading.
        var smAt = steps.FindIndex(x => x.Method.Name == "SelectMany");
        var smForward = smAt >= 0 && joinAt < 0 && groupAt < 0 && terminal is "Last" or "LastOrDefault" or "ElementAt" or "ElementAtOrDefault" && steps.Skip(smAt + 1).Take(steps.Count - smAt - 2).All(x => x.Method.Name is "Where" or "SelectMany" || x.Method.Name == "Take" && terminal is "Last" or "LastOrDefault")
            && steps.Take(smAt).All(x => x.Method.Name is "Where" or "Select" or "SelectMany" or "Take") && (terminal is "Last" or "LastOrDefault" || steps[^1].Parameters.Length == 1 && steps[^1].Parameters[0].Type.SpecialType == SpecialType.System_Int32);
        if (terminal is "ElementAt" or "ElementAtOrDefault" && !plainHead && !pickSelect && !orderedElementAt && !orderThenWhere && !elementAtZero && !chunkDirect && !midStageDirect && !manyForward && !smForward && steps.Take(steps.Count - 1).Any(p => p.Method.Name != "Where") && !(steps.Count > 2 && steps[^2].Method.Name == "TakeLast")) { reason = "BCL ElementAt may skip selector or partition work after other operators"; return false; }
        if (terminal == "ToHashSet" && steps[^1].Args.Count == 0 && !PureDefaultKey(steps[^1].Input)) { reason = "default equality may have observable side effects"; return false; }
        // With a comparer the BCL builds the set from the sequence it is given: a collection (array, List) pre-sizes the table from its count, which changes the chains a logging comparer sees; behind a stage it is an iterator and the set grows as it is filled.
        // A source whose public GetEnumerator is not the IEnumerable<T> implementation: foreach would bind the public pattern method, the BCL enumerates the interface. The helper takes the source as the interface (a struct is boxed once, as
        // at the BCL's call) and every read of it goes through IEnumerable<T>.GetEnumerator, exactly as the BCL's operators do.
        var viaInterface = !EnumeratesThroughOneSequence(sourceType, model.Compilation);
        // A class derived from List<T> is read by the BCL through IList<T> (partitions, indexers: QueryPlanner.ListPartition.cs); a fused loop over it is not that, so it stays on the BCL.
        if (viaInterface && IsPartitionList(sourceType) && steps.Any(s => s.Method.Name is "Skip" or "Take"))
        { reason = "public GetEnumerator differs from the IEnumerable<T> implementation of a class derived from List<T>: the BCL reads it through IList<T> (BCL fallback)"; return false; }
        // ToLookup is a terminal (the lookup it returns is the ported BCL lookup); anywhere but last it is its own query (TryRewrite cuts the chain at a terminal).
        if (terminal != "ToLookup" && steps.Any(s => s.Method.Name == "ToLookup")) return false;
        if (terminal == "ToLookup" && (steps.Take(steps.Count - 1).Any(s => s.Method.Name is not ("Where" or "Select")) || UserDeclares(model, "LinqLiteLookup`2") || model.Compilation.GetTypeByMetadataName("LinqLiteEmptyLookup`2") != null))
        { reason = "ToLookup is compiled directly over a source or behind Where and Select stages (an empty array reaches it as the shared empty lookup only through those) (BCL fallback)"; return false; }
        if (!Terminals.Contains(terminal))
        {
            lambdaArguments += steps.Sum(step => step.Args.Count(argument => argument.Expression is LambdaExpressionSyntax));
            return DeferredPlanner.TryRewrite(root, model, id, out replacement, out helper, out reason);
        }
        // A bare Sum, Average, Min or Max has no stage and no delegate to fuse: the BCL already runs one loop over the span or the sequence, vectorized for int and long,
        // and a generated loop is not faster (indicative runs on a loaded host: 0.4x to 0.8x of the BCL for int and long, parity for the others). The stages and selector forms are where the generated loop wins.
        if (steps.Count == 1 && IsNumericTerminal(terminal) && steps[0].Args.Count == 0)
        { reason = "a bare Sum, Average, Min or Max has nothing to fuse: the BCL already runs one loop over the source, vectorized for int and long, and a generated loop is not faster (BCL fallback)"; return false; }
        if (steps.Count == 1 && (terminal is "Any" or "Count") && steps[0].Args.Count == 0 && sourceType is INamedTypeSymbol sourceEnumerable && sourceEnumerable.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
        { reason = "source may be a LINQ iterator with optimized count behavior"; return false; }
        // ToDictionary asks the source for its count first (TryGetNonEnumeratedCount: GetCount(onlyIfCheap: true) of the iterator). Select and the ordering stages pass the count of their source on (OrderedIterator.GetCount: the count of an
        // array or List, or of the iterator in front of it), a Where hides it (-1, the table starts empty and grows). That is the whole chain when it holds nothing else; the ordering stages only over an array or a List (any other collection
        // is also counted by the BCL, which the probe of this helper does not repeat).
        var dictionaryChain = terminal == "ToDictionary" && steps.Count > 1 && steps.Take(steps.Count - 1).All(s => s.Method.Name is "Where" or "Select" && PlainStage(s) || s.Method.Name == "Distinct" && s.Args.Count == 0 || s.Method.Name is "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending" or "Order" or "OrderDescending" or "Reverse")
            && (rootIsIndexed || steps.Take(steps.Count - 1).All(s => s.Method.Name is "Where" or "Select" or "Distinct"));
        if (terminal == "ToDictionary" && !dictionaryChain && !midRun && steps.Take(steps.Count - 1).Any(s => CheapCountOperators.Contains(s.Method.Name)))
        { reason = "ToDictionary after a stage whose BCL iterator reports a cheap count (partition, concatenation, ordering, ...): the BCL reads the count of the source first and sizes the table with it (BCL fallback)"; return false; }
        if (steps.Where((s, i) => i >= Math.Max(runLength, midRunEnd) && s.Method.Name is "Skip" or "SkipLast" or "TakeLast" && steps.Skip(Math.Max(runLength, midRunEnd)).Take(i - Math.Max(runLength, midRunEnd)).Any(p => p.Method.Name == "Select")).Any())
        { reason = "Skip, SkipLast and TakeLast can bypass an earlier Select in BCL partitions"; return false; }
        var distinctSetSource = steps.Count == 2 && steps[0].Method.Name == "Distinct" && steps[0].Args.Count == 1 && terminal is "ToArray" or "ToList" or "Count" && steps[1].Args.Count == 0 && !longCount;
        if (steps[0].Method.Name == "Distinct" && steps[0].Args.Count == 1 && sourceType is not IArrayTypeSymbol && !distinctSetSource)
        { reason = "Distinct with a comparer over a non-array source: BCL builds the set from the source, and a HashSet source with the same comparer is copied without calling it (BCL fallback)"; return false; }
        // A Skip or Take over anything but an array: the BCL partition reads the source as an IList<T> through its interface members (count, indexer, CopyTo) and skips List version checks,
        // where the generated loop enumerates it. A runtime List<T> subclass that reimplements those members, a user collection or a traced list sees the difference, and the static type
        // does not tell which one it is (a List<T> variable can hold a subclass), so every terminal falls back; only an array, or the result of a query this planner generated, is known.
        // A Skip or Take after a Where (or another Skip or Take) over a List<T> is the base iterator's IEnumerable partition over that iterator: the counters below are its MoveNext.
        // A window of a List<T> (Skip and Take, nothing else) and then a run of Append and Prepend, or one DefaultIfEmpty, directly before ToArray or ToList: the window is the IList partition iterator, which reads the list by index, and the
        // stage copies it with its count and CopyTo; nothing between can change the list, so the loop below reads it by index as it does an array (the guard before ToArray is the BCL's CopyTo of a window past the end).
        var windowLead = steps.TakeWhile(x => IsIntWindowStep(x) || x.Method.Name == "Select").Count();
        var listWindowTail = !midRun && IsListType(sourceType) && runLength == 0 && windowLead > 0 && IsWindowSelectLead(steps, windowLead) && terminal is "ToArray" or "ToList" && windowLead < steps.Count - 1
            && (steps.Skip(windowLead).Take(steps.Count - 1 - windowLead).All(x => x.Method.Name is "Append" or "Prepend") || steps.Count - 1 == windowLead + 1 && steps[windowLead].Method.Name == "DefaultIfEmpty");
        listWindowIndexLoop = listWindowTail;
        // OfType and Cast over a non-generic source are iterators over its non-generic enumerator (OfTypeIterator, CastIterator, CastICollectionIterator): a Skip or Take after one is the base iterator's IEnumerable partition over it.
        var castIterator = (NonGenericOfType(steps[0], sourceType, model) || castUntyped != null && steps[0].Node == castUntyped) && steps[0].Method.Name is "OfType" or "Cast";
        var partitionOverIterator = (IsPartitionList(sourceType) || midRun || castIterator) && steps.Select((s, i) => (s, i)).Where(t => t.i >= runLength && !(listWindowSource && t.i < midRunStart) && t.s.Method.Name is "Skip" or "Take").All(t => t.i > 0 && (steps[t.i - 1].Method.Name is "OfType" or "Cast" ? castIterator && t.i == 1 : steps[t.i - 1].Method.Name is "Where" or "Skip" or "Take" or "Append" or "Prepend" or "DefaultIfEmpty" or "Chunk" or "Concat" or "Union" or "UnionBy" or "Zip" or "SelectMany"));
        // A partition behind a group or join head reads that iterator, never the source collection, so only the stages in front of the first head are partitions of the source.
        var firstHeadAt = steps.FindIndex(s => s.Method.Name is "GroupBy" or "Join" or "GroupJoin" or "LeftJoin" or "RightJoin");
        if (steps.Take(firstHeadAt < 0 ? steps.Count : firstHeadAt).Any(s => s.Method.Name is "Skip" or "Take") && sourceType is not IArrayTypeSymbol && !IsOverridden(cursor) && !partitionOverIterator && !listWindowTail)
        { reason = "Skip or Take over a source that is not an array: the BCL partition reads an IList<T> through its interface members and skips List version checks where the generated loop enumerates it (BCL fallback)"; return false; }
        // Append, Prepend, DefaultIfEmpty and Chunk emit outside the source loop. Directly before ToArray or ToList the emitted element goes straight
        // into the result, so that tail is exact; anywhere else the downstream operators would have to run for an element that is not in the loop.
        var tailStart = steps.Count - 1;
        if (terminal is "ToArray" or "ToList" && steps.Count >= 2)
        {
            while (tailStart > 0 && steps[tailStart - 1].Method.Name is "Append" or "Prepend") tailStart--;
            if (tailStart == steps.Count - 1 && steps[^2].Method.Name is "DefaultIfEmpty" or "Chunk") tailStart = steps.Count - 2;
        }
        if (!midRun && steps.Where((s, i) => i < tailStart && s.Method.Name is "Append" or "Prepend" or "DefaultIfEmpty" or "Chunk").Any())
        { reason = "Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)"; return false; }
        // Append, Prepend and DefaultIfEmpty over a collection (directly, or behind Select/Skip/Take, whose iterators know the count cheaply): the BCL asks the source for Count and copies with CopyTo
        // where this loop would enumerate, and a collection can observe the difference. Arrays cannot, and any other stage in between makes the BCL enumerate.
        if (!midRun && sourceType is not IArrayTypeSymbol && !listWindowTail && steps.Take(tailStart).All(s => s.Method.Name is "Select" or "Skip" or "Take") && steps.Skip(tailStart).Take(steps.Count - 1 - tailStart).Any(s => s.Method.Name is "Append" or "Prepend" or "DefaultIfEmpty"))
        { reason = "Append, Prepend and DefaultIfEmpty directly over a collection: the BCL uses Count and CopyTo where the loop would enumerate (BCL fallback)"; return false; }
        // ElementAt(Index) and ElementAtOrDefault(Index) straight on an array (ElementAt.cs, v10.0.0): an Index from the start is the int overload, one from the end asks the source for its count (TryGetNonEnumeratedCount: the array length)
        // and calls the int overload with count - value; the int overload reads an IList<T> through its indexer and refuses an index outside it.
        bool IndexOperand(ExpressionSyntax e) => e is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression } fromEnd ? fromEnd.Operand is LiteralExpressionSyntax or IdentifierNameSyntax { } && (fromEnd.Operand is LiteralExpressionSyntax || model.GetSymbolInfo(fromEnd.Operand).Symbol is ILocalSymbol or IParameterSymbol)
            : e is IdentifierNameSyntax identifier && model.GetSymbolInfo(identifier).Symbol is ILocalSymbol or IParameterSymbol || IndexLiteral(e);
        // An Index built from literals (new Index(2), new Index(2, true), Index.FromStart(2), Index.FromEnd(2), Index.Start, Index.End) has no effect and cannot throw, so it may be evaluated ahead of the earlier stages like a local.
        bool IndexLiteral(ExpressionSyntax e)
        {
            if (model.GetTypeInfo(e).Type is not { Name: "Index" } indexValueType || indexValueType.ContainingNamespace.ToDisplayString() != "System") return false;
            static bool NonNegative(ExpressionSyntax x) => x is LiteralExpressionSyntax { Token.Value: int and >= 0 };
            return e switch
            {
                ObjectCreationExpressionSyntax { ArgumentList.Arguments: { } creation } => creation.Count is 1 or 2 && NonNegative(creation[0].Expression) && (creation.Count == 1 || creation[1].Expression is LiteralExpressionSyntax { Token.Value: bool }),
                ImplicitObjectCreationExpressionSyntax { ArgumentList.Arguments: { } implicitCreation } => implicitCreation.Count is 1 or 2 && NonNegative(implicitCreation[0].Expression) && (implicitCreation.Count == 1 || implicitCreation[1].Expression is LiteralExpressionSyntax { Token.Value: bool }),
                InvocationExpressionSyntax { ArgumentList.Arguments: { Count: 1 } factory } => model.GetSymbolInfo(e).Symbol is IMethodSymbol { Name: "FromStart" or "FromEnd", IsStatic: true } && NonNegative(factory[0].Expression),
                MemberAccessExpressionSyntax access => model.GetSymbolInfo(access).Symbol is IPropertySymbol { Name: "Start" or "End", IsStatic: true },
                _ => false,
            };
        }
        var indexElementAtSource = steps.Count == 1 && terminal is "ElementAt" or "ElementAtOrDefault" && steps[0].Args.Count == 1 && steps[0].Parameters[0].Type is { Name: "Index" } indexType && indexType.ContainingNamespace.ToDisplayString() == "System" && (sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType)) && IndexOperand(steps[0].Args[0].Expression) && steps[0].Args[0].NameColon == null;
        // ElementAt(Index) after Where stages only: a Where iterator has no cheap count, so the BCL takes the int overload for an index from the start (the loop) and the queue of TryGetElementFromEnd for one from the end.
        var indexChain = steps.Count > 1 && terminal is "ElementAt" or "ElementAtOrDefault" && steps[^1].Args.Count == 1 && steps[^1].Parameters[0].Type is { Name: "Index" } chainIndexType && chainIndexType.ContainingNamespace.ToDisplayString() == "System" && IndexOperand(steps[^1].Args[0].Expression) && steps.Take(steps.Count - 1).All(s => s.Method.Name == "Where");
        if (!indexElementAtSource && !indexChain && steps.Any(s => s.Parameters.Any(p => p.Type.Name is "Index" or "Range" && p.Type.ContainingNamespace.ToDisplayString() == "System")))
        { reason = "Index and Range arguments need the source count or the BCL partition strategy (the count of an iterator, the queue of a from-end index, the range partition) that a fused loop cannot reproduce (BCL fallback)"; return false; }
        var takeLastAt = steps.FindIndex(s => s.Method.Name == "TakeLast");
        // TakeLast before a terminal that only reads the sequence (TakeLast.cs, v10.0.0): the BCL takes the range [count - n, count) of the source in an iterator of its own, which is no list and no cheap-count iterator, so Count, Any, First, Last and ElementAt
        // enumerate it: the whole source is read into the queue first, then the terminal reads the queue forwards. The chain is compiled as the ToArray of the queue, and the terminal is applied to that array.
        string? takeLastTerminal = null;
        if (takeLastAt > 0 && takeLastAt == steps.Count - 2 && !longCount && terminal is "Count" or "Any" or "First" or "FirstOrDefault" or "Last" or "LastOrDefault" or "ElementAt" or "ElementAtOrDefault"
            && (terminal is not ("ElementAt" or "ElementAtOrDefault") || steps[^1].Parameters[0].Type.SpecialType == SpecialType.System_Int32))
        { takeLastTerminal = terminal; terminal = "ToArray"; }
        string TakeLastPost(string source)
        {
            var predicate = predCount == 1 ? $"__arg{steps.Count - 1}_0" : null;
            var element = TypeName(steps[takeLastAt].Output);
            var noElements = $"throw new global::System.InvalidOperationException(\"{(predicate != null ? "Sequence contains no matching element" : "Sequence contains no elements")}\");";
            var head = $"{element}[] __ta = {source}; ";
            var each = predicate == null ? "" : $"foreach (var __te in __ta) ";
            return head + takeLastTerminal switch
            {
                "Count" => predicate == null ? "return __ta.Length;" : $"int __tn = 0; {each}if ({predicate}(__te)) checked {{ __tn++; }} return __tn;",
                "Any" => predicate == null ? "return __ta.Length > 0;" : $"{each}if ({predicate}(__te)) return true; return false;",
                "First" or "FirstOrDefault" => (predicate == null ? "if (__ta.Length > 0) return __ta[0]; " : $"{each}if ({predicate}(__te)) return __te; ") + (takeLastTerminal == "First" ? noElements : $"return {defaultValue};"),
                "Last" or "LastOrDefault" => (predicate == null ? "if (__ta.Length > 0) return __ta[__ta.Length - 1]; " : $"bool __tf = false; {element} __tr = default!; {each}if ({predicate}(__te)) {{ __tf = true; __tr = __te; }} if (__tf) return __tr; ") + (takeLastTerminal == "Last" ? noElements : $"return {defaultValue};"),
                _ => $"int __ti = __arg{steps.Count - 1}_0; if ((uint)__ti < (uint)__ta.Length) return __ta[__ti]; " + (takeLastTerminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : $"return {defaultValue};"),
            };
        }
        if (takeLastAt >= 0 && (takeLastAt != steps.Count - 2 || terminal is not ("ToArray" or "ToList")))
        { reason = "TakeLast emits after the source ends, so it is compiled only directly before ToArray or ToList (BCL fallback otherwise)"; return false; }
        // The first element of a sequence is always distinct, and the BCL answers Distinct().Any()/First()/FirstOrDefault() from it without building the set
        // (so it never calls a comparer either): without a comparer the Distinct stage has no effect on these terminals.
        var distinctFirstOnly = steps.Count == 2 && steps[0].Method.Name == "Distinct" && steps[0].Args.Count == 0 && terminal is "Any" or "First" or "FirstOrDefault" && steps[1].Args.Count == 0;
        var secondFirst = steps.FindIndex(s => s.Method.Name is "Intersect" or "Except" or "IntersectBy" or "ExceptBy");
        // The second sequence of Except, Intersect, ExceptBy and IntersectBy is read on the first MoveNext of the iterator (ExceptIterator, IntersectIterator): a Take or TakeLast of zero or less after the stage, and an
        // ElementAt with a negative index, answer without ever enumerating it, so the set is built behind a guard for each of them (below), in the order the iterators would reach their first MoveNext.
        var manyCount = steps.Count(s => s.Method.Name == "SelectMany");
        // SelectMany anywhere among Where, Select, SelectMany and at most two joins (nested loops: every stage jumps to the end of the loop body it is in, see loopsOpened), or alone as the first stage with anything after it.
        var manyNested = manyCount != 0 && (steps.Take(steps.Count - 1).All((s) => joinAt > 0 && steps.IndexOf(s) < joinAt && JoinPrefixStage(s) || s.Method.Name is "Where" or "Select" or "SelectMany" or "Join" or "LeftJoin" or "RightJoin" or "GroupJoin" or "GroupBy" or "Take" or "TakeWhile" || s.Method.Name == "Concat" && joinConcat)) && !steps.Select((s, k) => s.Method.Name == "Take" && steps.Skip(k + 1).Any(q => q.Method.Name == "SelectMany")).Any(b => b) && (joinAt < 0 && !steps.Take(steps.Count - 1).Any(s => s.Method.Name is "Join" or "LeftJoin" or "GroupJoin") || steps.Take(joinAt < 0 ? 0 : joinAt).All(x => LoopPrefixStage(x) || JoinPrefixStage(x)));
        if (manyCount != 0 && !manyNested && (manyCount != 1 || steps[0].Method.Name != "SelectMany" || steps.Any(s => s.Method.Name is "Take" or "TakeWhile")))
        { reason = "SelectMany shape requires unsupported nested control flow"; return false; }
        var concat = steps[0].Method.Name is "Concat" or "Union" or "UnionBy" && !midRun;
        var concatArguments = steps[0].Method.Name switch { "Concat" => 1, "Union" => 2, _ => 3 };
        if (concat && (sourceType is not IArrayTypeSymbol || steps[0].Args.Count < (steps[0].Method.Name == "UnionBy" ? 2 : 1) || steps[0].Args.Count > concatArguments || model.GetTypeInfo(steps[0].Args[0].Expression).Type is not IArrayTypeSymbol || terminal is not ("ToArray" or "ToList") && !(steps[0].Method.Name == "Concat" && ConsumingTerminal(terminal)) || steps.Any(s => s.Method.Name is "Take" or "TakeWhile")))
        { reason = $"{steps[0].Method.Name} is compiled only as the first step over an array with an array second operand, ToArray or ToList (Concat also before a terminal that only consumes), and no Take (BCL fallback)"; return false; }
        var zip = steps[0].Method.Name == "Zip" && !midRun;
        var zipSecondType = zip && steps[0].Args.Count == 2 ? model.GetTypeInfo(steps[0].Args[0].Expression).Type as IArrayTypeSymbol : null;
        if (zip && (sourceType is not IArrayTypeSymbol || zipSecondType == null || steps[0].Method.TypeArguments.Length != 3 || terminal is not ("ToArray" or "ToList") && !ConsumingTerminal(terminal) || steps.Any(s => s.Method.Name is "Take" or "TakeWhile")))
        { reason = "Zip shape requires unproven enumeration behavior"; return false; }
        // Join, GroupJoin, LeftJoin, RightJoin and GroupBy are compiled as the first stage with the BCL's own lookup (LinqLiteLookup is a port of System.Linq.Lookup: same hashing,
        // comparer calls, first-occurrence group order and per-key element order). ToLookup returns the lookup to the caller, so its groups are held by user code (checked above, before dispatch).
        // A join is the first stage or follows Where and Select stages (a RightJoin drives over its inner sequence and builds its lookup from the stages in front of it: Where, Select, Skip, Take, Distinct and DistinctBy, read by the loop that fills the lookup): the driving sequence is then the iterator those stages make, read by the same loop, and the lookup is built once its first element exists.
        var joinKind = joinAt >= 0 ? steps[joinAt].Method.Name : null;
        if (joinAt > 0 && (joinKind == "RightJoin" && (runLength != 0 || !steps.Take(joinAt).All(JoinPrefixStage)) || !steps.Take(joinAt).All(x => JoinPrefixStage(x) || LoopPrefixStage(x)) || steps.Take(joinAt).Any(x => x.Method.Name == "SelectMany") && !steps.Take(joinAt).All(LoopPrefixStage) || groupAt >= 0 && !joinGroup)) { reason = "a join behind a stage other than Where and Select, a RightJoin behind any stage, or a join beside a GroupBy is compiled only as the first stage (BCL fallback)"; return false; }
        // GroupBy is the first stage or follows Where and Select stages only: those run in a loop over the source that fills the lookup (the BCL's Lookup.Create enumerates the iterator in front of it), the groups are read by a second loop.
        if (groupAt > 0 && !steps.Take(groupAt).Where((x, k) => !(joinGroup && k == joinAt)).All((x) => PlainStage(x) || joinGroup && steps.IndexOf(x) < joinAt && (JoinPrefixStage(x) || LoopPrefixStage(x)) || !joinGroup && LoopPrefixStage(x))) { reason = "GroupBy behind a stage other than Where and Select is compiled only as the first stage (BCL fallback)"; return false; }
        var groupBy = groupAt >= 0;
        var groupShape = groupBy ? GroupByShape(steps[groupAt].Parameters) : null;
        if (groupBy && groupShape == null) return false;
        if (steps.Where((s, k) => k != groupAt && k != joinAt && k != join2At && s.Method.Name is "Join" or "GroupJoin" or "LeftJoin" or "RightJoin" or "GroupBy").Any() || groupAt >= 0 && joinAt >= 0 && !joinGroup)
        { reason = "Join, GroupJoin, LeftJoin, RightJoin and GroupBy are compiled only as the first stage of a chain (BCL fallback)"; return false; }
        if (joinKind != null || groupBy)
        {
            if (UserDeclares(model, "LinqLiteLookup`2") || UserDeclares(model, "LinqLiteGrouping`2")) return false;
            // After these heads the BCL enumerates a plain iterator (a Join or GroupJoin is a C# iterator method, a GroupBy is read through its lookup), so a terminal that only consumes the sequence is the loop itself.
            // The terminals that size a container from a cheap count (ToHashSet, ToDictionary), pick from the end (Last, ElementAt) or group-hold (MinBy) stay on the BCL until a row proves them.
            if (terminal is not ("ToArray" or "ToList" or "Count" or "Any" or "All" or "First" or "FirstOrDefault" or "Sum" or "Min" or "Max" or "Average" or "Aggregate" or "Contains" or "Single" or "SingleOrDefault" or "ToHashSet" or "MinBy" or "MaxBy" or "SequenceEqual") && !((plainHead || headForward || terminal == "ToDictionary" && joinAt >= 0 && groupAt < 0 && steps.Take(joinAt).All(x => JoinPrefixStage(x) || LoopPrefixStage(x)) && steps.Skip(joinAt + 1).Take(steps.Count - joinAt - 2).All(x => PlainStage(x) || x.Method.Name == "Distinct" && x.Args.Count == 0)) && terminal is "Last" or "LastOrDefault" or "ElementAt" or "ElementAtOrDefault" or "ToDictionary") || steps.Any(s => s.Method.Name is "Take" or "TakeWhile") && (terminal is "ElementAt" or "ElementAtOrDefault" || steps.Any(s => s.Method.Name == "Take" && s.Args.Count == 1 && s.Parameters[0].Type.SpecialType != SpecialType.System_Int32)))
            { reason = $"{steps[0].Method.Name} is compiled before ToArray, ToList, Count, Any, All, First, FirstOrDefault, Single, Contains, Aggregate, ToHashSet, Sum, Min, Max or Average (and Last, ElementAt and ToDictionary, directly or behind Where stages) without Take or TakeWhile (BCL fallback)"; return false; }
        }
        var countAnyOk = chainRootOk && steps.Skip(prefixStart).Take(steps.Count - 1 - prefixStart).All(PlainStage);
        // Any of Select stages only over an array or List: the BCL answers from the count and never calls a selector (GetCount(onlyIfCheap: true) of the Select iterators). Count of them calls every selector, then answers the count.
        var anyCheap = terminal == "Any" && steps[^1].Args.Count == 0 && !headIsGrouped && rootIsIndexed && steps.Count >= 2 && steps.Take(steps.Count - 1).All(PlainStage) && selectTail == steps.Count - 1;
        var selectCount = terminal == "Count" && !longCount && steps[^1].Args.Count == 0 && !headIsGrouped && rootIsIndexed && steps.Count >= 2 && steps.Take(steps.Count - 1).All(PlainStage) && selectTail == steps.Count - 1;
        // Count of Where and Select stages over a source that is not an array or a List<T> (Select.SpeedOpt.cs, Where.SpeedOpt.cs: every GetCount(onlyIfCheap: false) of a Select iterator, of a Where iterator and of the merged Where-Select ones runs the
        // selectors and predicates over the elements it enumerates, so the loop that reads the source and counts is the same calls in the same order).
        var countByEnumeration = terminal == "Count" && !headIsGrouped && steps.Take(steps.Count - 1).All(PlainStage);
        var bufferStart = steps.FindIndex(s => s.Method.Name is "OrderBy" or "OrderByDescending" or "Order" or "OrderDescending" or "Reverse");
        var bufferCount = 0;
        if (bufferStart >= 0 && steps[bufferStart].Method.Name == "Reverse") bufferCount = 1;
        else if (bufferStart >= 0)
        {
            bufferCount = 1;
            while (bufferStart + bufferCount < steps.Count && steps[bufferStart + bufferCount].Method.Name is "ThenBy" or "ThenByDescending") bufferCount++;
        }
        // OrderBy(key).First() and Last() (one key, no ThenBy): the BCL does not sort, it scans once, calling the key selector for each element as it is read and keeping the first smallest (First) or the last largest (Last).
        var orderedScan = bufferStart == 0 && bufferCount == 1 && steps.Count == 2 && OrderComparerAt(steps[0]) < 0 && steps[0].Method.Name is "OrderBy" or "OrderByDescending" or "Order" or "OrderDescending" && terminal is "First" or "FirstOrDefault" or "Last" or "LastOrDefault" && (steps[^1].Args.Count == 0 || defaultAt >= 0 && predCount == 0);
        // Where stages after an ordering are IEnumerableWhereIterator over the ordered iterator: First, Last, ElementAt and Contains enumerate the sorted sequence forward (Where.SpeedOpt.cs, v10.0.0).
        var sortedEnd = bufferStart >= 0 && steps[bufferStart].Method.Name != "Reverse" ? bufferStart + bufferCount : -1;
        var whereAfterOrdering = sortedEnd >= 0 && sortedEnd < steps.Count - 1 && steps.Skip(sortedEnd).Take(steps.Count - 1 - sortedEnd).All(s => s.Method.Name == "Where" || terminal == "Contains" && s.Method.Name == "Select");
        // Count of Where and Select stages behind an ordering: their GetCount(onlyIfCheap: false) enumerates the ordered iterator (it sorts) and runs the selectors and predicates over what it yields.
        var countAfterOrdering = terminal == "Count" && !longCount && steps[^1].Args.Count == 0 && sortedEnd >= 0 && sortedEnd < steps.Count - 1 && steps.Skip(sortedEnd).Take(steps.Count - 1 - sortedEnd).All(s => s.Method.Name is "Where" or "Select");
        if (terminal is "Any" or "Count" && steps[^1].Args.Count == 0 && steps.Any(s => s.Method.Name == "Select") && !countAnyOk && !manySelect && !(midRun && terminal == "Any" && steps[midRunStart].Method.Name is "Chunk" or "Zip" && steps.Skip(midRunEnd).Take(steps.Count - 1 - midRunEnd).All(x => x.Method.Name == "Select")) && !(midRun && terminal == "Count" && (midRunEnd == steps.Count - 2 && steps[^2].Method.Name == "Select" || midRunEnd == steps.Count - 1 && midStageDirect)) && !(terminal == "Any" && IsOrderStage(steps[^2]) && steps.Take(steps.Count - 1).Any(s => s.Method.Name == "Where")) && !countByEnumeration && !countAfterOrdering)
        {
            reason = "BCL may skip selector evaluation for this terminal";
            return false;
        }
        // Last(predicate) of a chain of Where and Select stages (iterators that are neither an IList nor ordered): Last.cs scans the enumerator forward and keeps the last match, whatever the iterator type is.
        var forwardLastPredicate = terminal is "Last" or "LastOrDefault" && predCount == 1 && steps.Count > 1 && bufferCount == 0 && steps.Take(steps.Count - 1).All(s => s.Method.Name is "Where" or "Select" or "SelectMany" or "Distinct" or "DistinctBy" or "TakeWhile" or "SkipWhile");
        var midLastPredicate = midRun && terminal is "Last" or "LastOrDefault" && steps[^1].Parameters.Length > 0 && steps[^1].Parameters[0].Type.TypeKind == TypeKind.Delegate;
        // [Where/Select stages] OrderBy(key) ThenBy(key)* then First, FirstOrDefault, Last or LastOrDefault: the BCL (OrderedEnumerable.SpeedOpt.cs, v10.0.0) does not sort; TryGetFirst, TryGetLast and TryGetLast(predicate) scan the source once with a
        // CachingComparer chain (CachingComparerWithChild): the first element sets every key, then each element compares level by level, calling a ThenBy key selector only when the levels before it tie.
        // Select stages between the ordering and First, FirstOrDefault, Last or LastOrDefault: IteratorSelectIterator.TryGetFirst and TryGetLast (Select.SpeedOpt.cs, v10.0.0) ask the ordered iterator for its one element and run the selectors on it.
        var tailSelects = sortedEnd >= 0 && sortedEnd < steps.Count - 1 && terminal is "First" or "FirstOrDefault" or "Last" or "LastOrDefault" && predCount == 0 && steps.Skip(sortedEnd).Take(steps.Count - 1 - sortedEnd).All(s => s.Method.Name == "Select" && s.Args.Count == 1 && s.Parameters.Length == 1 && s.Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 }) ? steps.Count - 1 - sortedEnd : 0;
        var orderScanMulti = !orderedScan && bufferStart >= 0 && steps[bufferStart].Method.Name is "OrderBy" or "OrderByDescending" or "Order" or "OrderDescending" && bufferStart + bufferCount + tailSelects == steps.Count - 1 &&
            steps.Take(bufferStart).All(s => s.Method.Name is "Where" or "Select" && s.Args.Count == 1 && s.Parameters.Length == 1 && s.Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 }) &&
            Enumerable.Range(0, bufferCount).All(j => steps[bufferStart + j].Method.Name is "Order" or "OrderDescending" ? steps[bufferStart + j].Method.TypeArguments.Length == 1 && steps[bufferStart + j].Args.Count <= 1 :
                steps[bufferStart + j].Method.TypeArguments.Length == 2 && steps[bufferStart + j].Args.Count is 1 or 2) &&
            (terminal is "First" or "FirstOrDefault" && predCount == 0 || terminal is "Last" or "LastOrDefault" && predCount <= 1 || terminal == "Any" && steps[^1].Args.Count == 0 && rootIsIndexed && steps.Take(bufferStart).Any(s => s.Method.Name == "Where") || terminal == "Any" && anyScanOverGroups && bufferStart == 0 || elementAtZero);
        var directOrderedFirst = bufferStart == 0 && bufferCount == 1 && steps.Count == 2 && sourceType is IArrayTypeSymbol && terminal is "First" or "FirstOrDefault" && steps[^1].Args.Count == 0 &&
            steps[0].Args.Count == 1 && OrderComparerAt(steps[0]) < 0 && steps[0].Args[0].Expression is SimpleLambdaExpressionSyntax identity && identity.Body is IdentifierNameSyntax identityName && identityName.Identifier.ValueText == identity.Parameter.Identifier.ValueText;
        if (terminal is "Last" or "LastOrDefault" && steps.Count != 1 && !plainHead && !orderedScan && !reverseLast && !whereAfterOrdering && !forwardLastPredicate && !orderScanMulti && !midLastPredicate && !midPick && !chunkDirect && !midStageDirect && !manyForward && !smForward) { reason = "BCL Last may use a different evaluation strategy after other operators"; return false; }
        var directOrderedCount = !anyScanOverGroups && bufferStart == 0 && bufferCount >= 1 && steps.Count == bufferCount + 1 && sourceType is IArrayTypeSymbol && terminal is "Any" or "Count" && !longCount && steps[^1].Args.Count == 0;
        // The BCL enumerates the sorted sequence for these terminals (the buffer is sorted whole, then read in order); the others (First, Single, Last, ElementAt without a predicate, Count and Any without one) have their own strategies.
        // The sorted sequence is also what the BCL enumerates for LongCount (Count.cs: a loop), Single and SingleOrDefault in every form (TryGetSingle reads a sequence that is not an IList with an enumerator), the predicate forms of First and
        // FirstOrDefault with or without a default (TryGetFirst(predicate): a span or an enumeration), MinBy and MaxBy, and Contains with a comparer (a loop); Contains without a comparer is answered from the source of the ordering (OrderedIterator.Contains).
        var enumeratesOrdered = orderedScan || orderScanMulti || terminal is "All" or "Aggregate" or "Sum" or "Min" or "Max" or "Average" or "ToHashSet" or "SequenceEqual" or "ToDictionary" or "MinBy" or "MaxBy" or "Single" or "SingleOrDefault" || longCount && steps[^1].Args.Count == 0 || terminal is "Contains" && steps[^1].Args.Count == 2 || terminal is "First" or "FirstOrDefault" && predCount == 1 || orderedElementAt || whereAfterOrdering && terminal is "First" or "FirstOrDefault" or "Last" or "LastOrDefault" or "Contains" or "ElementAt" or "ElementAtOrDefault";
        if (bufferCount != 0 && terminal is not ("ToArray" or "ToList") && !directOrderedCount && !directOrderedFirst && !enumeratesOrdered &&
            !(terminal is "Any" or "Count" && (steps[^1].Args.Count == 1 || steps.Skip(bufferStart + bufferCount).Take(steps.Count - bufferStart - bufferCount - 1).Any(s => s.Method.Name == "Where"))) && !countAfterOrdering)
        { reason = "ordered terminal may use a different BCL evaluation strategy"; return false; }
        if (steps.Take(steps.Count - 1).Where((s, i) => bufferCount == 0 || i < bufferStart || i >= bufferStart + bufferCount).Any(s => !new[] { "Where", "Select", "SelectMany", "Concat", "Zip", "GroupBy", "Join", "GroupJoin", "LeftJoin", "RightJoin", "Skip", "Take", "Distinct", "TakeWhile", "SkipWhile", "DistinctBy", "Intersect", "Except", "IntersectBy", "ExceptBy", "Union", "UnionBy", "OfType", "Cast", "SkipLast", "TakeLast", "Append", "Prepend", "DefaultIfEmpty", "Chunk" }.Contains(s.Method.Name))) return false;
        if ((manyCount != 0 || concat || zip || groupBy || joinKind != null) && bufferCount != 0 || steps.Select((s, i) => (s, i)).Skip(1).Any(t => t.s.Method.Name is "Concat" or "Zip" or "Union" or "UnionBy" && !(midRun && t.i >= midRunStart && t.i < midRunEnd) && !(joinConcat && t.i == concatAt))) return false;
        var typeParameters = new Dictionary<string, ITypeParameterSymbol>(StringComparer.Ordinal);
        var anonymousTypes = new Dictionary<ITypeSymbol, string>(SymbolEqualityComparer.Default);
        bool AddTypeParameters(ITypeSymbol type)
        {
            if (type.IsAnonymousType)
            {
                if (!anonymousTypes.ContainsKey(type)) anonymousTypes[type] = "__LinqLiteAnon" + anonymousTypes.Count;
                return true;
            }
            if (type is ITypeParameterSymbol tp)
            {
                if (!SyntaxFacts.IsValidIdentifier(tp.Name)) return false;
                if (typeParameters.TryGetValue(tp.Name, out var existing) && !SymbolEqualityComparer.Default.Equals(existing, tp)) return false;
                typeParameters[tp.Name] = tp;
                return true;
            }
            if (type is IArrayTypeSymbol array) return AddTypeParameters(array.ElementType);
            if (type is not INamedTypeSymbol named) return true;
            if (named.IsTupleType && named.TypeArguments.Any(t => t.IsAnonymousType)) return false;
            return (named.ContainingType == null || AddTypeParameters(named.ContainingType)) && named.TypeArguments.All(AddTypeParameters);
        }
        if (!AddTypeParameters(sourceType) || steps.Any(s => !AddTypeParameters(s.Input) || !AddTypeParameters(s.Output) || !AddTypeParameters(s.Method.ReturnType) || s.Parameters.Any(p => !AddTypeParameters(p.Type)))) return false;
        if (anonymousTypes.Values.Any(typeParameters.ContainsKey)) return false;
        // The helpers repeat the constraints of the enclosing method's type parameters (where T : notnull, class, struct, new(), a type) and make an anonymous type a class.
        string TypeConstraints()
        {
            var clauses = anonymousTypes.Values.Select(n => $"where {n} : class").ToList();
            foreach (var tp in typeParameters.Values)
            {
                var parts = new List<string>();
                if (tp.HasReferenceTypeConstraint) parts.Add("class");
                if (tp.HasValueTypeConstraint) parts.Add("struct");
                if (tp.HasUnmanagedTypeConstraint) parts.Add("unmanaged");
                if (tp.HasNotNullConstraint) parts.Add("notnull");
                parts.AddRange(tp.ConstraintTypes.Select(TypeName));
                if (tp.HasConstructorConstraint) parts.Add("new()");
                if (parts.Count != 0) clauses.Add($"where {tp.Name} : {string.Join(", ", parts)}");
            }
            return string.Join(" ", clauses);
        }
        bool ContainsAnonymous(ITypeSymbol type) => type.IsAnonymousType || type is IArrayTypeSymbol array && ContainsAnonymous(array.ElementType) || type is INamedTypeSymbol named && named.TypeArguments.Any(ContainsAnonymous);
        string TypeName(ITypeSymbol type)
        {
            if (type.IsAnonymousType) return anonymousTypes[type];
            if (!ContainsAnonymous(type)) return type.ToDisplayString(TypeFormat);
            if (type is IArrayTypeSymbol array)
            {
                // The outermost array's rank specifier comes first: an array of int[,] is int[][,].
                var ranks = new StringBuilder();
                ITypeSymbol innermost = array;
                while (innermost is IArrayTypeSymbol level) { ranks.Append('[').Append(',', level.Rank - 1).Append(']'); innermost = level.ElementType; }
                return TypeName(innermost) + ranks;
            }
            var named = (INamedTypeSymbol)type;
            return named.ConstructedFrom.ToDisplayString(TypeFormat.WithGenericsOptions(SymbolDisplayGenericsOptions.None)) + "<" + string.Join(", ", named.TypeArguments.Select(TypeName)) + ">";
        }
        // `new E[length]` for any element type E: when E is itself an array type the length goes after the base type and E's own rank specifiers follow it (new int[length][], never new int[][length]).
        string ArrayOf(ITypeSymbol element) => TypeName(model.Compilation.CreateArrayTypeSymbol(element));
        string NewArray(ITypeSymbol element, string length)
        {
            var ranks = new StringBuilder();
            while (element is IArrayTypeSymbol inner) { ranks.Append('[').Append(',', inner.Rank - 1).Append(']'); element = inner.ElementType; }
            return $"new {TypeName(element)}[{length}]{ranks}";
        }
        var parameters = new List<string> { NonGenericOfType(steps[0], sourceType, model) || castUntyped != null && steps[0].Node == castUntyped ? "global::System.Collections.IEnumerable __source" : viaInterface ? $"global::System.Collections.Generic.IEnumerable<{TypeName(steps[0].Input)}> __source" : $"{TypeName(sourceType)} __source" };
        var arguments = new List<string> { SourceText(cursor) };
        var inliner = new LambdaInliner(model, TypeName);
        var inlinedCaptures = 0;
        // The captured variables follow every other argument of the helper: the BCL reads a captured variable when a lambda runs, which is after all arguments of the call were evaluated.
        var captureParameters = new List<string>();
        var captureArguments = new List<string>();
        var firstName = steps[0].Method.Name is "Join" or "GroupJoin" or "LeftJoin" or "RightJoin" ? "outer" : steps[0].Method.Name is "Concat" or "Zip" or "Union" or "UnionBy" or "Intersect" or "Except" or "IntersectBy" or "ExceptBy" ? "first" : "source";
        // The null checks of the delegate arguments that are not lambdas, in step order: the helpers that return before the general body (init) repeat them after the source check.
        var delegateChecks = new StringBuilder();
        var init = new StringBuilder($"global::System.ArgumentNullException.ThrowIfNull(__source, \"{firstName}\");\n");
        var operations = new StringBuilder();
        var prefixOperations = new StringBuilder();
        string prefixCurrent = "__item";
        var midBeforeLength = 0; var midBeforeCurrent = "__item";
        var current = "__item";
        // GroupBy(key).Count() with a key type whose default equality nobody can observe: only the distinct keys matter, so a set of keys replaces the lookup (no group objects, no element storage). The key selector is
        // still called once per element in source order, and the BCL's answer is the number of groups of its lookup.
        var groupKeysOnly = groupBy && groupAt == 0 && !longCount && terminal == "Count" && steps.Count == 2 && steps[^1].Args.Count == 0 && groupShape!.Value.Element < 0 && groupShape.Value.Result < 0 && groupShape.Value.Comparer < 0
            && steps[0].Method.TypeArguments[1].SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Int16 or SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_UInt16 or SpecialType.System_UInt32 or SpecialType.System_UInt64 or SpecialType.System_Char or SpecialType.System_Boolean or SpecialType.System_String;
        // GroupBy(key).Select(g => g.Key).ToArray() with a key type whose default equality nobody can observe: the groups are never read, only their keys in the order the groups appear (the order of the first element of each key), so a set of
        // keys and one array of the keys in first-seen order replace the lookup and its group objects. The key selector is still called once per element in source order.
        var groupKeysSelect = groupBy && groupAt == 0 && terminal == "ToArray" && steps.Count == 3 && steps[0].Args.Count == 1 && groupShape!.Value.Element < 0 && groupShape.Value.Result < 0 && groupShape.Value.Comparer < 0
            && steps[1].Method.Name == "Select" && steps[1].Args.Count == 1 && steps[1].Args[0].Expression is LambdaExpressionSyntax { ExpressionBody: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Key", Expression: IdentifierNameSyntax keyOwner } } keyLambda
            && (keyLambda is SimpleLambdaExpressionSyntax { Parameter.Identifier.ValueText: var keyParameter } && keyParameter == keyOwner.Identifier.ValueText || keyLambda is ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: { Count: 1 } keyParameters } && keyParameters[0].Identifier.ValueText == keyOwner.Identifier.ValueText)
            && steps[0].Method.TypeArguments[1].SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Int16 or SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_UInt16 or SpecialType.System_UInt32 or SpecialType.System_UInt64 or SpecialType.System_Char or SpecialType.System_Boolean or SpecialType.System_String;
        string joinBuild = "", joinOpen = "", joinClose = "", joinHeader = "", loopClose = "}";
        var takeCount = 0;
        var takeLastTail = false;
        var chunkTail = false;
        var tailPrepends = new StringBuilder();
        var tailAppends = new StringBuilder();
        var tailDecls = new StringBuilder();
        var takeJumps = new StringBuilder();
        var setBuilding = new StringBuilder();
        if (indexElementAtSource)
        {
            var generic = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
            var constraints = TypeConstraints();
            helper = $"internal static {TypeName(steps[0].Method.ReturnType)} Query{id}{generic}({TypeName(sourceType)} __source, global::System.Index __index) {constraints} {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); " +
                $"int __length = __source.{(sourceType is IArrayTypeSymbol ? "Length" : "Count")}; int __at = __index.IsFromEnd ? __length - __index.Value : __index.Value; if ((uint)__at >= (uint)__length) {(terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\")" : "return default!")}; return __source[__at]; }}";
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({SourceText(cursor)}, {steps[0].Args[0].Expression})");
            reason = "ElementAt(Index) of an array: the index from the end is the length minus its value";
            return true;
        }
        // Scan mode: the ordering stages keep their arguments (the key selectors and comparers are helper arguments) but are no stage of the loop; the loop is the enumerator of the stages before them.
        for (var i = 0; i < steps.Count; i++)
        {
            if (bufferCount != 0 && i == bufferStart || groupAt > 0 && i == groupAt) { prefixCurrent = current; current = "__item"; }
            if (midRun && i == midRunStart) { midBeforeLength = operations.Length; midBeforeCurrent = current; }
            if (midRun && i == midRunEnd) current = "__merged";
            var step = steps[i];
            var name = step.Method.Name == "LongCount" ? "Count" : step.Method.Name;
            if (!UsableType(step.Input) || !UsableType(step.Output) || !UsableType(step.Method.ReturnType)) return false;
            var args = step.Args;
            if (args.Any(a => a.NameColon != null || a.RefKindKeyword.RawKind != 0)) return false;
            bool Fn(ExpressionSyntax e) => e is LambdaExpressionSyntax || DelegateOperand(e, model);
            bool KeyLambda(int k) => Fn(args[k].Expression) && step.Parameters[k].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 };
            if (i == steps.Count - 1 && defaultAt >= 0)
            {
                // [predicate,] defaultValue
                if (args.Count > 2 || step.Parameters.Length != args.Count || args.Count == 2 && (!Fn(args[0].Expression) || step.Parameters[0].Type is not INamedTypeSymbol defaultPredicate || defaultPredicate.DelegateInvokeMethod?.Parameters.Length != 1)) return false;
            }
            else if (name is "Min" or "Max" && args.Count == 1 && step.Parameters[0].Type is INamedTypeSymbol { OriginalDefinition.MetadataName: "IComparer`1" })
            {
                // Min(comparer), Max(comparer) (.NET 9): the comparer is a local, parameter, null or framework comparer; the loop is the one of the generic Min and Max of Min.cs and Max.cs (v10.0.0).
            }
            else if (name == "SelectMany" && args.Count == 2)
            {
                // SelectMany(collectionSelector, resultSelector) and SelectMany((element, index) => collection, resultSelector): the plain C# iterators of SelectMany.cs (v10.0.0).
                if (step.Parameters.Length != 2 || args.Any(a => !Fn(a.Expression)) || step.Parameters[0].Type is not INamedTypeSymbol { DelegateInvokeMethod: { } collectionInvoke } || step.Parameters[1].Type is not INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 2 }) return false;
                if (collectionInvoke.Parameters.Length != 1 && !(collectionInvoke.Parameters.Length == 2 && collectionInvoke.Parameters[1].Type.SpecialType == SpecialType.System_Int32)) return false;
            }
            else if (name is "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending" && args.Count == 2)
            {
                // OrderBy(key, comparer): the key selector is a lambda, the comparer an IComparer<TKey> local, parameter, null or framework comparer (OrderedEnumerable.cs, v10.0.0: the comparer replaces the default one, null means the default).
                if (step.Parameters.Length != 2 || !Fn(args[0].Expression) || step.Parameters[0].Type is not INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 } || step.Parameters[1].Type is not INamedTypeSymbol { OriginalDefinition.MetadataName: "IComparer`1" } || step.Method.TypeArguments.Length != 2) return false;
            }
            else if (name is "Where" or "Select" or "SelectMany" or "TakeWhile" or "SkipWhile" or "All" or "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending" || (name is "Any" or "Count" or "First" or "FirstOrDefault" or "Last" or "LastOrDefault" or "Single" or "SingleOrDefault" or "Sum" or "Min" or "Max" or "Average") && args.Count == 1)
            {
                if (args.Count != 1 || !Fn(args[0].Expression) || step.Parameters.Length != 1 || step.Parameters[0].Type is not INamedTypeSymbol delegateType || delegateType.DelegateInvokeMethod == null) return false;
                var arity = delegateType.DelegateInvokeMethod.Parameters.Length;
                if (arity != 1 && !(name is "Where" or "Select" or "SelectMany" or "TakeWhile" or "SkipWhile" && arity == 2 && delegateType.DelegateInvokeMethod.Parameters[1].Type.SpecialType == SpecialType.System_Int32)) return false;
                if (i >= bufferStart && i < bufferStart + bufferCount && name != "Reverse" && step.Method.TypeArguments.Length != 2) return false;
                if (i >= bufferStart && i < bufferStart + bufferCount && name != "Reverse" && !PureDefaultKey(step.Method.TypeArguments[1]))
                { reason = "default comparer may have observable side effects or exceptions"; return false; }
            }
            else if (name is "Skip" or "Take") { if (args.Count != 1 || step.Parameters[0].Type.SpecialType != SpecialType.System_Int32) return false; }
            else if (name == "Aggregate")
            {
                // Aggregate(function), Aggregate(seed, function), Aggregate(seed, function, resultSelector): the function is the last-but-result argument and takes two values, the result selector one.
                var functionAt = args.Count == 1 ? 0 : 1;
                if (args.Count is < 1 or > 3 || step.Parameters.Length != args.Count || !Fn(args[functionAt].Expression) || step.Parameters[functionAt].Type is not INamedTypeSymbol aggregate || aggregate.DelegateInvokeMethod?.Parameters.Length != 2) return false;
                if (args.Count == 3 && (!Fn(args[2].Expression) || step.Parameters[2].Type is not INamedTypeSymbol aggregateResult || aggregateResult.DelegateInvokeMethod?.Parameters.Length != 1)) return false;
            }
            else if (name == "ToDictionary")
            {
                // ToDictionary(key), (key, element), (key, comparer), (key, element, comparer): the selectors are lambdas, the optional comparer a local, a parameter or null.
                var (selectorCount, _) = DictionaryShape(step.Parameters);
                if (selectorCount == 0)
                {
                    if (step.Parameters.Length != args.Count || args.Count > 1 || args.Count == 1 && !IsEqualityComparer(step.Parameters[0].Type) || !PairType(step.Input)) return false;
                }
                else if (selectorCount is not (1 or 2) || step.Parameters.Length != args.Count || args.Take(selectorCount).Any(a => !Fn(a.Expression)) || step.Parameters.Take(selectorCount).Any(p => p.Type is not INamedTypeSymbol d || d.DelegateInvokeMethod?.Parameters.Length != 1)) return false;
            }
            else if (name == "ToLookup")
            {
                // ToLookup(key), (key, comparer), (key, element), (key, element, comparer): the selectors are lambdas, the optional comparer a local, a parameter or null.
                var (lookupSelectors, _) = DictionaryShape(step.Parameters);
                if (i != steps.Count - 1 || lookupSelectors is not (1 or 2) || step.Parameters.Length != args.Count || args.Take(lookupSelectors).Any(a => a.Expression is not LambdaExpressionSyntax) || step.Parameters.Take(lookupSelectors).Any(p => p.Type is not INamedTypeSymbol d || d.DelegateInvokeMethod?.Parameters.Length != 1)) return false;
            }
            else if (name == "Contains") { if (args.Count is < 1 or > 2 || args.Count == 2 && !IsEqualityComparer(step.Parameters[1].Type)) return false; }
            else if (name == "SequenceEqual")
            {
                // SequenceEqual(second) and (second, comparer) after at least one stage: the first sequence is a LINQ iterator, never a collection, so the BCL (SequenceEqual.cs) takes the two enumerators and walks them together.
                // The second operand is an array or a List<T> (no observable enumerator), which the generated code walks by index or by the struct enumerator; any Skip or Take stage could leave an IList iterator in front, which takes the collection path.
                if (i != steps.Count - 1 || i == 0 || args.Count is < 1 or > 2 || args.Count == 2 && !IsEqualityComparer(step.Parameters[1].Type) || steps.Any(q => q.Method.Name is "Skip" or "Take" or "SkipLast" or "TakeLast")) return false;
                var secondType = model.GetTypeInfo(args[0].Expression).Type;
                if (secondType is not IArrayTypeSymbol { Rank: 1 } && !(secondType is INamedTypeSymbol { OriginalDefinition.MetadataName: "List`1" })) { reason = "SequenceEqual is compiled when the second sequence is an array or a List<T> (BCL fallback)"; return false; }
            }
            else if (name == "ToHashSet") { if (args.Count > 1 || args.Count == 1 && !IsEqualityComparer(step.Parameters[0].Type)) return false; }
            else if (name == "Concat") { if (args.Count != 1) return false; }
            else if (name == "Zip")
            {
                if (args.Count == 1 && step.Parameters.Length == 1 && step.Method.TypeArguments.Length == 2) { }
                else if (args.Count == 2 && step.Parameters.Length == 2 && step.Method.TypeArguments.Length == 3 && step.Parameters[1].Type.TypeKind != TypeKind.Delegate) { }
                else if (args.Count != 2 || step.Parameters.Length != 2 || !Fn(args[1].Expression) || step.Parameters[1].Type is not INamedTypeSymbol zipSelector || zipSelector.DelegateInvokeMethod?.Parameters.Length != 2) return false;
            }
            else if (name is "ElementAt" or "ElementAtOrDefault") { if (args.Count != 1 || step.Parameters[0].Type.SpecialType != SpecialType.System_Int32 && !indexChain) return false; }
            else if (name == "Distinct") { if (args.Count > 1 || args.Count == 1 && !IsEqualityComparer(step.Parameters[0].Type)) return false; }
            else if (name == "DistinctBy") { if (args.Count is < 1 or > 2 || !KeyLambda(0) || args.Count == 2 && !IsEqualityComparer(step.Parameters[1].Type)) return false; }
            else if (name is "Intersect" or "Except") { if (args.Count is < 1 or > 2 || args.Count == 2 && !IsEqualityComparer(step.Parameters[1].Type)) return false; }
            else if (name is "IntersectBy" or "ExceptBy") { if (args.Count is < 2 or > 3 || !KeyLambda(1) || args.Count == 3 && !IsEqualityComparer(step.Parameters[2].Type)) return false; }
            else if (name == "Union") { if (i != 0 && !(midRun && i == midRunStart) || args.Count is < 1 or > 2 || args.Count == 2 && !IsEqualityComparer(step.Parameters[1].Type)) return false; }
            else if (name == "UnionBy") { if (i != 0 && !(midRun && i == midRunStart) || args.Count is < 2 or > 3 || !KeyLambda(1) || args.Count == 3 && !IsEqualityComparer(step.Parameters[2].Type)) return false; }
            else if (name is "MinBy" or "MaxBy")
            {
                // MinBy(key) and MinBy(key, comparer) (the comparer is an IComparer<TKey> local, parameter, null or framework comparer): the port of MinBy/MaxBy of System.Linq (Min.cs, Max.cs; v10.0.0), see the emitter.
                if (args.Count is < 1 or > 2 || args.Count == 2 && step.Parameters[1].Type is not INamedTypeSymbol { OriginalDefinition.MetadataName: "IComparer`1" }) return false;
                if (!KeyLambda(0)) return false;
                var key = step.Method.TypeArguments[1];
                if (args.Count == 1 && !PureDefaultKey(key))
                { reason = "MinBy and MaxBy call the default comparer of the key type, which can have effects for a key type that is not a primitive, a string, a date or an enum (BCL fallback)"; return false; }
            }
            else if (name is "Order" or "OrderDescending") { if (args.Count == 1 ? step.Parameters[0].Type is not INamedTypeSymbol { OriginalDefinition.MetadataName: "IComparer`1" } : args.Count != 0 || !PureDefaultKey(step.Method.TypeArguments[0])) return false; }
            else if (name is "OfType" or "Cast")
            {
                if (args.Count != 0 || i != 0 || !(sourceType is IArrayTypeSymbol { Rank: 1, ElementType.SpecialType: SpecialType.System_Object } || NonGenericOfType(step, sourceType, model) || castUntyped != null && step.Node == castUntyped && !(name == "Cast" && steps.Count == 2 && terminal is "Count" or "Any" or "ToArray" or "ToList" && steps[^1].Args.Count == 0))) { reason = "Cast, and OfType to a value type, over a source that is not an array of object: the BCL returns the source itself when it is an IEnumerable<T> at runtime (Cast.cs, OfType.cs), and every operator after it then works on that runtime type (BCL fallback)"; return false; }
                if (name == "OfType" && step.Output is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T }) return false;
            }
            else if (name is "SkipLast" or "TakeLast") { if (args.Count != 1 || step.Parameters[0].Type.SpecialType != SpecialType.System_Int32) return false; }
            else if (name is "Append" or "Prepend") { if (args.Count != 1) return false; }
            else if (name == "DefaultIfEmpty") { if (args.Count > 1) return false; }
            else if (name == "Chunk") { if (args.Count != 1 || step.Parameters[0].Type.SpecialType != SpecialType.System_Int32) return false; }
            else if (name is "Join" or "GroupJoin" or "LeftJoin" or "RightJoin")
            {
                // (inner, outerKey, innerKey, result) and the same with a comparer: the three selectors are lambdas, the inner sequence any expression, the comparer a local, a parameter or null.
                if (i != joinAt && i != join2At || args.Count is not (4 or 5) || step.Parameters.Length != args.Count || args[0].Expression is LambdaExpressionSyntax || step.Parameters[0].Type is not INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T }) return false;
                for (var k = 1; k <= 3; k++)
                    if (args[k].Expression is not LambdaExpressionSyntax || step.Parameters[k].Type is not INamedTypeSymbol { DelegateInvokeMethod: { } invoke } || invoke.Parameters.Length != (k == 3 ? 2 : 1)) return false;
                if (args.Count == 5 && !IsEqualityComparer(step.Parameters[4].Type)) return false;
            }
            else if (name == "GroupBy")
            {
                if (i != groupAt || GroupByShape(step.Parameters) is not { } shape || args.Count != step.Parameters.Length || args.Take(shape.Comparer < 0 ? args.Count : args.Count - 1).Any(a => a.Expression is not LambdaExpressionSyntax)) return false;
            }
            else if (args.Count != 0) return false;
            for (var a = 0; a < args.Count; a++)
            {
                var p = step.Parameters[a];
                if (!UsableType(p.Type)) return false;
                if (args[a].Expression is LambdaExpressionSyntax groupLambda && p.Type is INamedTypeSymbol { DelegateInvokeMethod: { } groupInvoke })
                    for (var q = 0; q < groupInvoke.Parameters.Length; q++)
                        if ((groupInvoke.Parameters[q].Type is INamedTypeSymbol { OriginalDefinition.MetadataName: "IGrouping`2" } || name == "GroupJoin" && a == 3 && q == 1) && GroupTypeObservable(groupLambda, q, model))
                        { reason = "the group of a lambda is asked for its GetType: its runtime type is the generated grouping, not System.Linq.Grouping (BCL fallback)"; return false; }
                // Non-lambda argument expressions can change the timing of source validation.
                // The inner sequence and the comparer of a join or a GroupBy are evaluated as arguments of that call, in order after the source, exactly where the BCL evaluates them (the call is the first stage, so no earlier stage can throw before them): any expression without LINQ in it.
                var innerOperand = (i == joinAt && joinKind != null || i == join2At || i == groupAt && groupBy || name == "ToLookup" && IsEqualityComparer(p.Type) || name == "SequenceEqual") && args[a].Expression is not LambdaExpressionSyntax && !args[a].Expression.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Any(n => IsFrameworkLinq(model.GetSymbolInfo(n).Symbol) && !(model.GetSymbolInfo(n).Symbol is IMethodSymbol { Name: "Range" or "Repeat" or "Empty", IsExtensionMethod: false, ContainingType.Name: "Enumerable" }));
                if (!innerOperand && !((indexChain || indexElementAtSource) && IndexOperand(args[a].Expression)) && !(syntheticArguments.Count != 0 && !model.Compilation.ContainsSyntaxTree(args[a].Expression.SyntaxTree)) && args[a].Expression is not LambdaExpressionSyntax && !(p.OriginalDefinition.Type.TypeKind == TypeKind.Delegate && DelegateOperand(args[a].Expression, model)) && args[a].Expression is not LiteralExpressionSyntax && args[a].Expression is not IdentifierNameSyntax && !PureOperand(args[a].Expression, model) && !(name is "Intersect" or "Except" or "Zip" && a == 0 && LazyOperand(args[a].Expression, model)
                    // Concat and Union answer Count, First, Last, ElementAt and ToList from their operands' own counts and ends, which a Select or Where iterator gives without running every selector: only the terminals that enumerate (and ToArray) are the loop.
                    || name is "Concat" or "Union" && a == 0 && terminal is "ToArray" or "Sum" or "Min" or "Max" or "Average" or "Aggregate" or "All" or "ToHashSet" && LazyOperand(args[a].Expression, model)) && args[a].Expression is not PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.UnaryMinusExpression, Operand: LiteralExpressionSyntax } && !IsFrameworkComparerMember(args[a].Expression, model)) return false;
                if (args[a].Expression is IdentifierNameSyntax identifier && model.GetSymbolInfo(identifier).Symbol is not (ILocalSymbol or IParameterSymbol) && !(p.OriginalDefinition.Type.TypeKind == TypeKind.Delegate && DelegateOperand(identifier, model))) return false;
                // A hoisted argument is converted when the helper is called, ahead of every check an earlier stage performs; the BCL converts it only when its own call is reached. A user-defined conversion can have effects, so it stays on the BCL path.
                // A local that needs a user-defined implicit conversion: the BCL runs the conversion when its own call is reached, after the calls of the earlier stages. The helper takes the local as it is and converts it where this stage's
                // checks are emitted, in step order (the conversion runs once, here).
                if (args[a].Expression is IdentifierNameSyntax && model.GetConversion(args[a].Expression).IsUserDefined)
                {
                    var rawType = model.GetTypeInfo(args[a].Expression).Type;
                    if (rawType == null || !UsableType(rawType) || !AddTypeParameters(rawType)) return false;
                    init.AppendLine($"{TypeName(p.Type)} __arg{i}_{a} = __raw{i}_{a};");
                    parameters.Add($"{TypeName(rawType)} __raw{i}_{a}");
                    arguments.Add(args[a].Expression.ToString());
                    continue;
                }
                if (args[a].Expression is LambdaExpressionSyntax) lambdaArguments++;
                if (InlineLambdas && args[a].Expression is LambdaExpressionSyntax lambdaArgument && p.Type is INamedTypeSymbol { DelegateInvokeMethod: { } delegateInvoke } && inliner.TryInline(lambdaArgument, delegateInvoke, $"__arg{i}_{a}") != null)
                {
                    lambdasInlined++;
                    for (; inlinedCaptures < inliner.CapturedParameters.Count; inlinedCaptures++) { captureParameters.Add(inliner.CapturedParameters[inlinedCaptures].Parameter); captureArguments.Add(inliner.CapturedParameters[inlinedCaptures].Argument); }
                    continue;
                }
                // A delegate that is not a lambda may be null: the BCL operator refuses it with ArgumentNullException(parameter name) when the operator is called, which is in step order after the checks of the earlier stages.
                if (args[a].Expression is not LambdaExpressionSyntax && p.OriginalDefinition.Type.TypeKind == TypeKind.Delegate)
                {
                    var nullCheck = $"global::System.ArgumentNullException.ThrowIfNull(__arg{i}_{a}, \"{p.Name}\");";
                    init.AppendLine(nullCheck);
                    delegateChecks.Append(nullCheck).Append(' ');
                }
                parameters.Add($"{TypeName(p.Type)} __arg{i}_{a}");
                arguments.Add(args[a].Expression.ToString());
            }
            if (i == joinAt && joinKind != null || i == join2At) init.AppendLine($"global::System.ArgumentNullException.ThrowIfNull(__arg{i}_0, \"inner\");");
            if (name == "SkipWhile") init.AppendLine($"bool __skipping{i} = true;");
            if (name == "TakeWhile") takeCount++;
            if (name is "ElementAt" or "ElementAtOrDefault")
            {
                if (indexChain)
                {
                    // TryGetElementFromEnd: an index from the end of 0 is refused before anything is enumerated; the queue keeps the last `index` elements.
                    init.AppendLine($"bool __fromEnd = __arg{i}_0.IsFromEnd; int __elementIndex = __arg{i}_0.Value; global::System.Collections.Generic.Queue<{TypeName(step.Input)}> __lastQueue = __fromEnd ? new global::System.Collections.Generic.Queue<{TypeName(step.Input)}>() : null!;");
                    init.AppendLine(name == "ElementAt" ? "if (__fromEnd && __elementIndex <= 0) throw new global::System.ArgumentOutOfRangeException(\"index\");" : "if (__fromEnd && __elementIndex <= 0) return default!;");
                }
                else
                {
                    init.AppendLine($"int __elementIndex = __arg{i}_0;");
                    init.AppendLine(name == "ElementAt" ? "if (__elementIndex < 0) throw new global::System.ArgumentOutOfRangeException(\"index\");" : "if (__elementIndex < 0) return default!;");
                }
            }
            var comparerAt = name switch { "Distinct" => 0, "DistinctBy" or "Intersect" or "Except" or "Union" => 1, "IntersectBy" or "ExceptBy" or "UnionBy" => 2, _ => -1 };
            var comparer = comparerAt >= 0 && args.Count > comparerAt ? $"__arg{i}_{comparerAt}" : string.Empty;
            var setOf = $"global::System.Collections.Generic.HashSet<{TypeName(name is "DistinctBy" or "UnionBy" or "IntersectBy" or "ExceptBy" ? step.Method.TypeArguments[1] : step.Input)}>";
            if (i == 0 && name is "Concat" or "Union" or "UnionBy" or "Zip" && !midRun) init.AppendLine("global::System.ArgumentNullException.ThrowIfNull(__arg0_0, \"second\");");
            if (joinConcat && i == concatAt) init.AppendLine($"global::System.ArgumentNullException.ThrowIfNull(__arg{i}_0, \"second\");");
            if (midRun && i >= midRunStart && i < midRunEnd && name is "Concat" or "Union" or "UnionBy" or "Zip") { init.AppendLine($"global::System.ArgumentNullException.ThrowIfNull(__arg{i}_0, \"second\");"); if (IsTripleZip(step)) init.AppendLine($"global::System.ArgumentNullException.ThrowIfNull(__arg{i}_1, \"third\");"); }
            // Union, Intersect and Except of int elements without a comparer: the order of the result is the order of the first sequence, so the set only has to answer Add and Remove like a HashSet<int> (LinqLiteIntSet: a bitmap when the keys are close together).
            var intElements = step.Input.SpecialType == SpecialType.System_Int32 && comparer.Length == 0 && args.Count == (name == "Distinct" ? 0 : 1);
            var intSetOverFirst = i == 0 && !midRun && sourceType is IArrayTypeSymbol { Rank: 1 } && intElements;
            if (name == "Distinct" && intSetOverFirst && !distinctFirstOnly && terminal is "ToArray" or "Count")
                init.AppendLine($"var __set{i} = global::LinqLiteIntSet.ForDistinct(__source);");
            else if (name == "Distinct" && i == 0 && steps.Count == 2 && terminal is "ToArray" or "ToList" or "Count" && sourceType is IArrayTypeSymbol { Rank: 1 })
                // BCL builds the set from the array and so presizes it to the array length when the whole set is materialized (ToArray, ToList, Count); do the same for arrays up to 16384 elements, never for a short-circuiting chain (a larger array may hold few distinct values, and the table would be wasted).
                init.AppendLine($"var __set{i} = new {setOf}(__source.Length <= 16384 ? __source.Length : 0{(comparer.Length == 0 ? string.Empty : ", " + comparer)});");
            else if (name == "Union" && intSetOverFirst && concat && model.GetTypeInfo(steps[0].Args[0].Expression).Type is IArrayTypeSymbol { Rank: 1 })
                init.AppendLine($"var __set{i} = global::LinqLiteIntSet.ForUnion(__source, (int[])__arg0_0);");
            else if (name is "Distinct" or "DistinctBy" or "Union" or "UnionBy") { if (!(distinctFirstOnly && name == "Distinct") && !(midRun && i >= midRunStart && i < midRunEnd && name is "Union" or "UnionBy")) init.AppendLine($"var __set{i} = new {setOf}({comparer});"); }
            if (name is "Intersect" or "Except" or "IntersectBy" or "ExceptBy")
            {
                // BCL reads the whole second sequence into the set on the first MoveNext, before the first sequence is enumerated.
                init.AppendLine($"global::System.ArgumentNullException.ThrowIfNull(__arg{i}_0, \"second\");");
                // The outermost stage reads its second sequence first (BCL: each iterator reads its own on its first MoveNext, outermost first).
                var intSetText = name == "Intersect" && intElements && !midRun ? $"global::LinqLiteIntSet.ForIntersect(__arg{i}_0)"
                    : name == "Except" && intSetOverFirst ? $"global::LinqLiteIntSet.ForExcept(__source, __arg{i}_0)" : null;
                var endsEarly = string.Join(" || ", steps.Select((q, j) => (q, j)).Where(t => t.j > i && t.j >= runLength && t.j < steps.Count - 1 && t.q.Method.Name is "Take" or "TakeLast" && t.q.Args.Count == 1).Select(t => $"__arg{t.j}_0 <= 0"));
                if (endsEarly.Length != 0) takeCount++;
                setBuilding.Insert(0, (endsEarly.Length != 0 ? $"if ({endsEarly}) goto __done;\n" : string.Empty) + (intSetText != null ? $"var __set{i} = {intSetText};\n" : $"var __set{i} = new {setOf}(__arg{i}_0{(comparer.Length == 0 ? string.Empty : ", " + comparer)});\n"));
            }
            if (name == "Prepend" && !midRun) tailPrepends.Insert(0, $"__result.Add(__arg{i}_0);\n");
            if (name == "Append" && !midRun) tailAppends.AppendLine($"__result.Add(__arg{i}_0);");
            if (name == "DefaultIfEmpty" && !midRun)
            {
                tailDecls.AppendLine($"bool __any{i} = false;");
                tailAppends.AppendLine($"if (!__any{i}) __result.Add({(args.Count == 1 ? $"__arg{i}_0" : "default!")});");
            }
            if (name == "Chunk" && midRun)
                init.AppendLine($"int __chunkSize{i} = __arg{i}_0; if (__chunkSize{i} < 1) throw new global::System.ArgumentOutOfRangeException(\"size\");");
            if (name == "Chunk" && !midRun)
            {
                chunkTail = true;
                // Declared ahead of the validations: a Take(0) jump to the end of the loop must not skip them.
                tailDecls.AppendLine($"int __chunkSize{i} = __arg{i}_0; {ArrayOf(step.Input)} __chunk{i} = null!; int __chunkCount{i} = 0; int __chunkCapacity{i} = global::System.Math.Min(__chunkSize{i}, 4);");
                init.AppendLine($"if (__chunkSize{i} < 1) throw new global::System.ArgumentOutOfRangeException(\"size\");");
                tailAppends.AppendLine($"if (__chunk{i} != null) {{ if (__chunkCount{i} != __chunk{i}.Length) global::System.Array.Resize(ref __chunk{i}, __chunkCount{i}); __result.Add(__chunk{i}); }}");
            }
            if (name == "SkipLast")
            {
                init.AppendLine($"int __skipLast{i} = __arg{i}_0; global::System.Collections.Generic.Queue<{TypeName(step.Input)}> __queue{i} = null!; if (__skipLast{i} > 0) __queue{i} = new global::System.Collections.Generic.Queue<{TypeName(step.Input)}>(global::System.Math.Min(__skipLast{i}, 64));");
            }
            if (name == "TakeLast")
            {
                takeLastTail = true;
                init.AppendLine($"int __takeLast{i} = __arg{i}_0; if (__takeLast{i} <= 0) {(takeLastTerminal != null ? $"{{ {TakeLastPost($"global::System.Array.Empty<{TypeName(step.Input)}>()")} }}" : $"return {(terminal == "ToArray" ? $"global::System.Array.Empty<{TypeName(step.Input)}>()" : $"new global::System.Collections.Generic.List<{TypeName(step.Input)}>()")};")} var __queue{i} = new global::System.Collections.Generic.Queue<{TypeName(step.Input)}>(global::System.Math.Min(__takeLast{i}, 64));");
            }
            var indexed = name is "Where" or "Select" or "SelectMany" or "TakeWhile" or "SkipWhile" && step.Parameters[0].Type is INamedTypeSymbol dt && dt.DelegateInvokeMethod!.Parameters.Length == 2;
            if (indexed) init.AppendLine($"int __index{i} = -1;");
            if (i == 0 && runLength > 0) init.AppendLine($"global::System.Collections.Generic.IList<{TypeName(steps[0].Input)}> __plist = __source;\n{PartitionWindow(steps, runLength)}");
            if (name is "Skip" or "Take" && i >= runLength) init.AppendLine($"int __remaining{i} = __arg{i}_0;");
            // The jump over an empty Take comes after every eager validation (BCL validates all arguments when the chain is built) and after the prepended elements.
            if (name == "Take" && i >= runLength && !(midRun && i < midRunStart) && !(joinAt > 0 && i < joinAt && joinKind == "RightJoin")) { takeJumps.AppendLine($"if (__remaining{i} <= 0) goto __done;"); takeCount++; }
            if (i == steps.Count - 1) break;
            var inJoinPrefix = joinAt > 0 && i < joinAt;
            var inPrefix = bufferCount != 0 && i < bufferStart || groupAt > 0 && i < groupAt || inJoinPrefix;
            var inBetween = joinGroup && i > joinAt && i < groupAt;
            var target = inBetween ? betweenOps : inPrefix ? prefixOperations : operations;
            var next = inBetween ? "__between_next" : inPrefix && prefixLoopsTotal != 0 ? $"__pfx{prefixLoopsOpened}" : inJoinPrefix ? "__join_next" : inPrefix ? "__prefix_next" : loopsOpened < loopsTotal ? $"__nextO{loopsOpened}" : "__next";
            if (indexed && name != "SkipWhile") target.AppendLine($"checked {{ __index{i}++; }}");
            var valueArgs = indexed ? $"{current}, __index{i}" : current;
            switch (midRun && i >= midRunStart && i < midRunEnd ? string.Empty : name)
            {
                case "Where": target.AppendLine($"if (!__arg{i}_0({valueArgs})) goto {next};"); break;
                case "Select" when pickForward && i >= preSelect: break; // applied to the element the terminal picks, not to every element
                case "Select": target.AppendLine($"var __value{i} = __arg{i}_0({valueArgs});"); current = $"__value{i}"; break;
                case "SelectMany":
                    if (args.Count == 2) { target.AppendLine($"foreach (var __many{i} in __arg{i}_0({valueArgs})) {{ var __value{i} = __arg{i}_1({current}, __many{i});"); current = $"__value{i}"; }
                    else { target.AppendLine($"foreach (var __many{i} in __arg{i}_0({valueArgs})) {{"); current = $"__many{i}"; }
                    if (ReferenceEquals(target, prefixOperations)) { prefixLoopCloses.Add("}"); prefixLoopsOpened++; }
                    else { loopCloses.Add("}"); loopsOpened++; }
                    break;
                case "TakeWhile": target.AppendLine($"if (!__arg{i}_0({valueArgs})) goto {(ReferenceEquals(target, prefixOperations) ? "__prefix_break" : "__done")};"); break;
                case "SkipWhile": target.AppendLine($"if (__skipping{i}) {{ {(indexed ? $"checked {{ __index{i}++; }} " : "")}if (__arg{i}_0({valueArgs})) goto {next}; __skipping{i} = false; }}"); break;
                case "Distinct": case "Union": if (!distinctFirstOnly) target.AppendLine($"if (!__set{i}.Add({current})) goto {next};"); break;
                case "DistinctBy": target.AppendLine($"if (!__set{i}.Add(__arg{i}_0({current}))) goto {next};"); break;
                case "UnionBy": target.AppendLine($"if (!__set{i}.Add(__arg{i}_1({current}))) goto {next};"); break;
                case "Intersect": target.AppendLine($"if (!__set{i}.Remove({current})) goto {next};"); break;
                case "Except": target.AppendLine($"if (!__set{i}.Add({current})) goto {next};"); break;
                case "IntersectBy": target.AppendLine($"if (!__set{i}.Remove(__arg{i}_1({current}))) goto {next};"); break;
                case "ExceptBy": target.AppendLine($"if (!__set{i}.Add(__arg{i}_1({current}))) goto {next};"); break;
                case "OfType": target.AppendLine($"if (!({current} is {TypeName(step.Output)})) goto {next}; var __value{i} = ({TypeName(step.Output)}){current};"); current = $"__value{i}"; break;
                case "Cast": target.AppendLine($"var __value{i} = ({TypeName(step.Output)}){current};"); current = $"__value{i}"; break;
                case "SkipLast":
                    target.AppendLine($"{TypeName(step.Input)} __kept{i}; if (__skipLast{i} > 0) {{ if (__queue{i}.Count == __skipLast{i}) {{ __kept{i} = __queue{i}.Dequeue(); __queue{i}.Enqueue({current}); }} else {{ __queue{i}.Enqueue({current}); goto {next}; }} }} else __kept{i} = {current};");
                    current = $"__kept{i}";
                    break;
                case "DefaultIfEmpty" when !midRun: target.AppendLine($"__any{i} = true;"); break;
                case "Chunk" when !midRun:
                    target.AppendLine($"if (__chunk{i} == null) {{ __chunk{i} = {NewArray(step.Input, $"__chunkCapacity{i}")}; __chunkCount{i} = 0; }} else if (__chunkCount{i} == __chunk{i}.Length) {{ __chunkCapacity{i} = (int)global::System.Math.Min((uint)__chunkSize{i}, 2 * (uint)__chunk{i}.Length); global::System.Array.Resize(ref __chunk{i}, __chunkCapacity{i}); }} __chunk{i}[__chunkCount{i}++] = {current}; if (__chunkCount{i} == __chunkSize{i}) {{ __result.Add(__chunk{i}); __chunk{i} = null!; }}");
                    break;
                case "GroupBy":
                    if (groupShape is { Result: >= 0 } resultShape) { target.AppendLine($"__item.Trim(); var __value{i} = __arg{i}_{resultShape.Result}(__item.Key, __item.elements);"); current = $"__value{i}"; }
                    break;
                case "Join":
                case "GroupJoin":
                case "LeftJoin":
                case "RightJoin":
                    {
                        var outerName = TypeName(step.Method.TypeArguments[0]); var innerName = TypeName(step.Method.TypeArguments[1]); var keyName = TypeName(step.Method.TypeArguments[2]);
                        var jp = $"__arg{i}_";
                        var second = i == join2At;
                        var sf = second ? "2" : joinGroup ? "J" : "";
                        // A RightJoin behind stages: they run in the loop that builds the lookup, the driving elements are the inner ones.
                        var rightPrefix = name == "RightJoin" && i > 0;
                        if (rightPrefix) { prefixCurrent = current; current = "__item"; }
                        var outerItem = current;
                        var comparerText = args.Count == 5 ? jp + "4" : "null";
                        var right = name == "RightJoin";
                        var joinKey = step.Method.TypeArguments[2];
                        // A key that cannot be null (a non-nullable value type) has no null test: the BCL's test is a no-op there, and a pattern test of such a struct does not compile for every struct.
                        var keyCanBeNull = !(joinKey.IsValueType && joinKey is not INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T });
                        // The lookup holds the inner elements (the outer ones for RightJoin) and skips null keys (a pattern test, never the key's operators). The BCL moves the driving enumerator once, then builds the
                        // lookup, then (for Join, only when the lookup holds a group) reads Current: a driving sequence that is not an array is driven through IEnumerable<T> and an explicit enumerator the same way.
                        // Behind Where and Select stages the driving sequence is the iterator they make: the lookup is built when its first element exists, after those stages ran for it.
                        var lookupElement = right ? outerName : innerName;
                        var buildKey = right ? jp + "1" : jp + "2";
                        var probeKey = right ? jp + "2" : jp + "1";
                        var driveName = right ? innerName : outerName;
                        var driveIsArray = !right && (sourceType is IArrayTypeSymbol || i > 0);
                        var buildSequence = right ? (sourceType is IArrayTypeSymbol ? "__source" : $"(global::System.Collections.Generic.IEnumerable<{outerName}>)__source") : jp + "0";
                        // Join over an int key without a comparer, the inner sequence an array whose key selector is a pure lambda (it cannot change the array between the key calls): the inner elements are laid out group after group behind a table of int keys
                        // (LinqLiteIntTable) instead of a Lookup of group objects; the outer keys are looked up in it, and the elements of a group are read in the order they were added, which is what the Lookup's group array gives.
                        var intJoin = name == "Join" && args.Count == 4 && joinKey.SpecialType == SpecialType.System_Int32 && model.GetTypeInfo(args[0].Expression).Type is IArrayTypeSymbol { Rank: 1 } innerArrayType
                            && SymbolEqualityComparer.Default.Equals(innerArrayType.ElementType, step.Method.TypeArguments[1]) && args[2].Expression is LambdaExpressionSyntax innerKeyLambda && DeferredPlanner.PureLambda(innerKeyLambda, model);
                        var lookupType = intJoin ? $"global::LinqLiteIntTable<{lookupElement}>" : $"global::LinqLiteLookup<{keyName}, {lookupElement}>";
                        // An array is read by index (the enumerator of an array reads the elements live in the same order, and allocates; the hosted benchmark shows the interface calls of the enumerator in the join rows).
                        var prefixBuild = "";
                        var buildStep = $"var __k{sf} = {buildKey}(__x{sf}); {(keyCanBeNull ? $"if (__k{sf} is not null) " : "")}__lookup{sf}.GetGrouping(__k{sf}, true)!.Add(__x{sf});";
                        if (rightPrefix)
                        {
                            var prefixTakes = Enumerable.Range(0, i).Where(j => steps[j].Method.Name == "Take").ToList();
                            var prefixSequence = sourceType is IArrayTypeSymbol ? "__source" : $"(global::System.Collections.Generic.IEnumerable<{TypeName(steps[0].Input)}>)__source";
                            buildStep = $"var __k{sf} = {buildKey}({prefixCurrent}); {(keyCanBeNull ? $"if (__k{sf} is not null) " : "")}__lookup{sf}.GetGrouping(__k{sf}, true)!.Add({prefixCurrent});";
                            buildSequence = prefixSequence;
                            prefixBuild = $"if ({string.Concat(prefixTakes.Select(j => $"__remaining{j} > 0 && "))}true) foreach (var __item in {prefixSequence}) {{\n{prefixOperations}{buildStep}\n__join_next:;\n{string.Concat(prefixTakes.Select(j => $"if (__remaining{j} <= 0) break;\n"))}}}";
                        }
                        var build = intJoin ? $"var __xs{sf} = ({ArrayOf(step.Method.TypeArguments[1])}){jp}0; var __ks{sf} = new int[__xs{sf}.Length]; for (int __xi{sf} = 0; __xi{sf} < __xs{sf}.Length; __xi{sf}++) __ks{sf}[__xi{sf}] = {buildKey}(__xs{sf}[__xi{sf}]); __lookup{sf} = {lookupType}.Build(__xs{sf}, __ks{sf});"
                            : prefixBuild.Length != 0 ? $"__lookup{sf} = new {lookupType}({comparerText}); {prefixBuild}" : $"__lookup{sf} = new {lookupType}({comparerText}); if ((object){buildSequence} is {ArrayOf(step.Method.TypeArguments[right ? 0 : 1])} __xs{sf}) {{ for (int __xi{sf} = 0; __xi{sf} < __xs{sf}.Length; __xi{sf}++) {{ var __x{sf} = __xs{sf}[__xi{sf}]; {buildStep} }} }} else foreach (var __x{sf} in {buildSequence}) {{ {buildStep} }}";
                        if (driveIsArray)
                        {
                            // An array has no enumerator to reimplement and none is allocated; the lookup is allocated when the first element exists (an empty outer array allocates nothing).
                            tailDecls.AppendLine($"{lookupType} __lookup{sf} = null!; bool __built{sf} = false;");
                            var builtText = $"if (!__built{sf}) {{ __built{sf} = true; {build} {(name == "Join" ? $"if (__lookup{sf}.Count == 0) {(second || prefixLoopsTotal != 0 ? "goto __join_end;" : "break;")}" : "")} }}\n";
                            if (second) { operations.Append(builtText); join2Used |= name == "Join"; } else { joinBuild = builtText; if (prefixLoopsTotal != 0 && name == "Join") join2Used = true; }
                            if (!second) joinHeader = sourceType is IArrayTypeSymbol ? "foreach (var __item in __source) {" : $"foreach (var __item in (global::System.Collections.Generic.IEnumerable<{TypeName(steps[0].Input)}>)__source) {{";
                        }
                        else
                        {
                            tailDecls.AppendLine($"{lookupType} __lookup{sf} = null!;");
                            joinHeader = $"using (var __e = ((global::System.Collections.Generic.IEnumerable<{driveName}>){(right ? jp + "0" : "__source")}).GetEnumerator()) {{ if (__e.MoveNext()) {{ {build} {(name == "Join" ? $"if (__lookup{sf}.Count != 0) " : "")}do {{ var __item = __e.Current;";
                            loopClose = "} while (__e.MoveNext()); } }";
                        }
                        var grouping = $"var __grouping{sf} = __lookup{sf}.GetGrouping({probeKey}({outerItem}), false);\n";
                        if (name == "GroupJoin")
                        {
                            var openText = grouping + $"var __jvalue{sf} = {jp}3({outerItem}, __grouping{sf} != null ? (global::System.Collections.Generic.IEnumerable<{innerName}>)__grouping{sf} : global::System.Array.Empty<{innerName}>());\n";
                            if (second) operations.Append(openText); else joinOpen = openText;
                        }
                        else if (name == "Join" && intJoin)
                        {
                            var openText = $"int __g{sf} = __lookup{sf}.Find({probeKey}({outerItem})); if (__g{sf} >= 0) {{ int __j0{sf} = __lookup{sf}.Begin(__g{sf}), __j1{sf} = __lookup{sf}.End(__g{sf}); var __pl{sf} = __lookup{sf}.Placed; for (int __j{sf} = __j0{sf}; __j{sf} < __j1{sf}; ++__j{sf}) {{ var __jvalue{sf} = {jp}3({outerItem}, __pl{sf}[__j{sf}]);\n";
                            if (second) { operations.Append(openText); loopCloses.Add("} }"); loopsOpened++; } else { joinOpen = openText; joinClose = "} }"; }
                        }
                        else if (name == "Join")
                        {
                            var openText = grouping + $"if (__grouping{sf} != null) {{ int __n{sf} = __grouping{sf}.count; var __els{sf} = __grouping{sf}.elements; for (int __j{sf} = 0; __j{sf} != __n{sf}; ++__j{sf}) {{ var __jvalue{sf} = {jp}3({outerItem}, __els{sf}[__j{sf}]);\n";
                            if (second) { operations.Append(openText); loopCloses.Add("} }"); loopsOpened++; } else { joinOpen = openText; joinClose = "} }"; }
                        }
                        else
                        {
                            var openText = grouping + $"{{ int __n{sf} = __grouping{sf} == null ? 1 : __grouping{sf}.count; var __els{sf} = __grouping{sf}?.elements; for (int __j{sf} = 0; __j{sf} != __n{sf}; ++__j{sf}) {{ var __match{sf} = __grouping{sf} == null ? default! : __els{sf}![__j{sf}]; var __jvalue{sf} = {(right ? $"{jp}3(__match{sf}, {outerItem})" : $"{jp}3({outerItem}, __match{sf})")};\n";
                            if (second) { operations.Append(openText); loopCloses.Add("} }"); loopsOpened++; } else { joinOpen = openText; joinClose = "} }"; }
                        }
                        current = "__jvalue" + sf;
                        break;
                    }
                case "Concat" when joinConcat && i == concatAt: concatSplit = operations.Length; concatCurrent = current; break;
                case "TakeLast": target.AppendLine($"if (__queue{i}.Count >= __takeLast{i}) __queue{i}.Dequeue(); __queue{i}.Enqueue({current});"); break;
                case "Skip" when i >= runLength: target.AppendLine($"if (__remaining{i} > 0) {{ __remaining{i}--; goto {next}; }}"); break;
                case "Take" when i >= runLength: target.AppendLine($"__remaining{i}--;"); if (ReferenceEquals(target, operations)) takeLevels[i] = loopsOpened; break;
                case "Skip" or "Take": break;
            }
        }
        parameters.AddRange(captureParameters);
        arguments.AddRange(captureArguments);
        var last = steps[^1];
        // Order() and OrderDescending() of an integral array: equal elements are indistinguishable, so an unstable in-place sort of one exact-size copy is the BCL result.
        if (bufferStart == 0 && bufferCount == 1 && steps.Count == 2 && steps[0].Method.Name is "Order" or "OrderDescending" && steps[0].Args.Count == 0 && terminal == "ToArray" &&
            sourceType is IArrayTypeSymbol { Rank: 1, ElementType.SpecialType: SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Int16 or SpecialType.System_Byte or SpecialType.System_SByte or SpecialType.System_UInt16 or SpecialType.System_UInt32 or SpecialType.System_UInt64 or SpecialType.System_Char })
        {
            var sortedType = TypeName(((IArrayTypeSymbol)sourceType).ElementType);
            helper = $"internal static {sortedType}[] Query{id}({sortedType}[] __source) {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); var __sorted = new {sortedType}[__source.Length]; global::System.Array.Copy(__source, __sorted, __source.Length); global::System.Array.Sort(__sorted);{(steps[0].Method.Name == "OrderDescending" ? " global::System.Array.Reverse(__sorted);" : string.Empty)} return __sorted; }}";
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({SourceText(cursor)})");
            reason = "integral Order/OrderDescending: one exact-size copy sorted in place";
            return true;
        }
        // The trailing Select stages applied to one picked element, in order: the text of the statements and the name of the last value.
        (string Code, string Value) ApplySelects(string input)
        {
            var code = new StringBuilder();
            var value = input;
            for (var j = preSelect; j < steps.Count - 1; j++) { code.Append($"var __pv{j} = __arg{j}_0({value}); "); value = $"__pv{j}"; }
            return (code.ToString(), value);
        }
        (string Helper, ExpressionSyntax Replacement) SpecialHelper(string text)
        {
            var specialGenerics = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
            var text2 = $"internal static {TypeName(steps[^1].Method.ReturnType)} Query{id}{specialGenerics}({string.Join(", ", parameters)}) {TypeConstraints()} {{\n{text}\n}}";
            return (inliner.InsertInto(text2, id), SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})"));
        }
        var sourceCount = rootIsArray ? "__source.Length" : "__source.Count";
        var rootElement = TypeName(steps[0].Input);
        // Last over an array or List behind Where and Select stages (ArrayWhereIterator, ArrayWhereSelectIterator, ArraySelectIterator, the List counterparts read the span; Where.SpeedOpt.cs, Select.SpeedOpt.cs TryGetLast):
        // the element is found from the end (the predicates run on elements from the last backwards) and only the first match goes through the selectors.
        if (reverseLast)
        {
            var scan = new StringBuilder();
            for (var j = prefixStart; j < preSelect; j++) scan.Append($"if (!__arg{j}_0(__item)) continue; ");
            var (applied, picked) = ApplySelects("__item");
            var missing = terminal == "Last" ? "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");" : $"return {defaultValue};";
            var span = rootIsArray ? $"global::System.ReadOnlySpan<{rootElement}> __span = __source;" : $"global::System.ReadOnlySpan<{rootElement}> __span = global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan(__source);";
            (helper, replacement) = SpecialHelper($"{init}{span} for (int __i = __span.Length - 1; __i >= 0; __i--) {{ var __item = __span[__i]; {scan}{applied}return {picked}; }} {missing}");
            reason = "Last of an array or List behind Where and Select: found from the end, selectors only on the match";
            return true;
        }
        // ElementAt over an array or List behind Select stages only: the index is checked against the count, then one element is read and selected.
        if (indexElementAt)
        {
            var (applied, picked) = ApplySelects($"__source[__elementIndex]");
            (helper, replacement) = SpecialHelper($"{init}if ((uint)__elementIndex < (uint){sourceCount}) {{ {applied}return {picked}; }} {(terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : "return default!;")}");
            reason = "ElementAt of Select stages over an array or List: bounds check, one selected element";
            return true;
        }
        // Any of Select stages over an array or List is answered from the count, no selector runs; Count calls every selector and answers the count (GetCount(false) of the Select iterators).
        if (anyCheap)
        {
            (helper, replacement) = SpecialHelper($"{init}return {sourceCount} != 0;");
            reason = "Any of Select stages over an array or List: from the count, no selector runs";
            return true;
        }
        if (selectCount)
        {
            var calls = new StringBuilder();
            var value = "__source[__i]";
            for (var j = 0; j < steps.Count - 1; j++) { calls.Append($"var __cv{j} = __arg{j}_0({value}); "); value = $"__cv{j}"; }
            (helper, replacement) = SpecialHelper($"{init}int __n = {sourceCount}; for (int __i = 0; __i < __n; __i++) {{ {calls}}} return __n;");
            reason = "Count of Select stages over an array or List: every selector runs, the answer is the count";
            return true;
        }
        // GroupBy(key).Count() over a primitive key: the number of distinct keys is the count of a set of keys, and the key selector is called once per element in source order, as the BCL's lookup does.
        if (groupKeysOnly)
        {
            var generic = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
            var constraints = TypeConstraints();
            var keySequence = sourceType is IArrayTypeSymbol ? "__source" : $"(global::System.Collections.Generic.IEnumerable<{TypeName(steps[0].Input)}>)__source";
            // The keys are ints computed by a pure lambda over an array: the set is the bitmap over the range of the keys (a first pass finds the range; the lambda cannot be observed running twice).
            var intKeys = sourceType is IArrayTypeSymbol { Rank: 1 } && steps[0].Method.TypeArguments[1].SpecialType == SpecialType.System_Int32 && steps[0].Args[0].Expression is LambdaExpressionSyntax pureKey1 && DeferredPlanner.PureLambda(pureKey1, model);
            helper = $"internal static int Query{id}{generic}({string.Join(", ", parameters)}) {constraints} {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); " +
                (intKeys ? $"int __lo = int.MaxValue, __hi = int.MinValue; foreach (var __value in __source) {{ int __key = __arg0_0(__value); if (__key < __lo) __lo = __key; if (__key > __hi) __hi = __key; }} var __keySet = global::LinqLiteIntSet.ForKeys(__lo, __hi, __source.Length); int __count = 0; foreach (var __value in __source) {{ if (__keySet.Add(__arg0_0(__value))) __count++; }} return __count; }}"
                : $"var __keySet = new global::System.Collections.Generic.HashSet<{TypeName(steps[0].Method.TypeArguments[1])}>(); foreach (var __value in {keySequence}) {{ __keySet.Add(__arg0_0(__value)); }} return __keySet.Count; }}");
            helper = inliner.InsertInto(helper, id);
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
            reason = "GroupBy(key).Count() over a primitive key: the distinct keys are counted in a set";
            return true;
        }
        if (groupKeysSelect)
        {
            var generic = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
            var constraints = TypeConstraints();
            var keySequence = sourceType is IArrayTypeSymbol ? "__source" : $"(global::System.Collections.Generic.IEnumerable<{TypeName(steps[0].Input)}>)__source";
            // The keys are ints computed by a pure lambda over an array: the set is the bitmap over the range of the keys (a first pass finds the range; the lambda cannot be observed running twice).
            var intKeys = sourceType is IArrayTypeSymbol { Rank: 1 } && steps[0].Method.TypeArguments[1].SpecialType == SpecialType.System_Int32 && steps[0].Args[0].Expression is LambdaExpressionSyntax pureKey2 && DeferredPlanner.PureLambda(pureKey2, model);
            var keyType = TypeName(steps[0].Method.TypeArguments[1]);
            helper = $"internal static {keyType}[] Query{id}{generic}({string.Join(", ", parameters)}) {constraints} {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); " +
                (intKeys ? $"int __lo = int.MaxValue, __hi = int.MinValue; foreach (var __value in __source) {{ int __key = __arg0_0(__value); if (__key < __lo) __lo = __key; if (__key > __hi) __hi = __key; }} var __keySet = global::LinqLiteIntSet.ForKeys(__lo, __hi, __source.Length); var __result = new global::LinqLiteArrayBuilder<int>(); try {{ foreach (var __value in __source) {{ var __key = __arg0_0(__value); if (__keySet.Add(__key)) __result.Add(__key); }} return __result.ToArray(); }} finally {{ __result.Dispose(); }} }}"
                : $"var __keySet = new global::System.Collections.Generic.HashSet<{keyType}>(); var __result = new global::LinqLiteArrayBuilder<{keyType}>(); try {{ foreach (var __value in {keySequence}) {{ var __key = __arg0_0(__value); if (__keySet.Add(__key)) __result.Add(__key); }} return __result.ToArray(); }} finally {{ __result.Dispose(); }} }}");
            helper = inliner.InsertInto(helper, id);
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
            reason = "GroupBy(key).Select(g => g.Key).ToArray() over a primitive key: the distinct keys in first-seen order, no groups";
            return true;
        }
        // Chunk directly on an array: no user code runs between the reads, so each chunk is one exact-size copy (the streaming growth policy of the general
        // path allocates a doubling prefix of the first chunk that the BCL does not allocate for an array source).
        if (steps.Count == 2 && steps[0].Method.Name == "Chunk" && terminal is "ToArray" or "ToList" && sourceType is IArrayTypeSymbol { Rank: 1 })
        {
            var generic = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
            var constraints = TypeConstraints();
            var toList = terminal == "ToList";
            helper = $"internal static {TypeName(last.Method.ReturnType)} Query{id}{generic}({string.Join(", ", parameters)}) {constraints} {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); int __size = __arg0_0; if (__size < 1) throw new global::System.ArgumentOutOfRangeException(\"size\"); " +
                $"int __chunks = __source.Length == 0 ? 0 : (int)(((long)__source.Length + __size - 1) / __size); " +
                (toList ? $"var __result = new global::System.Collections.Generic.List<{ArrayOf(steps[0].Input)}>(__chunks); " : $"var __result = {NewArray(model.Compilation.CreateArrayTypeSymbol(steps[0].Input), "__chunks")}; ") +
                $"for (int __c = 0; __c < __chunks; __c++) {{ int __from = __c * __size; int __take = global::System.Math.Min(__size, __source.Length - __from); var __chunk = {NewArray(steps[0].Input, "__take")}; global::System.Array.Copy(__source, __from, __chunk, 0, __take); " +
                (toList ? "__result.Add(__chunk); " : "__result[__c] = __chunk; ") + "} return __result; }";
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
            reason = "Chunk of an array: one exact-size copy per chunk";
            return true;
        }
        // TakeLast and SkipLast directly on an array: BCL slices by count without enumerating; one exact-size copy of the window is the same observable result.
        if (steps.Count == 2 && steps[0].Method.Name is "TakeLast" or "SkipLast" && terminal is "ToArray" or "ToList" && sourceType is IArrayTypeSymbol { Rank: 1 })
        {
            var generic = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
            var constraints = TypeConstraints();
            var windowType = TypeName(steps[0].Input);
            var toList = terminal == "ToList";
            var empty = toList ? $"new global::System.Collections.Generic.List<{windowType}>()" : $"global::System.Array.Empty<{windowType}>()";
            var window = steps[0].Method.Name == "TakeLast"
                ? $"if (__n <= 0) return {empty}; int __take = __n < __source.Length ? __n : __source.Length; int __from = __source.Length - __take;"
                : $"int __take = __n <= 0 ? __source.Length : (__n < __source.Length ? __source.Length - __n : 0); int __from = 0; if (__take == 0) return {empty};";
            var copy = toList
                ? $"var __window = new global::System.Collections.Generic.List<{windowType}>(__take); for (int __i = 0; __i < __take; __i++) __window.Add(__source[__from + __i]); return __window;"
                : $"var __window = {NewArray(steps[0].Input, "__take")}; global::System.Array.Copy(__source, __from, __window, 0, __take); return __window;";
            helper = $"internal static {TypeName(last.Method.ReturnType)} Query{id}{generic}({string.Join(", ", parameters)}) {constraints} {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); int __n = __arg0_0; {window} {copy} }}";
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
            reason = "TakeLast/SkipLast of an array: one exact-size window copy";
            return true;
        }
        // Ported from dotnet/runtime v10.0.0 System.Linq ToCollection.cs (ToHashSet) and Distinct.SpeedOpt.cs (DistinctIterator ToArray, ToList, GetCount) (MIT, (c) .NET Foundation and Contributors; see THIRD-PARTY-NOTICES.md).
        // `source.ToHashSet(comparer)` is `new HashSet<T>(source, comparer)` (no pre-sizing of its own), and Distinct(comparer) over a source that is not an array answers ToArray, ToList and Count from the same constructor:
        // the HashSet constructor decides by the runtime type of the source (a HashSet with an equal comparer is copied without calling it, an ICollection sizes the table), so the constructor itself is the exact port.
        if (steps.Count == 1 && terminal == "ToHashSet" && last.Args.Count == 1 || distinctSetSource && sourceType is not IArrayTypeSymbol)
        {
            var generic = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
            var constraints = TypeConstraints();
            var setElement = TypeName(steps[0].Input);
            var setCreate = $"new global::System.Collections.Generic.HashSet<{setElement}>((global::System.Collections.Generic.IEnumerable<{setElement}>)__source, __arg0_0)";
            var setTail = terminal switch
            {
                "ToHashSet" => $"return {setCreate};",
                "Count" => $"return {setCreate}.Count;",
                "ToList" => $"return new global::System.Collections.Generic.List<{setElement}>({setCreate});",
                _ => $"var __set = {setCreate}; int __count = __set.Count; if (__count == 0) return global::System.Array.Empty<{setElement}>(); var __array = {NewArray(steps[0].Input, "__count")}; __set.CopyTo(__array, 0); return __array;",
            };
            helper = $"internal static {TypeName(last.Method.ReturnType)} Query{id}{generic}({string.Join(", ", parameters)}) {constraints} {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); {setTail} }}";
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
            reason = terminal == "ToHashSet" ? "ToHashSet(comparer) is the HashSet constructor over the source" : "Distinct(comparer) over a non-array source answers from the HashSet constructor over the source";
            return true;
        }
        var (dictionarySelectors, dictionaryComparerAt) = terminal is "ToDictionary" or "ToLookup" ? DictionaryShape(last.Parameters) : (0, -1);
        var dictionaryComparer = dictionaryComparerAt < 0 ? string.Empty : $"__arg{steps.Count - 1}_{dictionaryComparerAt}";
        var dictionaryElement = dictionarySelectors == 2;
        var dictionaryProbe = dictionaryChain && dictionarySelectors != 0 && steps.Take(steps.Count - 1).All(s => s.Method.Name is not ("Where" or "Distinct"));
        // The BCL boxes a struct source once for the whole projection and uses that one object for the count probe and the enumeration: so does this helper, by taking the source as the interface.
        if (dictionaryProbe && sourceType.IsValueType) parameters[0] = $"global::System.Collections.Generic.IEnumerable<{TypeName(steps[0].Input)}> __source";
        // ToDictionary straight on a source: the BCL decides by the runtime type. It sizes the table from Count (ICollection<T> or the non-generic ICollection, as TryGetNonEnumeratedCount does; the generated code must not call LINQ itself, so the cheap count of a BCL iterator is not replicated and such a source only grows its table; an empty
        // collection returns before anything else is read) and sizes the table with it, reads an array by index, a List<T> as a span (no version check) and anything else through its enumerator.
        // Ported from dotnet/runtime v10.0.0 ToCollection.cs: ToDictionary(pairs, comparer) over KeyValuePair elements is `new Dictionary<K, V>(source, comparer)`, which decides by the runtime type of the source.
        if (terminal == "ToDictionary" && steps.Count == 1 && dictionarySelectors == 0 && !last.Input.IsTupleType)
        {
            var generic = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
            var constraints = TypeConstraints();
            var dictionary = TypeName(last.Method.ReturnType);
            helper = $"internal static {dictionary} Query{id}{generic}({string.Join(", ", parameters)}) {constraints} {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); return new {dictionary}((global::System.Collections.Generic.IEnumerable<{TypeName(last.Input)}>)__source, {(dictionaryComparer.Length == 0 ? "null" : dictionaryComparer)}); }}";
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
            reason = "ToDictionary over pairs is the Dictionary constructor over the source";
            return true;
        }
        if (terminal == "ToDictionary" && steps.Count == 1)
        {
            var generic = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
            var constraints = TypeConstraints();
            var element = TypeName(last.Input);
            var dictionary = TypeName(last.Method.ReturnType);
            var comparerSuffix = dictionaryComparer.Length == 0 ? string.Empty : ", " + dictionaryComparer;
            string Add(string item) => dictionarySelectors == 0 ? $"__result.Add({PairKey(last.Input, item)}, {PairValue(last.Input, item)});" : $"__result.Add(__arg0_0({item}), {(dictionaryElement ? $"__arg0_1({item})" : item)});";
            // The BCL receives the source as one IEnumerable<T> (a boxed copy of a struct) and uses that same object for the count probe and the enumeration; so does this helper.
            helper = $"internal static {dictionary} Query{id}{generic}({string.Join(", ", parameters)}) {constraints} {{ var __sequence = (global::System.Collections.Generic.IEnumerable<{element}>)__source; global::System.ArgumentNullException.ThrowIfNull(__sequence, \"source\"); {delegateChecks}int __capacity = 0; " +
                $"bool __sized = false; if (__sequence is global::System.Collections.Generic.ICollection<{element}> __collection) {{ __capacity = __collection.Count; __sized = true; }} else if (__sequence is global::System.Collections.ICollection __plain) {{ __capacity = __plain.Count; __sized = true; }} if (__sized && __capacity == 0) return new {dictionary}({dictionaryComparer}); " +
                $"var __result = new {dictionary}(__capacity{comparerSuffix}); " +
                $"if (__sequence is {ArrayOf(last.Input)} __array) {{ foreach (var __item in __array) {Add("__item")} }} " +
                $"else if (__sequence is global::System.Collections.Generic.List<{element}> __list) {{ foreach (var __item in global::System.Runtime.InteropServices.CollectionsMarshal.AsSpan(__list)) {Add("__item")} }} " +
                $"else {{ foreach (var __item in __sequence) {Add("__item")} }} return __result; }}";
            helper = inliner.InsertInto(helper, id);
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
            reason = "ToDictionary by the runtime type of the source: capacity from Count, array by index, List<T> as a span, otherwise the enumerator";
            return true;
        }
        if (directOrderedCount)
        {
            var generic = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
            var constraints = TypeConstraints();
            helper = $"internal static {TypeName(last.Method.ReturnType)} Query{id}{generic}({string.Join(", ", parameters)}) {constraints} {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); {delegateChecks} return {(terminal == "Any" ? "__source.Length != 0" : "__source.Length")}; }}";
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
            reason = "ordered array count without evaluating keys";
            return true;
        }
        if (orderedScan)
        {
            var descending = steps[0].Method.Name.EndsWith("Descending", StringComparison.Ordinal);
            var keyBare = steps[0].Method.Name is "Order" or "OrderDescending";
            var keyType = TypeName(keyBare ? steps[0].Method.TypeArguments[0] : steps[0].Method.TypeArguments[1]);
            var scanType = TypeName(steps[0].Input);
            var generic = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
            var constraints = TypeConstraints();
            var comparerText = (keyBare ? steps[0].Method.TypeArguments[0] : steps[0].Method.TypeArguments[1]).SpecialType == SpecialType.System_String ? "global::System.StringComparer.CurrentCulture" : $"global::System.Collections.Generic.Comparer<{keyType}>.Default";
            var first = terminal is "First" or "FirstOrDefault";
            var compare = descending ? "__comparer.Compare(__lastKey, __key)" : "__comparer.Compare(__key, __lastKey)";
            var missing = terminal == "First" ? "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");" : terminal == "Last" ? "throw new global::System.InvalidOperationException(\"Sequence contains no elements\");" : $"return {defaultValue};";
            helper = $"internal static {TypeName(last.Method.ReturnType)} Query{id}{generic}({string.Join(", ", parameters)}) {constraints} {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); {delegateChecks} var __comparer = {comparerText}; bool __found = false; {scanType} __value = default!; {keyType} __lastKey = default!; " +
                $"foreach (var __item in __source) {{ var __key = {(keyBare ? "__item" : "__arg0_0(__item)")}; if (!__found) {{ __found = true; __value = __item; __lastKey = __key; }} else {{ int __cmp = {compare}; if ({(first ? "__cmp < 0" : "__cmp >= 0")}) {{ __value = __item; __lastKey = __key; }} }} }} if (!__found) {missing} return __value; }}";
            helper = inliner.InsertInto(helper, id);
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
            reason = "ordered First or Last by one scan with the key selector called once per element, as the BCL does";
            return true;
        }
        if (orderScanMulti)
        {
            var first = terminal is "First" or "FirstOrDefault" or "Any" || elementAtZero;
            var generic = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
            var constraints = TypeConstraints();
            var scanElement = TypeName(steps[bufferStart].Input);
            bool NoSelector(int j) => steps[bufferStart + j].Method.Name is "Order" or "OrderDescending";
            string LevelKeyType(int j) => TypeName(steps[bufferStart + j].Method.TypeArguments[NoSelector(j) ? 0 : 1]);
            string LevelKey(int j) => NoSelector(j) ? "__item" : $"__arg{bufferStart + j}_0(__item)";
            var cacheCondition = first ? "__c < 0" : "__c >= 0";
            string Set(int from) => string.Concat(Enumerable.Range(from, bufferCount - from).Select(j => $"__last{j} = {LevelKey(j)}; "));
            string Compare(int j)
            {
                var descendingLevel = steps[bufferStart + j].Method.Name.EndsWith("Descending", StringComparison.Ordinal);
                var comparer = $"__cmp{j}";
                if (bufferCount == 1 && (predCount == 0 || elementAtZero))
                {
                    // One key without a predicate (TryGetFirst, TryGetLast of OrderedIterator): the new key is compared with the best one directly.
                    var op = first ? (descendingLevel ? ">" : "<") : (descendingLevel ? "<=" : ">=");
                    return $"var __n0 = {LevelKey(0)}; if ({comparer}.Compare(__n0, __last0) {op} 0) {{ __last0 = __n0; __value = __item; }} ";
                }
                var text = $"var __n{j} = {LevelKey(j)}; __c = {(descendingLevel ? $"{comparer}.Compare(__last{j}, __n{j})" : $"{comparer}.Compare(__n{j}, __last{j})")}; ";
                if (j == bufferCount - 1) return text + $"if ({cacheCondition}) __last{j} = __n{j}; ";
                return text + $"if (__c == 0) {{ {Compare(j + 1)}}} else if ({cacheCondition}) {{ __last{j} = __n{j}; {Set(j + 1)}}} ";
            }
            var tailValue = "__value";
            for (var j = steps.Count - 1 - tailSelects; j < steps.Count - 1; j++) tailValue = $"__arg{j}_0({tailValue})";
            var pipeline = new StringBuilder();
            var scanCurrent = "__x";
            for (var j = 0; j < bufferStart; j++)
            {
                if (steps[j].Method.Name == "Where") pipeline.Append($"if (!__arg{j}_0({scanCurrent})) continue; ");
                else { pipeline.Append($"var __s{j} = __arg{j}_0({scanCurrent}); "); scanCurrent = $"__s{j}"; }
            }
            var levels = string.Concat(Enumerable.Range(0, bufferCount).Select(j => $"{LevelKeyType(j)} __last{j} = default!; global::System.Collections.Generic.IComparer<{LevelKeyType(j)}> __cmp{j} = {(OrderComparerAt(steps[bufferStart + j]) >= 0 ? $"__arg{bufferStart + j}_{OrderComparerAt(steps[bufferStart + j])} ?? " : "")}global::System.Collections.Generic.Comparer<{LevelKeyType(j)}>.Default; "));
            var lastPredicate = !first && predCount == 1 ? $"if (!__arg{steps.Count - 1}_0(__item)) continue; " : "";
            var missing = terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\");" : terminal is "First" or "Last" ? $"throw new global::System.InvalidOperationException(\"{(predCount == 1 ? "Sequence contains no matching element" : "Sequence contains no elements")}\");" : $"return {defaultValue};";
            helper = $"internal static {TypeName(last.Method.ReturnType)} Query{id}{generic}({string.Join(", ", parameters)}) {constraints} {{ global::System.ArgumentNullException.ThrowIfNull(__source, \"source\"); {delegateChecks} bool __found = false; {scanElement} __value = default!; int __c = 0; {levels}" +
                $"foreach (var __x in __source) {{ {pipeline}var __item = {scanCurrent}; {lastPredicate}if (!__found) {{ __found = true; __value = __item; {Set(0)}}} else {{ {Compare(0)}{(bufferCount == 1 && (predCount == 0 || elementAtZero) ? "" : $"if ({cacheCondition}) __value = __item;")} }} }} if (!__found) {missing} return {tailValue}; }}";
            if (terminal == "Any") helper = helper.Replace("if (!__found) " + missing + " return __value; }", "return __found; }");
            helper = inliner.InsertInto(helper, id);
            replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
            reason = "ordered First or Last by one scan with a caching comparer chain (OrderedEnumerable.SpeedOpt.cs): later key selectors run only when the earlier levels tie";
            return true;
        }
        ITypeSymbol? numericType = null;
        var nullableNumeric = false;
        var minMaxComparer = terminal is "Min" or "Max" && last.Args.Count == 1 && last.Parameters[0].Type is INamedTypeSymbol { OriginalDefinition.MetadataName: "IComparer`1" };
        // Min and Max over a type that has no numeric overload (strings, dates, user types) or with a comparer: the generic loop of Min.cs and Max.cs (v10.0.0): a type that admits null skips nulls, the others throw on an empty sequence.
        ITypeSymbol? genericType = null;
        if (IsNumericTerminal(terminal))
        {
            numericType = last.Args.Count == 0 || minMaxComparer ? last.Input : ((INamedTypeSymbol)last.Parameters[0].Type).DelegateInvokeMethod!.ReturnType;
            var wholeType = numericType;
            if (numericType is INamedTypeSymbol nt && nt.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            { nullableNumeric = true; numericType = nt.TypeArguments[0]; }
            if (minMaxComparer || numericType.SpecialType is not (SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal))
            {
                if (terminal is not ("Min" or "Max") || wholeType is ITypeParameterSymbol || !UsableType(wholeType)) return false;
                genericType = wholeType; numericType = null; nullableNumeric = false;
            }
        }
        var resultType = TypeName(last.Method.ReturnType);
        var elementType = TypeName(last.Input);
        // The BCL builds the list of a GroupBy that only projects (result selector, or Select stages) with the lookup's group count as its capacity.
        var groupCapacity = groupBy && terminal == "ToList" && steps.Skip(groupAt + 1).Take(steps.Count - 2 - groupAt).All(x => x.Method.Name == "Select" && x.Parameters[0].Type is INamedTypeSymbol { DelegateInvokeMethod.Parameters.Length: 1 });
        var body = new StringBuilder();
        var sequenceSetup = string.Empty;
        // Distinct().ToList()/ToArray(): the set already holds the elements in encounter order (nothing is removed), so the result is built once with its exact size.
        // Distinct of int elements over an int array without a comparer, answered by ToArray: the keys are tracked in LinqLiteIntSet and the result is built in the order of the first sequence (the exact-size array of the builder).
        var distinctIntSet = steps.Count == 2 && steps[0].Method.Name == "Distinct" && steps[0].Args.Count == 0 && terminal == "ToArray" && !distinctFirstOnly && sourceType is IArrayTypeSymbol { Rank: 1 } && steps[0].Input.SpecialType == SpecialType.System_Int32 && !midRun;
        var distinctList = steps.Count == 2 && steps[0].Method.Name == "Distinct" && terminal is "ToList" or "ToArray" && !distinctFirstOnly && !distinctIntSet;
        // OrderBy, ThenBy, Order(Descending) as the last stage before ToArray: the result has exactly as many elements as the ordering buffered, so it is allocated once, at its size, and written by position (no builder, no copy out of it).
        var orderedExact = bufferCount != 0 && steps[bufferStart].Method.Name != "Reverse" && terminal == "ToArray" && bufferStart + bufferCount == steps.Count - 1 && takeLastAt < 0 && !distinctList;
        if (takeLastAt >= 0 || distinctList) { /* the queue or the set is the result: no builder or list */ }
        else if (orderedExact) body.AppendLine($"{ArrayOf(last.Input)} __result = null!;");
        else if (terminal == "ToArray") body.AppendLine($"var __result = new global::LinqLiteArrayBuilder<{elementType}>();");
        else if (terminal == "ToList" && groupCapacity) body.AppendLine($"global::System.Collections.Generic.List<{elementType}> __result = null!;");
        else if (terminal == "ToList" && unionToList) { /* the set is the result */ }
        else if (terminal == "ToList" && concatToList)
        {
            // The first sequence of Concat is the empty array when the source is an empty array (Where and Select return it): Concat hands back the second operand itself, and ToList of that is a list of exactly its elements.
            var windowFirst = IsWindowSelectLead(steps, midRunStart);
            var upstreamCount = windowFirst ? "__fc" : steps.Take(midRunStart).Any(x => x.Method.Name == "Where") ? string.Empty : sourceType is IArrayTypeSymbol ? "__source.Length" : $"((global::System.Collections.Generic.ICollection<{TypeName(steps[0].Input)}>)__source).Count";
            var operandCount = $"((global::System.Collections.Generic.ICollection<{elementType}>)__arg{midRunStart}_0).Count";
            if (windowFirst)
            {
                // IListSkipTakeIterator.Count (GetAdjustedCount over the live count of the source); a window the run made empty is the empty array, which Concat answers with the other operand.
                body.AppendLine(PartitionWindow(steps, midRunStart));
                body.AppendLine($"if (__pempty) return new global::System.Collections.Generic.List<{elementType}>(__arg{midRunStart}_0);");
                body.AppendLine($"int __wn = {(sourceType is IArrayTypeSymbol ? "__source.Length" : "__source.Count")}; int __fc = __wn <= __pmin ? 0 : global::System.Math.Min(__wn - 1, __pmax) - __pmin + 1;");
            }
            else if (sourceType is IArrayTypeSymbol) body.AppendLine($"if (__source.Length == 0) return new global::System.Collections.Generic.List<{elementType}>(__arg{midRunStart}_0);");
            body.AppendLine(upstreamCount.Length == 0
                ? $"var __result = new global::System.Collections.Generic.List<{elementType}>();"
                : $"var __result = new global::System.Collections.Generic.List<{elementType}>(checked({upstreamCount} + {operandCount}));");
        }
        else if (terminal == "ToList" && !midRun && tailStart < steps.Count - 1 && steps.Skip(tailStart).Take(steps.Count - 1 - tailStart).All(x => x.Method.Name is "Append" or "Prepend") && (sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType))
            && (tailStart == 0 || steps.Take(tailStart).All(x => x.Method.Name == "Select") || IsWindowSelectLead(steps, tailStart)) && sourceType.TypeKind != TypeKind.Error)
        {
            // AppendPrepend1Iterator.ToList and AppendPrependN.ToList: the list has the cheap count of the iterator in front (the array or list, the Select iterators over it and the partition keep that count) plus the items, a window in front is
            // the partition iterator's count; the items and the elements are then added without growth.
            var windowed = tailStart > 0 && IsWindowSelectLead(steps, tailStart);
            var capacityCount = sourceType is IArrayTypeSymbol ? "__source.Length" : "__source.Count";
            if (windowed)
            {
                body.AppendLine(PartitionWindow(steps, tailStart));
                body.AppendLine($"int __wn = {capacityCount}; int __fc = __pempty || __wn <= __pmin ? 0 : global::System.Math.Min(__wn - 1, __pmax) - __pmin + 1;");
                capacityCount = "__fc";
            }
            body.AppendLine($"var __result = new global::System.Collections.Generic.List<{elementType}>(checked({capacityCount} + {steps.Count - 1 - tailStart}));");
        }
        else if (terminal == "ToList") body.AppendLine($"var __result = new global::System.Collections.Generic.List<{elementType}>();");
        else if (terminal == "ToDictionary" && dictionaryProbe)
            // Only Select stages before the terminal: the BCL asks the source of the projection for its count before enumerating (a runtime List<T> through its concrete Count, any other IList<T> or array through the interface), sizes the table with it and
            // returns an empty dictionary without enumerating when it is zero. Any other source has no cheap count and is not asked.
            body.AppendLine($"int __capacity = 0; bool __sized = false; if ((object)__source is global::System.Collections.Generic.List<{TypeName(steps[0].Input)}> __list) {{ __capacity = __list.Count; __sized = true; }} else if ((object)__source is global::System.Collections.Generic.IList<{TypeName(steps[0].Input)}> __ilist) {{ __capacity = __ilist.Count; __sized = true; }} if (__sized && __capacity == 0) return new {resultType}({dictionaryComparer}); var __result = new {resultType}(__capacity{(dictionaryComparer.Length == 0 ? "" : ", " + dictionaryComparer)});");
        else if (terminal == "ToDictionary" && midRun)
        {
            // TryGetNonEnumeratedCount of the iterator (GetCount(onlyIfCheap: true)): Append and Prepend add their items to the count of the source, DefaultIfEmpty is the count of the source (1 for an empty one), Concat the checked sum
            // of the counts of the two collections; Chunk is no Iterator<T> and has no count. A count of 0 is the empty dictionary without enumerating.
            var kind = steps[midRunStart].Method.Name;
            var sourceItem = TypeName(steps[0].Input);
            var windowDict = midRunStart > 0 && steps.Take(midRunStart).All(IsIntWindowStep);
            var capacityCode = windowDict ? kind switch
            {
                // The window in front is the IList partition iterator: its count is the live count of the source clipped to the window; a window the run made empty is the empty array.
                "Append" or "Prepend" => $"__capacity = __fc + {midRunEnd - midRunStart}; __sized = true;",
                "DefaultIfEmpty" => "__capacity = __fc == 0 ? 1 : __fc; __sized = true;",
                "Concat" => $"if ((object)__arg{midRunStart}_0 is global::System.Collections.Generic.ICollection<{sourceItem}> __sc2) {{ __capacity = __pempty ? __sc2.Count : checked(__fc + __sc2.Count); __sized = true; }}",
                _ => string.Empty,
            } : kind switch
            {
                "Append" or "Prepend" => $"if ((object)__source is global::System.Collections.Generic.ICollection<{sourceItem}> __sc) {{ __capacity = __sc.Count + {midRunEnd - midRunStart}; __sized = true; }}",
                "DefaultIfEmpty" => $"if ((object)__source is global::System.Collections.Generic.ICollection<{sourceItem}> __sc) {{ __capacity = __sc.Count; if (__capacity == 0) __capacity = 1; __sized = true; }}",
                "Concat" => $"if ((object)__source is global::System.Collections.Generic.ICollection<{sourceItem}> __sc && (object)__arg{midRunStart}_0 is global::System.Collections.Generic.ICollection<{sourceItem}> __sc2) {{ __capacity = checked(__sc.Count + __sc2.Count); __sized = true; }}",
                _ => string.Empty,
            };
            if (windowDict) body.AppendLine(PartitionWindow(steps, midRunStart) + $"int __wn = {(sourceType is IArrayTypeSymbol ? "__source.Length" : "__source.Count")}; int __fc = __pempty || __wn <= __pmin ? 0 : global::System.Math.Min(__wn - 1, __pmax) - __pmin + 1;");
            body.AppendLine($"int __capacity = 0; bool __sized = false; {capacityCode} if (__sized && __capacity == 0) return new {resultType}({dictionaryComparer}); var __result = new {resultType}(__capacity{(dictionaryComparer.Length == 0 ? "" : ", " + dictionaryComparer)});");
        }
        else if (terminal == "ToDictionary") body.AppendLine($"var __result = new {resultType}({dictionaryComparer});");
        else if (terminal == "SequenceEqual")
        {
            var second = $"__arg{steps.Count - 1}_0";
            var defaultComparer = $"global::System.Collections.Generic.EqualityComparer<{TypeName(last.Input)}>.Default";
            var comparerValue = last.Args.Count == 2 ? $"(__arg{steps.Count - 1}_1 ?? {defaultComparer})" : defaultComparer;
            var secondIsArray = model.GetTypeInfo(last.Args[0].Expression).Type is IArrayTypeSymbol;
            // The BCL takes the second enumerator before the first sequence runs and falls back to the default equality comparer when none is given.
            sequenceSetup = ($"global::System.ArgumentNullException.ThrowIfNull({second}, \"second\"); var __seqComparer = {comparerValue}; {(secondIsArray ? $"var __seq2 = ({ArrayOf(last.Input)}){second}; int __seqj = 0;" : $"var __seq2 = (global::System.Collections.Generic.List<{TypeName(last.Input)}>){second}; var __seq2e = __seq2.GetEnumerator();")}\n");
        }
        else if (terminal == "ToLookup") body.AppendLine($"var __result = new global::LinqLiteLookup<{TypeName(last.Method.TypeArguments[1])}, {TypeName(dictionaryElement ? last.Method.TypeArguments[2] : last.Method.TypeArguments[0])}>({(dictionaryComparer.Length == 0 ? "null" : dictionaryComparer)});");
        else if (terminal == "ToHashSet") body.AppendLine($"var __result = new global::System.Collections.Generic.HashSet<{elementType}>({(last.Args.Count == 1 ? $"__arg{steps.Count - 1}_0" : "")});");
        else if (terminal == "Contains" && last.Args.Count == 2) body.AppendLine($"var __containsComparer = __arg{steps.Count - 1}_1 ?? global::System.Collections.Generic.EqualityComparer<{elementType}>.Default;");
        else if (terminal == "Count") body.AppendLine(longCount ? "long __result = 0;" : "int __result = 0;");
        else if (terminal == "Aggregate" && last.Args.Count == 1) body.AppendLine($"bool __found = false; {elementType} __result = default!;");
        else if (terminal == "Aggregate") body.AppendLine($"{(last.Args.Count == 3 ? TypeName(last.Method.TypeArguments[1]) : resultType)} __result = __arg{steps.Count - 1}_0;");
        else if (genericType != null)
            body.AppendLine($"bool __found = false; {TypeName(genericType)} __result = default!; global::System.Collections.Generic.IComparer<{TypeName(genericType)}> __cmp = {(minMaxComparer ? $"__arg{steps.Count - 1}_0 ?? " : "")}global::System.Collections.Generic.Comparer<{TypeName(genericType)}>.Default;");
        else if (numericType != null)
        {
            var accumulator = terminal == "Average" && numericType.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 ? "long" :
                terminal is "Sum" or "Average" && numericType.SpecialType == SpecialType.System_Single ? "double" : TypeName(numericType);
            body.AppendLine($"{accumulator} __result = 0; bool __found = false; long __count = 0;");
        }
        else if (pickForward && terminal is "Last" or "LastOrDefault") body.AppendLine($"bool __found = false; {TypeName(steps[preSelect].Input)} __pick = default!;");
        else if (terminal is "Single" or "SingleOrDefault" or "Last" or "LastOrDefault") body.AppendLine($"bool __found = false; {elementType} __result = default!;");
        else if (terminal is "MinBy" or "MaxBy") body.AppendLine($"bool __found = false; {elementType} __result = default!; {TypeName(last.Method.TypeArguments[1])} __bestKey = default!; global::System.Collections.Generic.IComparer<{TypeName(last.Method.TypeArguments[1])}> __cmp = {(last.Args.Count == 2 ? $"__arg{steps.Count - 1}_1 ?? " : "")}global::System.Collections.Generic.Comparer<{TypeName(last.Method.TypeArguments[1])}>.Default;");
        var releaseGuard = terminal == "ToArray" && takeLastAt < 0 && !distinctList && !orderedExact ? body.Length : -1;
        body.Append(tailDecls);
        body.Append(init);
        // ToArray of Append, Prepend or Concat directly over a Skip and Take window of an array (AppendPrependN.ToArray, Concat2Iterator.ToArray; ConcatNIterator copies only the sources that have items: the window iterator is an ICollection<T> and is copied with CopyTo, which takes
        // Slice(start, 0) of the array): a window that starts past the end of the array has a count of zero and a start past the length, and the slice refuses it. The window is merged here exactly as the iterator merges it.
        var windowEnd = steps.FindIndex(x => x.Method.Name is not ("Skip" or "Take"));
        if (terminal == "ToArray" && (sourceType is IArrayTypeSymbol { Rank: 1 } || IsListType(sourceType)) && windowEnd > 0 && steps.Take(windowEnd).Any(x => x.Method.Name == "Skip") && steps.Take(windowEnd).All(x => x.Args.Count == 1 && x.Args[0].NameColon == null && x.Parameters.Length == 1 && x.Parameters[0].Type.SpecialType == SpecialType.System_Int32)
            && steps.Count >= windowEnd + 2 && (steps.Skip(windowEnd).Take(steps.Count - 1 - windowEnd).All(x => x.Method.Name is "Append" or "Prepend") || steps.Count == windowEnd + 2 && steps[windowEnd].Method.Name == "Concat"))
            body.AppendLine("{ " + PartitionWindow(steps, windowEnd) + "if (!__pempty && __pmin > __source." + (sourceType is IArrayTypeSymbol ? "Length" : "Count") + ") throw new global::System.ArgumentOutOfRangeException(\"start\"); }");
        body.Append(sequenceSetup);
        body.Append(setBuilding);
        body.Append(tailPrepends);
        body.Append(takeJumps);
        if (zip) body.AppendLine($"var __second = ({TypeName(zipSecondType!)})__arg0_0;");
        // ToLookup (System.Linq Lookup.cs): the BCL answers an empty array (the source itself or what Where and Select return for one) with the shared empty lookup before anything else runs.
        if (terminal == "ToLookup")
            body.AppendLine($"if ((object)__source is {ArrayOf(steps[0].Input)} __emptyRoot && __emptyRoot.Length == 0) return global::LinqLiteEmptyLookup<{TypeName(last.Method.TypeArguments[1])}, {TypeName(dictionaryElement ? last.Method.TypeArguments[2] : last.Method.TypeArguments[0])}>.Instance;");
        if (groupBy)
        {
            var shape = groupShape!.Value;
            var groupKey = TypeName(steps[groupAt].Method.TypeArguments[1]);
            var groupElement = shape.Element >= 0 ? TypeName(steps[groupAt].Method.TypeArguments[2]) : TypeName(steps[groupAt].Input);
            var groupComparer = shape.Comparer >= 0 ? $"__arg{groupAt}_{shape.Comparer}" : "null";
            // The BCL (Lookup.Create) reads the whole source on the first MoveNext: the key selector, the group lookup or creation (hashing, comparer calls), then the element selector, per element.
            var groupSequence = sourceType is IArrayTypeSymbol ? "__source" : $"(global::System.Collections.Generic.IEnumerable<{TypeName(steps[0].Input)}>)__source";
            var groupLoop = groupAt == 0
                ? $"foreach (var __value in {groupSequence}) {{ __lookup.GetGrouping(__arg0_0(__value), true)!.Add({(shape.Element >= 0 ? $"__arg0_{shape.Element}(__value)" : "__value")}); }}"
                : joinGroup
                ? $"{joinHeader}\n{prefixOperations}{joinBuild}{joinOpen}{betweenOps}__lookup.GetGrouping(__arg{groupAt}_0({prefixCurrent}), true)!.Add({(shape.Element >= 0 ? $"__arg{groupAt}_{shape.Element}({prefixCurrent})" : prefixCurrent)});\n{(betweenOps.ToString().Contains("goto __between_next;", StringComparison.Ordinal) ? "__between_next:;\n" : "")}{joinClose}\n{(joinAt > 0 ? PrefixEnd("__join_next") + string.Concat(Enumerable.Range(0, joinAt).Where(j => steps[j].Method.Name == "Take").Select(j => $"if (__remaining{j} <= 0) break;\n")) : "")}{loopClose}"
                : $"foreach (var __item in {groupSequence}) {{\n{prefixOperations}__lookup.GetGrouping(__arg{groupAt}_0({prefixCurrent}), true)!.Add({(shape.Element >= 0 ? $"__arg{groupAt}_{shape.Element}({prefixCurrent})" : prefixCurrent)}); {PrefixEnd("__prefix_next")} }}";
            if (joinGroup) { joinHeader = ""; joinBuild = ""; joinOpen = ""; joinClose = ""; loopClose = "}"; }
            body.AppendLine($"var __lookup = new global::LinqLiteLookup<{groupKey}, {groupElement}>({groupComparer}); {groupLoop}{(groupCapacity ? $" __result = new global::System.Collections.Generic.List<{elementType}>(__lookup.Count);" : "")}");
            // GroupByResultIterator.GetCount (Grouping.SpeedOpt.cs): Count builds the lookup and answers its Count, the result selector never runs (LongCount and Any enumerate the groups, which calls it).
            if (shape.Result >= 0 && terminal == "Count" && !longCount && steps.Count == groupAt + 2 && steps[^1].Args.Count == 0)
            {
                body.AppendLine("return __lookup.Count;");
                var countGenerics = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
                helper = $"internal static {resultType} Query{id}{countGenerics}({string.Join(", ", parameters)}) {TypeConstraints()} {{\n{body}\n}}";
                helper = inliner.InsertInto(helper, id);
                replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
                reason = "Count of a GroupBy with a result selector: the lookup is built and counted, the selector is never called";
                return true;
            }
        }
        if (steps.Count == 1 && last.Args.Count == 0 && terminal is "Any" or "Count")
        {
            body.AppendLine($"if ((object)__source is global::System.Collections.Generic.ICollection<{elementType}> __genericCollection) return {(terminal == "Any" ? "__genericCollection.Count != 0" : "__genericCollection.Count")}; ");
            body.AppendLine($"if ((object)__source is global::System.Collections.ICollection __collection) return {(terminal == "Any" ? "__collection.Count != 0" : "__collection.Count")}; ");
        }
        if (steps.Count == 1 && terminal is "ElementAt" or "ElementAtOrDefault")
            body.AppendLine($"if ((object)__source is global::System.Collections.Generic.IList<{elementType}> __elementList) {{ if ((uint)__elementIndex >= (uint)__elementList.Count) {(terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\")" : "return default!")}; return __elementList[__elementIndex]; }}");
        if (steps.Count == 1 && terminal == "Contains" && last.Args.Count == 1) body.AppendLine($"if ((object)__source is global::System.Collections.Generic.ICollection<{elementType}> __containsCollection) return __containsCollection.Contains(__arg0_0);");
        if (steps.Count == 1 && predCount == 0 && terminal is "First" or "FirstOrDefault" or "Single" or "SingleOrDefault")
        {
            body.AppendLine($"if ((object)__source is global::System.Collections.Generic.IList<{elementType}> __list) {{");
            if (terminal == "FirstOrDefault") body.AppendLine($"if (__list.Count == 0) return {defaultValue}; return __list[0]; }}");
            else if (terminal == "SingleOrDefault") body.AppendLine($"int __listCount = __list.Count; if (__listCount == 0) return {defaultValue}; if (__listCount != 1) throw new global::System.InvalidOperationException(\"Sequence contains more than one element\"); return __list[0]; }}");
            else if (terminal == "First") body.AppendLine("if (__list.Count == 0) throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); return __list[0]; }");
            else body.AppendLine("int __listCount = __list.Count; if (__listCount == 0) throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); if (__listCount != 1) throw new global::System.InvalidOperationException(\"Sequence contains more than one element\"); return __list[0]; }");
        }
        if (steps.Count == 1 && terminal is "Last" or "LastOrDefault")
        {
            var predicate = predCount == 1;
            var missing = terminal == "Last" ? $"throw new global::System.InvalidOperationException(\"{(predicate ? "Sequence contains no matching element" : "Sequence contains no elements")}\");" : $"return {defaultValue};";
            body.AppendLine($"if ((object)__source is global::System.Collections.Generic.IList<{elementType}> __lastList) {{ for (int __i = __lastList.Count - 1; __i >= 0; __i--) {{ var __v = __lastList[__i]; {(predicate ? "if (!__arg0_0(__v)) continue; " : "")}return __v; }} {missing} }}");
        }
        ITypeSymbol KeySymbol(int j) => steps[bufferStart + j].Method.Name is "Order" or "OrderDescending" ? steps[bufferStart + j].Method.TypeArguments[0] : steps[bufferStart + j].Method.TypeArguments[1];
        string KeyOf(int j, string element) => steps[bufferStart + j].Method.Name is "Order" or "OrderDescending" ? element : $"__arg{bufferStart + j}_0({element})";
        // A count over an array or a List<T> through stages that never produce more elements than they read cannot pass int.MaxValue (a long count cannot pass long.MaxValue), so the increment needs no overflow check;
        // the BCL's span path does not check either, and the check cost the hosted benchmark one compare per element (count-predicate 0.87x).
        var boundedCount = longCount || !concat && !groupBy && joinKind == null && manyCount == 0 && (sourceType is IArrayTypeSymbol || sourceType is INamedTypeSymbol listType && SymbolEqualityComparer.Default.Equals(listType.OriginalDefinition, model.Compilation.GetTypeByMetadataName("System.Collections.Generic.List`1")))
            && steps.Take(steps.Count - 1).All(s => s.Method.Name is "Where" or "Select" or "Skip" or "Take" or "TakeWhile" or "SkipWhile" or "Reverse" or "Distinct" or "DistinctBy" or "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending" or "Order" or "OrderDescending" or "Cast" or "OfType" or "Except" or "Intersect" or "ExceptBy" or "IntersectBy");
        var sortedBuffer = bufferCount != 0 && steps[bufferStart].Method.Name != "Reverse";
        // One key of an integral type with the default comparer: the stable order is the order of (key, index), so one 64-bit value per element ((key << 32) | index) sorted as a primitive span gives the same
        // permutation without a comparison delegate (the BCL sorts the index map with a delegate; measured against it in docs/benchmarks.md).
        var compositeKey = sortedBuffer && bufferCount == 1 && OrderComparerAt(steps[bufferStart]) < 0 && KeySymbol(0).SpecialType is SpecialType.System_Int32 or SpecialType.System_Int16 or SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_UInt16 or SpecialType.System_Char or SpecialType.System_UInt32;
        string KeysType(int j) => compositeKey ? (KeySymbol(0).SpecialType == SpecialType.System_UInt32 ? "ulong" : "long") : TypeName(KeySymbol(j));
        if (bufferCount != 0)
        {
            var inputType = TypeName(steps[bufferStart].Input);
            body.AppendLine($"{ArrayOf(steps[bufferStart].Input)} __buffer;");
            // An array sorted whole into an array or a list: when every key selector is a pure lambda (primitive arithmetic over its parameter and locals), nothing runs between the sort and the last read that could change the source
            // (no comparer, no stage after the ordering, no terminal argument), so the sort reads the source array itself where the BCL reads its private copy; the result is a new array either way.
            var sortInPlaceSource = bufferStart == 0 && sourceType is IArrayTypeSymbol { Rank: 1 } && steps[bufferStart].Method.Name != "Reverse" && terminal is "ToArray" or "ToList" && bufferStart + bufferCount == steps.Count - 1
                && Enumerable.Range(0, bufferCount).All(j => steps[bufferStart + j].Method.Name is "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending" && steps[bufferStart + j].Args.Count == 1 && steps[bufferStart + j].Args[0].Expression is LambdaExpressionSyntax keyLambda && DeferredPlanner.PureLambda(keyLambda, model)
                    || steps[bufferStart + j].Method.Name is "Order" or "OrderDescending" && steps[bufferStart + j].Args.Count == 0);
            if (sortInPlaceSource) body.AppendLine("__buffer = __source;");
            else if (bufferStart == 0)
            {
                body.AppendLine($"if ((object)__source is global::System.Collections.Generic.ICollection<{inputType}> __bufferCollection) {{ __buffer = {NewArray(steps[bufferStart].Input, "__bufferCollection.Count")}; if (__buffer.Length != 0) __bufferCollection.CopyTo(__buffer, 0); }}");
                body.AppendLine($"else {{ var __items = new global::LinqLiteArrayBuilder<{inputType}>(); try {{ foreach (var __value in __source) __items.Add(__value); __buffer = __items.ToArray(); }} finally {{ __items.Dispose(); }} }}");
            }
            else if (steps.Take(bufferStart).All(p => p.Method.Name is "Skip" or "Take") && (sourceType is IArrayTypeSymbol { Rank: 1 } || sourceType is INamedTypeSymbol { OriginalDefinition.MetadataName: "List`1" }))
            {
                // Lambda-free Skip/Take window consumed whole: nothing can mutate the source between reads, so one range copy is equivalent (and exact-size).
                body.AppendLine($"int __start = 0; int __count = {(sourceType is IArrayTypeSymbol ? "__source.Length" : "__source.Count")};");
                for (var j = 0; j < bufferStart; j++)
                    body.AppendLine(steps[j].Method.Name == "Skip"
                        ? $"{{ int __n = __arg{j}_0; if (__n > 0) {{ if (__n > __count) __n = __count; __start += __n; __count -= __n; }} }}"
                        : $"{{ int __n = __arg{j}_0; if (__n < 0) __n = 0; if (__n < __count) __count = __n; }}");
                body.AppendLine(sourceType is IArrayTypeSymbol
                    ? $"__buffer = {NewArray(steps[bufferStart].Input, "__count")}; global::System.Array.Copy(__source, __start, __buffer, 0, __count);"
                    : $"__buffer = {NewArray(steps[bufferStart].Input, "__count")}; __source.CopyTo(__start, __buffer, 0, __count);");
            }
            else
            {
                body.AppendLine($"var __items = new global::LinqLiteArrayBuilder<{inputType}>(); try {{ foreach (var __item in __source) {{");
                body.Append(prefixOperations);
                body.AppendLine($"__items.Add({prefixCurrent}); __prefix_next:;");
                for (var j = 0; j < bufferStart; j++) if (steps[j].Method.Name == "Take") body.AppendLine($"if (__remaining{j} <= 0) break;");
                body.AppendLine("} __prefix_break:; __buffer = __items.ToArray(); } finally { __items.Dispose(); }");
            }
            body.AppendLine("int __bn = __buffer.Length;");
            if (orderedElementAt) body.AppendLine($"if (__elementIndex >= __bn) {(terminal == "ElementAt" ? "throw new global::System.ArgumentOutOfRangeException(\"index\")" : "return default!")};");
            if (steps[bufferStart].Method.Name == "Reverse") body.AppendLine("global::System.Array.Reverse(__buffer);");
            if (steps[bufferStart].Method.Name == "Reverse" && terminal == "ToArray" && steps.Count == bufferStart + 2) body.AppendLine("return __buffer;");
            else if (steps[bufferStart].Method.Name != "Reverse")
            {
                // Every rented array is owned by this try block and returned exactly once on every exit: normal end, early return, Take exit, exception.
                for (var j = 0; j < bufferCount; j++) body.AppendLine($"{KeysType(j)}[] __keys{j} = null!;");
                body.AppendLine("int[] __indexes = null!; int[] __counts = null!; long[] __sorted = null!;");
                body.AppendLine("try {");
                if (compositeKey)
                {
                    var descendingKey = steps[bufferStart].Method.Name.EndsWith("Descending", StringComparison.Ordinal);
                    var unsignedKey = KeySymbol(0).SpecialType == SpecialType.System_UInt32;
                    var keyValue = unsignedKey ? (descendingKey ? $"~{KeyOf(0, "__buffer[__i]")}" : KeyOf(0, "__buffer[__i]")) : (descendingKey ? $"~(int){KeyOf(0, "__buffer[__i]")}" : $"(int){KeyOf(0, "__buffer[__i]")}");
                    var wide = unsignedKey ? "ulong" : "long";
                    if (unsignedKey)
                    {
                        body.AppendLine($"__keys0 = global::System.Buffers.ArrayPool<{wide}>.Shared.Rent(__bn); for (int __i = 0; __i < __bn; __i++) __keys0[__i] = (({wide})({keyValue}) << 32) | (uint)__i;");
                        body.AppendLine("global::System.MemoryExtensions.Sort(new global::System.Span<" + wide + ">(__keys0, 0, __bn));");
                    }
                    else
                    {
                        // Stable counting sort when the keys span a small range (the order is the order of (key, index), and a stable placement by key alone is the same permutation): one histogram and one placement pass replace the
                        // comparison sort; the keys come out of the packed words, so no key is computed twice. A wide range keeps the sort of the packed words.
                        body.AppendLine($"__keys0 = global::System.Buffers.ArrayPool<{wide}>.Shared.Rent(__bn); int __kmin = int.MaxValue, __kmax = int.MinValue; for (int __i = 0; __i < __bn; __i++) {{ int __k = {keyValue}; if (__k < __kmin) __kmin = __k; if (__k > __kmax) __kmax = __k; __keys0[__i] = ((long)__k << 32) | (uint)__i; }}");
                        body.AppendLine("if (__bn >= 32 && (long)__kmax - __kmin <= (long)__bn * 4 + 1024)");
                        body.AppendLine("{ int __range = (int)((long)__kmax - __kmin) + 1; __counts = global::System.Buffers.ArrayPool<int>.Shared.Rent(__range + 1); global::System.Array.Clear(__counts, 0, __range + 1);");
                        body.AppendLine("for (int __i = 0; __i < __bn; __i++) __counts[(int)(__keys0[__i] >> 32) - __kmin + 1]++;");
                        body.AppendLine("for (int __r = 0; __r < __range; __r++) __counts[__r + 1] += __counts[__r];");
                        body.AppendLine("__sorted = global::System.Buffers.ArrayPool<long>.Shared.Rent(__bn);");
                        body.AppendLine("for (int __i = 0; __i < __bn; __i++) { long __w = __keys0[__i]; __sorted[__counts[(int)(__w >> 32) - __kmin]++] = __w; }");
                        body.AppendLine("var __swap = __keys0; __keys0 = __sorted; __sorted = __swap; }");
                        body.AppendLine("else global::System.MemoryExtensions.Sort(new global::System.Span<long>(__keys0, 0, __bn));");
                    }
                    // The index of each element is the low half of its sorted word and is read from there while the elements are consumed (no second array, no second pass); the words hold keys, so the finally
                    // block returns the array cleared after the consumption (or when the query is abandoned).
                }
                else
                {
                    for (var j = 0; j < bufferCount; j++)
                    {
                        var key = KeySymbol(j);
                        var keyType = TypeName(key);
                        var givenComparer = OrderComparerAt(steps[bufferStart + j]);
                        body.AppendLine(givenComparer >= 0 ? $"global::System.Collections.Generic.IComparer<{keyType}> __comparer{j} = __arg{bufferStart + j}_{givenComparer} ?? global::System.Collections.Generic.Comparer<{keyType}>.Default;"
                            : key.SpecialType == SpecialType.System_String ? $"var __comparer{j} = global::System.StringComparer.CurrentCulture;" : $"var __comparer{j} = global::System.Collections.Generic.Comparer<{keyType}>.Default;");
                    }
                    for (var j = 0; j < bufferCount; j++)
                    {
                        var keyType = TypeName(KeySymbol(j));
                        body.AppendLine($"__keys{j} = global::System.Buffers.ArrayPool<{keyType}>.Shared.Rent(__bn); for (int __i = 0; __i < __bn; __i++) __keys{j}[__i] = {KeyOf(j, "__buffer[__i]")};");
                    }
                    body.AppendLine("__indexes = global::System.Buffers.ArrayPool<int>.Shared.Rent(__bn); for (int __i = 0; __i < __bn; __i++) __indexes[__i] = __i;");
                    body.AppendLine("global::System.MemoryExtensions.Sort(new global::System.Span<int>(__indexes, 0, __bn), (int __a, int __b) => {");
                    for (var j = 0; j < bufferCount; j++)
                    {
                        var keyType = TypeName(KeySymbol(j));
                        var descending = steps[bufferStart + j].Method.Name.EndsWith("Descending", StringComparison.Ordinal);
                        // A given comparer is called as the BCL's EnumerableSorter does (OrderedEnumerable.cs CompareAnyKeys: Compare(keys[index1], keys[index2]), the descending flag applied to the sign).
                        body.AppendLine(OrderComparerAt(steps[bufferStart + j]) >= 0
                            ? $"int __cmp{j} = __comparer{j}.Compare(__keys{j}[__a], __keys{j}[__b]); if (__cmp{j} != 0) return ({(descending ? "true" : "false")} != (__cmp{j} > 0)) ? 1 : -1;"
                            : $"int __cmp{j} = __comparer{j}.Compare(__keys{j}[{(descending ? "__b" : "__a")}], __keys{j}[{(descending ? "__a" : "__b")}]); if (__cmp{j} != 0) return __cmp{j};");
                    }
                    body.AppendLine("return __a.CompareTo(__b); });");
                    for (var j = 0; j < bufferCount; j++) body.AppendLine($"global::System.Buffers.ArrayPool<{TypeName(KeySymbol(j))}>.Shared.Return(__keys{j}, global::System.Runtime.CompilerServices.RuntimeHelpers.IsReferenceOrContainsReferences<{TypeName(KeySymbol(j))}>()); __keys{j} = null!;");
                }
            }
        }
        // Both operands are arrays: read by index. The earlier shape enumerated an IEnumerable<T>[] of the two operands, which allocated the segment array and an enumerator per operand (32 bytes more than the BCL on Union.ToArray).
        if (concat) body.AppendLine($"for (int __seg = 0; __seg < 2; __seg++) {{ {ArrayOf(steps[0].Input)} __arr = __seg == 0 ? __source : ({ArrayOf(steps[0].Input)})__arg0_0;");
        if (zip) body.AppendLine("for (int __z = 0; __z < __source.Length && __z < __second.Length; __z++) { var __item = __arg0_1(__source[__z], __second[__z]);");
        else if (bufferCount != 0 && orderedExact) body.AppendLine($"__result = __bn == 0 ? global::System.Array.Empty<{elementType}>() : {NewArray(last.Input, "__bn")}; for (int __bi = 0; __bi < __bn; __bi++) {{ var __item = __buffer[{(compositeKey ? "unchecked((int)__keys0[__bi])" : "__indexes[__bi]")}];");
        else if (bufferCount != 0) body.AppendLine($"for (int __bi = 0; __bi < __bn; __bi++) {{ var __item = __buffer[{(steps[bufferStart].Method.Name == "Reverse" ? "__bi" : compositeKey ? "unchecked((int)__keys0[__bi])" : "__indexes[__bi]")}];");
        else if (midRun && midRunStart == 0 && midRunEnd == steps.Count - 1 && steps[0].Method.Name == "DefaultIfEmpty" && sourceType is IArrayTypeSymbol { Rank: 1 } && terminal is "Last" or "LastOrDefault")
        {
            // Last.cs TryGetLast(predicate): `source is IList` (a non-empty array returned by DefaultIfEmpty itself) is scanned from the end, the first match is the answer; an empty array is the iterator over it, which is the loop below.
            var lastIndex = steps.Count - 1;
            body.AppendLine($"if (__source.Length > 0) {{ for (int __ri = __source.Length - 1; __ri >= 0; --__ri) {{ var __rv = __source[__ri]; if (__arg{lastIndex}_0(__rv)) return __rv; }} {(terminal == "Last" ? "throw new global::System.InvalidOperationException(\"Sequence contains no matching element\");" : $"return {(steps[^1].Args.Count == 2 ? $"__arg{lastIndex}_1" : "default!")};")} }}");
            body.AppendLine(MidRunHeaderGuarded(steps, midRunStart, midRunEnd, operations.ToString()[..midBeforeLength], midBeforeCurrent, TypeName(steps[midRunEnd - 1].Output), TypeName(steps[0].Input), midRunStart > 0, TypeName(steps[midRunStart].Input), steps[midRunStart].Method.TypeArguments.Length > 1 ? TypeName(steps[midRunStart].Method.TypeArguments[1]) : string.Empty, IsTripleZip(steps[midRunStart]) ? TypeName(steps[midRunStart].Method.TypeArguments[2]) : string.Empty, steps[midRunStart].Method.Name == "Chunk" && midRunStart == 0 && sourceType is IArrayTypeSymbol { Rank: 1 }));
        }
        else if (midRun) body.AppendLine(MidRunHeaderGuarded(steps, midRunStart, midRunEnd, operations.ToString()[..midBeforeLength], midBeforeCurrent, TypeName(steps[midRunEnd - 1].Output), TypeName(steps[0].Input), midRunStart > 0, TypeName(steps[midRunStart].Input), steps[midRunStart].Method.TypeArguments.Length > 1 ? TypeName(steps[midRunStart].Method.TypeArguments[1]) : string.Empty, IsTripleZip(steps[midRunStart]) ? TypeName(steps[midRunStart].Method.TypeArguments[2]) : string.Empty, steps[midRunStart].Method.Name == "Chunk" && midRunStart == 0 && sourceType is IArrayTypeSymbol { Rank: 1 }, midRunStart == 0 && midRunEnd == 1 && steps[0].Method.Name == "Union" && steps[0].Args.Count == 1 && sourceType is IArrayTypeSymbol { Rank: 1 } && steps[0].Input.SpecialType == SpecialType.System_Int32 && model.GetTypeInfo(steps[0].Args[0].Expression).Type is IArrayTypeSymbol { Rank: 1 }, midRunStart == 0 && sourceType is IArrayTypeSymbol { Rank: 1 }));
        else if (runLength > 0) body.AppendLine($"for (int __pi = 0; !__pempty && (uint)__pi <= (uint)(__pmax - __pmin) && __pi < __plist.Count - __pmin; __pi++) {{ {TypeName(steps[0].Input)} __item = __plist[__pmin + __pi];");
        else body.AppendLine($"{(groupBy ? "foreach (var __item in __lookup) {" : concat ? $"for (int __ci = 0; __ci < __arr.Length; __ci++) {{ {TypeName(steps[0].Input)} __item = __arr[__ci];" : joinHeader.Length != 0 ? joinHeader : listWindowIndexLoop ? $"for (int __wi = 0; __wi < __source.Count; __wi++) {{ {TypeName(steps[0].Input)} __item = __source[__wi];" : "foreach (var __item in __source) {")}");
        if (joinAt > 0 && !joinGroup && joinKind != "RightJoin") body.Append(prefixOperations);
        body.Append(joinBuild);
        body.Append(joinOpen);
        var concatTailStart = -1;
        if (joinConcat) { body.Append(operations.ToString(0, concatSplit)); concatTailStart = body.Length; body.Append(operations.ToString(concatSplit, operations.Length - concatSplit)); }
        else body.Append(midRun ? operations.ToString()[midBeforeLength..] : operations.ToString());
        var ix = steps.Count - 1;
        if (predCount == 1 && terminal is "Any" or "Count" or "First" or "FirstOrDefault" or "Last" or "LastOrDefault" or "Single" or "SingleOrDefault") body.AppendLine($"if (!__arg{ix}_0({current})) goto __next;");
        if (last.Args.Count == 1 && !minMaxComparer && IsNumericTerminal(terminal)) { body.AppendLine($"var __numeric = __arg{ix}_0({current});"); current = "__numeric"; }
        if (numericType != null && nullableNumeric) { body.AppendLine($"if (!{current}.HasValue) goto __next;"); current += ".Value"; }
        // The BCL's floating-point Min returns at the first NaN, the first value included (probe min-first-nan-selector: the second selector call never happens; the reviewer's prediction was refuted).
        if (terminal == "Min" && numericType != null && numericType.SpecialType is SpecialType.System_Single or SpecialType.System_Double)
            body.AppendLine($"if (global::System.Double.IsNaN({current})) return {current};");
        switch (terminal)
        {
            case "Any": body.AppendLine("return true;"); break;
            case "All": body.AppendLine($"if (!__arg{ix}_0({current})) return false;"); break;
            case "Count": body.AppendLine(boundedCount ? "unchecked { __result++; }" : "checked { __result++; }"); break;
            case "Aggregate" when last.Args.Count == 1: body.AppendLine($"if (__found) __result = __arg{ix}_0(__result, {current}); else {{ __found = true; __result = {current}; }}"); break;
            case "Aggregate": body.AppendLine($"__result = __arg{ix}_1(__result, {current});"); break;
            case "ToDictionary": body.AppendLine(dictionarySelectors == 0 ? $"__result.Add({PairKey(last.Input, current)}, {PairValue(last.Input, current)});" : $"__result.Add(__arg{ix}_0({current}), {(dictionaryElement ? $"__arg{ix}_1({current})" : current)});"); break;
            case "Sum": body.AppendLine($"checked {{ __result += {current}; }}"); break;
            case "Average":
                // The BCL seeds a floating-point or decimal average with the first value (a lone -0.0 or -0m stays negative), and adds the rest.
                body.AppendLine(numericType!.SpecialType is SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal ? $"if (__count == 0) __result = {current}; else __result += {current}; __count++;" : $"checked {{ __result += {current}; __count++; }}");
                break;
            case "Min" or "Max" when genericType != null:
                {
                    var admitsNull = !genericType.IsValueType || genericType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T };
                    var compare = $"__cmp.Compare({current}, __result) {(terminal == "Min" ? "<" : ">")} 0";
                    body.AppendLine(admitsNull
                        ? $"if ({current} is not null) {{ if (!__found) {{ __found = true; __result = {current}; }} else if ({compare}) __result = {current}; }}"
                        : $"if (!__found) {{ __found = true; __result = {current}; }} else if ({compare}) __result = {current};");
                    break;
                }
            case "Min": body.AppendLine($"if (!__found || {current} < __result) __result = {current}; __found = true;"); break;
            case "Max": body.AppendLine($"if (!__found || {current} > __result{(numericType!.SpecialType is SpecialType.System_Single or SpecialType.System_Double ? " || global::System.Double.IsNaN(__result)" : "")}) __result = {current}; __found = true;"); break;
            case "First": case "FirstOrDefault": body.AppendLine($"return {current};"); break;
            case "Last" or "LastOrDefault" when pickForward: body.AppendLine("__found = true; __pick = " + current + ";"); break;
            case "Last": case "LastOrDefault": body.AppendLine("__found = true; __result = " + current + ";"); break;
            case "Single": case "SingleOrDefault": body.AppendLine($"if (__found) throw new global::System.InvalidOperationException(\"{(predCount == 1 ? "Sequence contains more than one matching element" : "Sequence contains more than one element")}\"); __found = true; __result = {current};"); break;
            case "Contains": body.AppendLine(last.Args.Count == 2 ? $"if (__containsComparer.Equals({current}, __arg{ix}_0)) return true;" : $"if (global::System.Collections.Generic.EqualityComparer<{elementType}>.Default.Equals({current}, __arg{ix}_0)) return true;"); break;
            case "ToArray" when orderedExact: body.AppendLine($"__result[__bi] = {current};"); break;
            case "ToArray": case "ToList": if (!takeLastTail && !chunkTail && !distinctList && !(terminal == "ToList" && unionToList)) body.AppendLine($"__result.Add({current});"); break;
            case "MinBy":
            case "MaxBy":
                {
                    // MinBy/MaxBy (Min.cs, Max.cs): a key type that admits null skips null keys (all keys null: the first element), the others compare every key with the comparer (the default one when none is given).
                    var keyType = last.Method.TypeArguments[1];
                    var admitsNull = !keyType.IsValueType || keyType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T };
                    var better = $"__cmp.Compare(__key, __bestKey) {(terminal == "MinBy" ? "<" : ">")} 0";
                    body.AppendLine(admitsNull
                        ? $"{{ var __key = __arg{ix}_0({current}); if (!__found) {{ __found = true; __result = {current}; __bestKey = __key; }} else if (__bestKey is null) {{ if (__key is not null) {{ __bestKey = __key; __result = {current}; }} }} else if (__key is not null && {better}) {{ __bestKey = __key; __result = {current}; }} }}"
                        : $"{{ var __key = __arg{ix}_0({current}); if (!__found) {{ __found = true; __result = {current}; __bestKey = __key; }} else if ({better}) {{ __bestKey = __key; __result = {current}; }} }}");
                }
                break;
            case "ToHashSet": body.AppendLine($"__result.Add({current});"); break;
            case "SequenceEqual":
                body.AppendLine(model.GetTypeInfo(last.Args[0].Expression).Type is IArrayTypeSymbol
                    ? $"if (__seqj >= __seq2.Length || !__seqComparer.Equals({current}, __seq2[__seqj++])) return false;"
                    : $"if (!(__seq2e.MoveNext() && __seqComparer.Equals({current}, __seq2e.Current))) return false;");
                break;
            case "ToLookup": body.AppendLine($"__result.GetGrouping(__arg{ix}_0({current}), true)!.Add({(dictionaryElement ? $"__arg{ix}_1({current})" : current)});"); break;
            case "ElementAt" or "ElementAtOrDefault" when pickForward: { var (applied, picked) = ApplySelects(current); body.AppendLine($"if (__elementIndex-- == 0) {{ {applied}return {picked}; }}"); break; }
            case "ElementAt": case "ElementAtOrDefault": body.AppendLine(indexChain ? $"if (__fromEnd) {{ if (__lastQueue.Count == __elementIndex) __lastQueue.Dequeue(); __lastQueue.Enqueue({current}); }} else if (__elementIndex-- == 0) return {current};" : $"if (__elementIndex-- == 0) return {current};"); break;
        }
        body.AppendLine("__next:;");
        // A Take behind a join ends the query as soon as its last element went through, even in the middle of the matches of one outer element: the check is inside the match loops and leaves them all.
        // A Take ends the query once its last element went through everything after it: the check is at the end of the body of the loop it is in (after the closer of the loop opened behind it), and leaves every loop.
        if (joinClose.Length != 0 || loopCloses.Count != 0) foreach (var (j, level) in takeLevels) if (level == loopCloses.Count && j > joinAt) body.AppendLine($"if (__remaining{j} <= 0) goto __done;");
        // The second join closes inside the match loop of the first; the stages between them jump to the end of that loop body.
        for (var level = loopCloses.Count - 1; level >= 0; level--)
        {
            body.AppendLine(loopCloses[level]);
            if (operations.ToString().Contains($"goto __nextO{level};", StringComparison.Ordinal)) body.AppendLine($"__nextO{level}:;");
            foreach (var (j, takeLevel) in takeLevels) if (takeLevel == level) body.AppendLine($"if (__remaining{j} <= 0) goto __done;");
        }
        if (joinConcat) concatTail = body.ToString(concatTailStart, body.Length - concatTailStart);
        if (joinClose.Length != 0) body.AppendLine(joinClose);
        if (joinAt > 0 && !joinGroup && joinKind != "RightJoin")
        {
            body.Append(PrefixEnd("__join_next"));
            // A Take in front of the join ends the driving sequence once its last element went through all its matches.
            for (var j = 0; j < joinAt; j++) if (steps[j].Method.Name == "Take") body.AppendLine($"if (__remaining{j} <= 0) break;");
        }
        for (var j = bufferCount == 0 ? runLength : bufferStart + bufferCount; j < steps.Count - 1; j++) if (steps[j].Method.Name == "Take" && joinClose.Length == 0 && loopCloses.Count == 0 && !(joinGroup && j < groupAt) && !(midRun && j < midRunStart)) body.AppendLine($"if (__remaining{j} <= 0) break;");
        body.AppendLine(loopClose);
        if (join2Used) body.AppendLine("__join_end:;");
        if (joinConcat)
            body.AppendLine($"foreach (var __concat in __arg{concatAt}_0) {{ {TypeName(steps[concatAt].Input)} {concatCurrent} = __concat;\n{concatTail.Replace("__next", "__cnext")}}}");
        if (midRun) body.AppendLine("__end:;\n} finally { " + (steps[midRunStart].Method.Name == "Zip" ? (IsTripleZip(steps[midRunStart]) ? "if (__en3 != null) __en3.Dispose(); " : "") + "if (__en2 != null) __en2.Dispose(); " : "") + "if (__en != null) __en.Dispose(); " + (steps[midRunStart].Method.Name is "Concat" or "Union" or "UnionBy" ? "if (__en2 != null) __en2.Dispose(); " : "") + "}");
        if (concat) body.AppendLine("}");
        if (sortedBuffer)
        {
            // The keys are returned and nulled right after the sort on the normal path, so this finally only still holds them when the query was abandoned while they were being filled
            // (a throwing key selector): they are cleared then, because they hold values of the caller's elements that no later renter of the pool may see.
            var returns = string.Concat(Enumerable.Range(0, bufferCount).Select(j => $"if (__keys{j} != null) global::System.Buffers.ArrayPool<{KeysType(j)}>.Shared.Return(__keys{j}, true); "));
            body.AppendLine($"}} finally {{ {returns}if (__indexes != null) global::System.Buffers.ArrayPool<int>.Shared.Return(__indexes); if (__counts != null) global::System.Buffers.ArrayPool<int>.Shared.Return(__counts); if (__sorted != null) global::System.Buffers.ArrayPool<long>.Shared.Return(__sorted, true); }}");
        }
        if (takeCount != 0) body.AppendLine("__done:;");
        body.Append(tailAppends);
        switch (terminal)
        {
            case "SequenceEqual": body.AppendLine(model.GetTypeInfo(last.Args[0].Expression).Type is IArrayTypeSymbol ? "return __seqj == __seq2.Length;" : "return !__seq2e.MoveNext();"); break;
            case "Any": case "Contains": body.AppendLine("return false;"); break;
            case "ElementAt": body.AppendLine((indexChain ? "if (__fromEnd && __lastQueue.Count == __elementIndex) return __lastQueue.Dequeue(); " : "") + "throw new global::System.ArgumentOutOfRangeException(\"index\");"); break;
            case "ElementAtOrDefault": body.AppendLine((indexChain ? "if (__fromEnd && __lastQueue.Count == __elementIndex) return __lastQueue.Dequeue(); " : "") + "return default!;"); break;
            case "All": body.AppendLine("return true;"); break;
            case "First": body.AppendLine($"throw new global::System.InvalidOperationException(\"{(predCount == 1 ? "Sequence contains no matching element" : "Sequence contains no elements")}\");"); break;
            case "FirstOrDefault": body.AppendLine($"return {defaultValue};"); break;
            case "Last" or "LastOrDefault" when pickForward:
                {
                    var (applied, picked) = ApplySelects("__pick");
                    body.AppendLine($"if (!__found) {(terminal == "Last" ? "throw new global::System.InvalidOperationException(\"Sequence contains no elements\")" : $"return {defaultValue}")}; {applied}return {picked};");
                    break;
                }
            case "LastOrDefault": case "SingleOrDefault": body.AppendLine($"return __found ? __result : {defaultValue};"); break;
            case "Last": body.AppendLine($"if (!__found) throw new global::System.InvalidOperationException(\"{(predCount == 1 ? "Sequence contains no matching element" : "Sequence contains no elements")}\"); return __result;"); break;
            case "Single": body.AppendLine($"if (!__found) throw new global::System.InvalidOperationException(\"{(predCount == 1 ? "Sequence contains no matching element" : "Sequence contains no elements")}\"); return __result;"); break;
            case "ToArray" when distinctList: body.AppendLine($"var __distinct = {NewArray(last.Input, "__set0.Count")}; __set0.CopyTo(__distinct); return __distinct;"); break;
            case "ToArray" when orderedExact: body.AppendLine("return __result;"); break;
            case "ToArray": body.AppendLine(takeLastTail && takeLastTerminal != null ? $"{{ {TakeLastPost($"__queue{takeLastAt}.ToArray()")} }}" : takeLastTail ? $"return __queue{takeLastAt}.ToArray();" : "return __result.ToArray();"); break;
            case "ToList" when unionToList: body.AppendLine($"return new global::System.Collections.Generic.List<{elementType}>(__set);"); break;
            case "ToList" when distinctList: body.AppendLine($"return new global::System.Collections.Generic.List<{elementType}>(__set0);"); break;
            case "ToList" when takeLastTail: body.AppendLine($"return new global::System.Collections.Generic.List<{elementType}>(__queue{takeLastAt});"); break;
            case "MinBy":
            case "MaxBy":
                body.AppendLine(last.Input is ITypeParameterSymbol
                    ? $"if (!__found) {{ if (default({elementType}) is null) return default!; throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); }} return __result;"
                    : last.Input.IsReferenceType || last.Input is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T }
                        ? "if (!__found) return default!; return __result;"
                        : "if (!__found) throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); return __result;");
                break;
            case "Min" or "Max" when genericType != null:
                body.AppendLine(!genericType.IsValueType || genericType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } ? "return __result;" : "if (!__found) throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); return __result;");
                break;
            case "Min": case "Max": body.AppendLine(nullableNumeric ? "if (!__found) return null; return __result;" : "if (!__found) throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); return __result;"); break;
            case "Average":
                var division = numericType!.SpecialType == SpecialType.System_Decimal ? "__result / __count" : "(double)__result / __count";
                if (numericType.SpecialType == SpecialType.System_Single) division = "(float)(" + division + ")";
                body.AppendLine((nullableNumeric ? "if (__count == 0) return null; " : "if (__count == 0) throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); ") + "return " + division + ";"); break;
            case "Sum": body.AppendLine(numericType!.SpecialType == SpecialType.System_Single ? "return (float)__result;" : "return __result;"); break;
            case "Aggregate" when last.Args.Count == 1: body.AppendLine("if (!__found) throw new global::System.InvalidOperationException(\"Sequence contains no elements\"); return __result;"); break;
            case "Aggregate" when last.Args.Count == 3: body.AppendLine($"return __arg{ix}_2(__result);"); break;
            default: body.AppendLine("return __result;"); break;
        }
        var genericParameters = typeParameters.Count + anonymousTypes.Count == 0 ? "" : "<" + string.Join(", ", typeParameters.Keys.Concat(anonymousTypes.Values)) + ">";
        if (releaseGuard >= 0) { body.Insert(releaseGuard, "try {\n"); body.AppendLine("} finally { __result.Dispose(); }"); }
        var genericConstraints = TypeConstraints();
        helper = $"internal static {resultType} Query{id}{genericParameters}({string.Join(", ", parameters)}) {genericConstraints} {{\n{body}\n}}";
        helper = inliner.InsertInto(helper, id);
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Query{id}({string.Join(", ", arguments)})");
        reason = bufferCount == 0 ? "fused streaming loop" : "buffered ordering or reversal followed by a loop";
        return true;
    }
}
