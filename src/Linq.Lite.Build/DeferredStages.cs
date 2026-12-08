using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Lowering of Where/Select chains to ONE state carrier instead of one iterator object per operator
// (spec 15.1: statically known struct enumerator for foreach; 15.2: one compact state carrier for an escaping query).
internal static partial class DeferredPlanner
{
    private sealed record Stage(bool IsSelect, bool Indexed, ExpressionSyntax Lambda);

    private static bool IsNumericOrBool(ITypeSymbol? type) => type?.SpecialType is SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_Byte or SpecialType.System_SByte or
        SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Single or SpecialType.System_Double;

    // A lambda is pure when evaluating it more or fewer times than the BCL would cannot be observed:
    // primitive arithmetic and comparison only, no calls, no property getters, no division by a non-literal, unchecked.
    internal static bool PureLambda(LambdaExpressionSyntax lambda, SemanticModel model)
    {
        if (lambda.ExpressionBody is not { } body || model.Compilation.Options is CSharpCompilationOptions { CheckOverflow: true }) return false;
        foreach (var node in body.DescendantNodesAndSelf())
        {
            switch (node)
            {
                case LiteralExpressionSyntax: case ParenthesizedExpressionSyntax: case ConditionalExpressionSyntax: break;
                case IdentifierNameSyntax identifier:
                    if (model.GetSymbolInfo(identifier).Symbol is not (IParameterSymbol or ILocalSymbol or IFieldSymbol) || !IsNumericOrBool(model.GetTypeInfo(identifier).Type)) return false;
                    break;
                case BinaryExpressionSyntax binary:
                    if (!(binary.Kind() is SyntaxKind.AddExpression or SyntaxKind.SubtractExpression or SyntaxKind.MultiplyExpression or SyntaxKind.LessThanExpression or SyntaxKind.GreaterThanExpression or
                        SyntaxKind.LessThanOrEqualExpression or SyntaxKind.GreaterThanOrEqualExpression or SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression or SyntaxKind.LogicalAndExpression or
                        SyntaxKind.LogicalOrExpression or SyntaxKind.BitwiseAndExpression or SyntaxKind.BitwiseOrExpression or SyntaxKind.ExclusiveOrExpression) &&
                        !(binary.Kind() is SyntaxKind.DivideExpression or SyntaxKind.ModuloExpression && binary.Right is LiteralExpressionSyntax { Token.Value: int and > 0 })) return false;
                    if (model.GetSymbolInfo(binary).Symbol is not IMethodSymbol { MethodKind: MethodKind.BuiltinOperator } || !IsNumericOrBool(model.GetTypeInfo(binary.Left).Type) || !IsNumericOrBool(model.GetTypeInfo(binary.Right).Type)) return false;
                    break;
                case PrefixUnaryExpressionSyntax unary:
                    if (!(unary.Kind() is SyntaxKind.UnaryMinusExpression or SyntaxKind.UnaryPlusExpression or SyntaxKind.LogicalNotExpression or SyntaxKind.BitwiseNotExpression) || model.GetSymbolInfo(unary).Symbol is not IMethodSymbol { MethodKind: MethodKind.BuiltinOperator }) return false;
                    break;
                default: return false;
            }
        }
        return true;
    }

    private static List<Stage>? Stages(IReadOnlyList<(IMethodSymbol Method, InvocationExpressionSyntax Call, ExpressionSyntax Source, SeparatedSyntaxList<ArgumentSyntax> Args)> calls, SemanticModel model, bool requirePure, out List<ITypeSymbol> types)
    {
        types = new List<ITypeSymbol>();
        var stages = new List<Stage>();
        foreach (var (method, _, _, args) in calls)
        {
            if (method.Name is not ("Where" or "Select") || args.Count != 1 || args[0].NameColon != null || args[0].RefKindKeyword.RawKind != 0 || args[0].Expression is not LambdaExpressionSyntax lambda) return null;
            if (method.TypeArguments.Length != (method.Name == "Where" ? 1 : 2) || method.TypeArguments.Any(t => t.IsRefLikeType || t.TypeKind is TypeKind.Error or TypeKind.Dynamic)) return null;
            var parameters = method.ReducedFrom != null ? method.Parameters : method.Parameters.RemoveAt(0);
            if (parameters.Length != 1 || parameters[0].Type is not INamedTypeSymbol { DelegateInvokeMethod: { } invoke }) return null;
            var indexed = invoke.Parameters.Length == 2;
            if (invoke.Parameters.Length is not (1 or 2) || indexed && invoke.Parameters[1].Type.SpecialType != SpecialType.System_Int32) return null;
            if (lambda.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(n => QueryPlanner.IsLinq(model.GetSymbolInfo(n).Symbol))) return null;
            if (requirePure && !PureLambda(lambda, model)) return null;
            if (types.Count == 0) types.Add(method.TypeArguments[0]);
            if (method.Name == "Select") types.Add(method.TypeArguments[1]);
            stages.Add(new Stage(method.Name == "Select", indexed, lambda));
        }
        return stages;
    }

    private static string Delegate(Stage stage, string input, string output) =>
        stage.IsSelect ? (stage.Indexed ? $"global::System.Func<{input},int,{output}>" : $"global::System.Func<{input},{output}>")
                       : (stage.Indexed ? $"global::System.Func<{input},int,bool>" : $"global::System.Func<{input},bool>");

    // foreach over a Where/Select chain on a one-dimensional array: a struct enumerator, no heap allocation, delegates called directly.
    private static bool TryFused(IReadOnlyList<(IMethodSymbol Method, InvocationExpressionSyntax Call, ExpressionSyntax Source, SeparatedSyntaxList<ArgumentSyntax> Args)> calls, ExpressionSyntax cursor, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper)
    {
        replacement = null; helper = null;
        if (model.GetTypeInfo(cursor).Type is not IArrayTypeSymbol { Rank: 1 }) return false;
        var stages = Stages(calls, model, requirePure: false, out var types);
        if (stages == null || stages.Count == 0) return false;
        var tp = string.Join(",", Enumerable.Range(0, types.Count).Select(k => "T" + k));
        var last = "T" + (types.Count - 1);
        var fields = new StringBuilder(); var ctorParams = new List<string>(); var ctorAssign = new StringBuilder(); var validate = new StringBuilder(); var loop = new StringBuilder();
        var typeIndex = 0; var current = "v0";
        for (var k = 0; k < stages.Count; k++)
        {
            var stage = stages[k];
            var input = "T" + typeIndex; var output = stage.IsSelect ? "T" + (typeIndex + 1) : input;
            var delegateType = Delegate(stage, input, output);
            fields.Append($"private readonly {delegateType} f{k}; ");
            ctorParams.Add($"{delegateType} f{k}");
            ctorAssign.Append($"this.f{k} = f{k}; ");
            validate.Append($"global::System.ArgumentNullException.ThrowIfNull(f{k}, \"{(stage.IsSelect ? "selector" : "predicate")}\"); ");
            var index = "";
            if (stage.Indexed) { fields.Append($"private int x{k}; "); ctorAssign.Append($"x{k} = -1; "); loop.Append($"checked {{ x{k}++; }} "); index = $", x{k}"; }
            if (stage.IsSelect) { loop.Append($"var v{typeIndex + 1} = f{k}({current}{index}); "); typeIndex++; current = "v" + typeIndex; }
            else loop.Append($"if (!f{k}({current}{index})) continue; ");
        }
        var name = $"Fused{id}";
        var args = string.Join(", ", Enumerable.Range(0, stages.Count).Select(k => $"f{k}"));
        helper = $"internal struct {name}<{tp}> {{ private readonly T0[] s; private int i; {fields}private {last} cur; internal {name}(T0[] s, {string.Join(", ", ctorParams)}) {{ this.s = s; i = -1; cur = default!; {ctorAssign}}} " +
                 $"public {name}<{tp}> GetEnumerator() => this; public {last} Current => cur; public bool MoveNext() {{ while (++i < s.Length) {{ var v0 = s[i]; {loop}cur = {current}; return true; }} return false; }} }}\n" +
                 $"internal static {name}<{tp}> Fuse{id}<{tp}>(T0[] s, {string.Join(", ", ctorParams)}) {{ global::System.ArgumentNullException.ThrowIfNull(s, \"source\"); {validate}return new {name}<{tp}>(s, {args}); }}";
        replacement = SyntaxFactory.ParseExpression($"global::LinqLiteGenerated.Fuse{id}({QueryPlanner.SourceText(cursor)}, {string.Join(", ", stages.Select(s => s.Lambda.ToString()))})");
        return true;
    }

    // A deferred Where/Select chain that leaves the method: one carrier object that is its own first enumerator (as the BCL iterators are),
    // fresh carrier per further or concurrent enumeration. Only for lambdas proven pure, because callers may apply BCL partition
    // optimizations (Skip, ElementAt, Count) to the original iterators that skip selector calls; with pure lambdas that is unobservable.
    private static bool TryEscaping(InvocationExpressionSyntax root, IReadOnlyList<(IMethodSymbol Method, InvocationExpressionSyntax Call, ExpressionSyntax Source, SeparatedSyntaxList<ArgumentSyntax> Args)> calls, ExpressionSyntax cursor, SemanticModel model, int id, out ExpressionSyntax? replacement, out string? helper, out string reason)
    {
        replacement = null; helper = null; reason = "escaping deferred sequence may expose LINQ terminal optimizations";
        if (root.Parent is not (ArrowExpressionClauseSyntax or ReturnStatementSyntax)) return false;
        if (model.GetTypeInfo(root).ConvertedType is not INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T } || model.GetTypeInfo(root).Type is not INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T }) return false;
        var stages = Stages(calls, model, requirePure: true, out var types);
        if (stages == null || stages.Count == 0) { reason = "escaping deferred chain with lambdas not proven pure keeps the original iterators"; return false; }
        if (types.Any(t => t.IsAnonymousType || !(t is not INamedTypeSymbol n || n.TypeArguments.All(a => !a.IsAnonymousType)))) return false;
        string Type(ITypeSymbol t) => t.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var sourceType = model.GetTypeInfo(cursor).Type;
        if (sourceType == null || sourceType.IsRefLikeType || sourceType.TypeKind is TypeKind.Error or TypeKind.Dynamic) return false;
        var array = sourceType is IArrayTypeSymbol { Rank: 1 } a && SymbolEqualityComparer.Default.Equals(a.ElementType, types[0]);
        var tp = string.Join(",", Enumerable.Range(0, types.Count).Select(k => "T" + k));
        var last = "T" + (types.Count - 1);
        var fields = new StringBuilder(); var ctorParams = new List<string>(); var ctorAssign = new StringBuilder(); var validate = new StringBuilder(); var loop = new StringBuilder(); var copyArgs = new List<string>();
        var typeIndex = 0; var current = "v0";
        for (var k = 0; k < stages.Count; k++)
        {
            var stage = stages[k];
            var input = "T" + typeIndex; var output = stage.IsSelect ? "T" + (typeIndex + 1) : input;
            var delegateType = Delegate(stage, input, output);
            fields.Append($"private readonly {delegateType} f{k}; ");
            ctorParams.Add($"{delegateType} f{k}"); copyArgs.Add($"f{k}");
            ctorAssign.Append($"this.f{k} = f{k}; ");
            validate.Append($"global::System.ArgumentNullException.ThrowIfNull(f{k}, \"{(stage.IsSelect ? "selector" : "predicate")}\"); ");
            var index = "";
            if (stage.Indexed) { fields.Append($"private int x{k}; "); ctorAssign.Append($"x{k} = -1; "); loop.Append($"checked {{ x{k}++; }} "); index = $", x{k}"; }
            if (stage.IsSelect) { loop.Append($"var v{typeIndex + 1} = f{k}({current}{index}); "); typeIndex++; current = "v" + typeIndex; }
            else loop.Append($"if (!f{k}({current}{index})) continue; ");
        }
        var name = $"Escape{id}";
        var self = $"{name}<{tp}>";
        var body = array
            ? $"if (state != 2) {{ if (state != 1) return false; i = -1; state = 2; }} while (++i < s.Length) {{ var v0 = s[i]; {loop}cur = {current}; return true; }} state = -1; return false;"
            : $"if (state != 2) {{ if (state != 1) return false; e = s.GetEnumerator(); state = 2; }} try {{ while (e!.MoveNext()) {{ var v0 = e.Current; {loop}cur = {current}; return true; }} }} catch {{ Dispose(); throw; }} Dispose(); return false;";
        var sourceField = array ? "T0[]" : "global::System.Collections.Generic.IEnumerable<T0>";
        var cursorField = array ? "private int i; " : "private global::System.Collections.Generic.IEnumerator<T0> e; ";
        helper = $"internal sealed class {self} : global::System.Collections.Generic.IEnumerable<{last}>, global::System.Collections.Generic.IEnumerator<{last}> {{ private readonly {sourceField} s; {fields}{cursorField}private {last} cur; private int state; private readonly int threadId; " +
                 $"internal {name}({sourceField} s, {string.Join(", ", ctorParams)}) {{ global::System.ArgumentNullException.ThrowIfNull(s, \"source\"); {validate}this.s = s; {ctorAssign}cur = default!; threadId = global::System.Environment.CurrentManagedThreadId; }} " +
                 $"public global::System.Collections.Generic.IEnumerator<{last}> GetEnumerator() {{ if (state == 0 && threadId == global::System.Environment.CurrentManagedThreadId) {{ state = 1; return this; }} var copy = new {self}(s, {string.Join(", ", copyArgs)}); copy.state = 1; return copy; }} " +
                 $"global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); public {last} Current => cur; object global::System.Collections.IEnumerator.Current => cur; " +
                 $"public bool MoveNext() {{ {body} }} public void Reset() => throw new global::System.NotSupportedException(); public void Dispose() {{ {(array ? "" : "if (e != null) { e.Dispose(); e = null; } ")}state = -1; }} }}";
        replacement = SyntaxFactory.ParseExpression($"new global::LinqLiteGenerated.{name}<{string.Join(", ", types.Select(Type))}>({QueryPlanner.SourceText(cursor)}, {string.Join(", ", stages.Select(s => s.Lambda.ToString()))})");
        reason = "escaping deferred chain: one compact state carrier (NecessaryState); BCL iterator type identity is not preserved, lambdas proven pure";
        return true;
    }
}
