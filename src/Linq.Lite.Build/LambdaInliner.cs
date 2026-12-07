using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Inlining of the lambda arguments of a compiled query (LINQ-97, batch 24). The planner used to hand every lambda to its generated helper as a Func<> and invoke it once per element; here the body of
// a lambda that can be moved exactly becomes a local function of the helper (`__arg0_0(item)` keeps its spelling, so no emitter changes) and the helper takes the values of the variables the lambda
// reads from its enclosing method as arguments. A lambda that cannot be moved exactly keeps the delegate.
//
// Exactness rules (each one is a reason to keep the delegate):
//  - The body is built only from a closed list of syntax: literals, operators, casts, conditionals, member reads, calls of accessible static methods and of instance methods, array and indexer reads,
//    `new` of an accessible type, null tests, and in a block: locals declared in the lambda, assignments to them, if, return, throw. Nothing that resolves names through the enclosing type or the file
//    (`this`, implicit instance members, extension methods, local functions, nested lambdas, LINQ, generic methods with explicit type arguments, interpolation, switch, loops, await, yield).
//  - Every name is bound by the compiler's own symbol and written back fully qualified (`global::System.Math.Abs`), so a helper in another class binds to the same symbol; a symbol the helper class
//    cannot access (private members, private types) keeps the delegate.
//  - A variable of the enclosing method that the lambda reads is passed by value at the call of the helper, which is where the BCL starts the query. The BCL reads it at each invocation, so the values
//    must be equal at every invocation: while the query runs only the lambdas (and what they call) execute, so the variable must never be written by any lambda or local function of the enclosing
//    member (an assignment, increment, ref/out/address-of argument, deconstruction), and its type must be one whose value cannot change through a member call (a primitive, an enum, a string, a
//    readonly struct, a reference type: the reference is copied, the object is shared). Writes in the straight-line code of the method cannot happen while the query runs.
//  - The call order, the call count and the exceptions are those of the lambda: the local function is called exactly where the delegate was invoked.
internal sealed class LambdaInliner
{
    private readonly SemanticModel model;
    private readonly Func<ITypeSymbol, string> typeName;
    private readonly Dictionary<ISymbol, string> captured = new(SymbolEqualityComparer.Default);
    private readonly List<(string Parameter, string Argument)> capturedParameters = new();
    private readonly List<(string Name, string Text)> localFunctions = new();

    internal LambdaInliner(SemanticModel model, Func<ITypeSymbol, string> typeName) { this.model = model; this.typeName = typeName; }

    // The parameters and arguments the helper and its call gain for the captured variables, in first-use order.
    internal IReadOnlyList<(string Parameter, string Argument)> CapturedParameters => capturedParameters;

    // The local functions the finished body actually calls (an emitter that does not use an argument leaves it unused, and an unused local function is a warning in the project).
    internal string LocalFunctionsFor(string body) => string.Concat(localFunctions.Where(f => body.Contains(f.Name + "(", StringComparison.Ordinal)).Select(f => f.Text + "\n"));

    // Puts the local functions at the start of the body of a finished helper method `... Query<id>(<parameters>) <constraints> { <body> }`.
    internal string InsertInto(string helper, int id)
    {
        if (localFunctions.Count == 0) return helper;
        var start = helper.IndexOf($" Query{id}", StringComparison.Ordinal);
        var open = start < 0 ? -1 : helper.IndexOf('(', start);
        if (open < 0) return helper;
        var depth = 0; var close = -1;
        for (var i = open; i < helper.Length && close < 0; i++) { if (helper[i] == '(') depth++; else if (helper[i] == ')' && --depth == 0) close = i; }
        var brace = close < 0 ? -1 : helper.IndexOf('{', close);
        if (brace < 0) return helper;
        return helper[..(brace + 1)] + "\n" + LocalFunctionsFor(helper[(brace + 1)..]) + helper[(brace + 1)..];
    }

    private static readonly HashSet<SyntaxKind> Allowed =
    [
        SyntaxKind.NumericLiteralExpression, SyntaxKind.StringLiteralExpression, SyntaxKind.CharacterLiteralExpression, SyntaxKind.TrueLiteralExpression, SyntaxKind.FalseLiteralExpression, SyntaxKind.NullLiteralExpression,
        SyntaxKind.IdentifierName, SyntaxKind.PredefinedType, SyntaxKind.NullableType, SyntaxKind.QualifiedName, SyntaxKind.GenericName, SyntaxKind.ParenthesizedExpression,
        SyntaxKind.UnaryPlusExpression, SyntaxKind.UnaryMinusExpression, SyntaxKind.LogicalNotExpression, SyntaxKind.BitwiseNotExpression,
        SyntaxKind.PreIncrementExpression, SyntaxKind.PreDecrementExpression, SyntaxKind.PostIncrementExpression, SyntaxKind.PostDecrementExpression,
        SyntaxKind.AddExpression, SyntaxKind.SubtractExpression, SyntaxKind.MultiplyExpression, SyntaxKind.DivideExpression, SyntaxKind.ModuloExpression, SyntaxKind.LeftShiftExpression, SyntaxKind.RightShiftExpression,
        SyntaxKind.UnsignedRightShiftExpression, SyntaxKind.LogicalOrExpression, SyntaxKind.LogicalAndExpression, SyntaxKind.BitwiseOrExpression, SyntaxKind.BitwiseAndExpression, SyntaxKind.ExclusiveOrExpression,
        SyntaxKind.EqualsExpression, SyntaxKind.NotEqualsExpression, SyntaxKind.LessThanExpression, SyntaxKind.LessThanOrEqualExpression, SyntaxKind.GreaterThanExpression, SyntaxKind.GreaterThanOrEqualExpression,
        SyntaxKind.CoalesceExpression, SyntaxKind.ConditionalExpression, SyntaxKind.CastExpression, SyntaxKind.SimpleMemberAccessExpression, SyntaxKind.InvocationExpression, SyntaxKind.ArgumentList, SyntaxKind.Argument,
        SyntaxKind.ElementAccessExpression, SyntaxKind.BracketedArgumentList, SyntaxKind.ObjectCreationExpression, SyntaxKind.ThrowExpression, SyntaxKind.SuppressNullableWarningExpression,
        SyntaxKind.IsPatternExpression, SyntaxKind.ConstantPattern, SyntaxKind.NotPattern,
        SyntaxKind.SimpleAssignmentExpression, SyntaxKind.AddAssignmentExpression, SyntaxKind.SubtractAssignmentExpression, SyntaxKind.MultiplyAssignmentExpression, SyntaxKind.DivideAssignmentExpression,
        SyntaxKind.ModuloAssignmentExpression, SyntaxKind.AndAssignmentExpression, SyntaxKind.OrAssignmentExpression, SyntaxKind.ExclusiveOrAssignmentExpression,
        SyntaxKind.Block, SyntaxKind.LocalDeclarationStatement, SyntaxKind.VariableDeclaration, SyntaxKind.VariableDeclarator, SyntaxKind.EqualsValueClause, SyntaxKind.ExpressionStatement,
        SyntaxKind.IfStatement, SyntaxKind.ElseClause, SyntaxKind.ReturnStatement, SyntaxKind.ThrowStatement,
    ];

    // Returns the text of the local function, or null when the lambda must stay a delegate (nothing is recorded then).
    internal string? TryInline(LambdaExpressionSyntax lambda, IMethodSymbol invoke, string name)
    {
        if (lambda is not (SimpleLambdaExpressionSyntax or ParenthesizedLambdaExpressionSyntax) || lambda.AsyncKeyword.RawKind != 0) return null;
        var parameters = lambda switch { SimpleLambdaExpressionSyntax simple => [simple.Parameter], ParenthesizedLambdaExpressionSyntax parenthesized => parenthesized.ParameterList.Parameters.ToArray(), _ => [] };
        if (parameters.Length != invoke.Parameters.Length || invoke.ReturnsVoid || invoke.ReturnsByRef) return null;
        if (parameters.Any(p => p.Modifiers.Count != 0 || p.Default != null || p.Identifier.ValueText == "_" || p.Identifier.ValueText.StartsWith("__", StringComparison.Ordinal))) return null;
        if (invoke.Parameters.Any(p => p.RefKind != RefKind.None || Exotic(p.Type)) || Exotic(invoke.ReturnType)) return null;
        if (lambda.Body is not (ExpressionSyntax or BlockSyntax)) return null;
        var scope = lambda.Ancestors().FirstOrDefault(n => n is MemberDeclarationSyntax and not GlobalStatementSyntax) ?? lambda.SyntaxTree.GetRoot();
        if (lambda.Body.DescendantTrivia().Any(t => t.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia || t.IsDirective)) return null;
        var pending = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
        var qualifier = new Qualifier(this, lambda, scope, pending);
        var body = qualifier.Visit(lambda.Body);
        if (qualifier.Failed || body == null) return null;
        var signature = string.Join(", ", parameters.Select((p, i) => typeName(invoke.Parameters[i].Type) + " " + p.Identifier.ValueText));
        var attribute = "[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] ";
        var text = body is BlockSyntax block
            ? $"{attribute}{typeName(invoke.ReturnType)} {name}({signature}) {block.ToFullString().Trim()}"
            : $"{attribute}{typeName(invoke.ReturnType)} {name}({signature}) => {body.ToFullString().Trim()};";
        foreach (var (symbol, parameter) in pending)
        {
            captured[symbol] = parameter;
            capturedParameters.Add((typeName(CapturedType(symbol)) + " " + parameter, (SyntaxFacts.GetKeywordKind(symbol.Name) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(symbol.Name) != SyntaxKind.None ? "@" : "") + symbol.Name));
        }
        localFunctions.Add((name, text));
        return text;
    }

    private static ITypeSymbol CapturedType(ISymbol symbol) => symbol is ILocalSymbol local ? local.Type : ((IParameterSymbol)symbol).Type;

    // A type the helper cannot spell the same way (a type parameter of the enclosing method, an anonymous type) keeps the delegate.
    private static bool Exotic(ITypeSymbol type) => type switch
    {
        ITypeParameterSymbol => true,
        IArrayTypeSymbol array => Exotic(array.ElementType),
        INamedTypeSymbol named => named.IsAnonymousType || named.TypeArguments.Any(Exotic) || named.ContainingType != null && Exotic(named.ContainingType),
        _ => type.TypeKind is TypeKind.Dynamic or TypeKind.Error or TypeKind.Pointer or TypeKind.FunctionPointer,
    };

    // The value of the variable cannot change through a member call or a copy: a primitive, an enum, a string, a nullable of those, a readonly struct, or a reference (the object is shared, the reference copied).
    private static bool CopyIsExact(ITypeSymbol type)
    {
        if (Exotic(type)) return false;
        if (type.IsReferenceType) return true;
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable) return CopyIsExact(nullable.TypeArguments[0]);
        if (type.TypeKind == TypeKind.Enum) return true;
        if (type.SpecialType is SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Int32
            or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal or SpecialType.System_DateTime) return true;
        return type is INamedTypeSymbol { IsReadOnly: true, IsRefLikeType: false };
    }

    private bool Accessible(ISymbol symbol) => model.Compilation.IsSymbolAccessibleWithin(symbol, model.Compilation.Assembly);

    // True when any lambda, anonymous method or local function of the enclosing member writes the variable (or passes it by reference, or takes its address).
    private bool WrittenByNestedFunction(ISymbol symbol, SyntaxNode scope)
    {
        foreach (var id in scope.DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            if (id.Identifier.ValueText != symbol.Name) continue;
            if (!id.Ancestors().TakeWhile(a => a != scope).Any(a => a is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)) continue;
            if (!SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(id).Symbol, symbol)) continue;
            if (IsWriteContext(id)) return true;
        }
        return false;
    }

    private static bool IsWriteContext(SyntaxNode node)
    {
        for (var current = node; current.Parent != null; current = current.Parent)
        {
            var parent = current.Parent;
            if (parent is AssignmentExpressionSyntax assignment && assignment.Left == current) return true;
            if (parent is PrefixUnaryExpressionSyntax prefix && prefix.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression or SyntaxKind.AddressOfExpression) return true;
            if (parent is PostfixUnaryExpressionSyntax postfix && postfix.Kind() is SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression) return true;
            if (parent is ArgumentSyntax argument && argument.RefKindKeyword.Kind() is SyntaxKind.RefKeyword or SyntaxKind.OutKeyword) return true;
            if (parent is RefExpressionSyntax || parent is DeclarationExpressionSyntax) return true;
            if (parent is ArgumentSyntax or TupleExpressionSyntax or ParenthesizedExpressionSyntax) continue;
            break;
        }
        return false;
    }

    private sealed class Qualifier(LambdaInliner owner, LambdaExpressionSyntax lambda, SyntaxNode scope, Dictionary<ISymbol, string> pending) : CSharpSyntaxRewriter
    {
        internal bool Failed { get; private set; }
        private SemanticModel Model => owner.model;

        private SyntaxNode Fail(SyntaxNode node) { Failed = true; return node; }

        public override SyntaxNode? Visit(SyntaxNode? node)
        {
            if (node == null || Failed) return node;
            if (!Allowed.Contains(node.Kind())) return Fail(node);
            return base.Visit(node);
        }

        private bool Inside(ISymbol symbol) => symbol.DeclaringSyntaxReferences.Any(r => r.SyntaxTree == lambda.SyntaxTree && lambda.Span.Contains(r.Span));

        private TypeSyntax? Qualified(ITypeSymbol type)
        {
            if (Exotic(type) || !owner.Accessible(type)) return null;
            return SyntaxFactory.ParseTypeName(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
        }

        private ExpressionSyntax? QualifiedMember(ISymbol symbol, SyntaxNode original)
        {
            if (symbol.ContainingType == null || Exotic(symbol.ContainingType) || !owner.Accessible(symbol) || !owner.Accessible(symbol.ContainingType)) return null;
            var container = symbol.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            return SyntaxFactory.ParseExpression(container + "." + symbol.Name).WithTriviaFrom(original);
        }

        public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
        {
            if (node.IsVar) return node;
            var symbol = Model.GetSymbolInfo(node).Symbol;
            switch (symbol)
            {
                case null: return Fail(node);
                case ILocalSymbol local when Inside(local): return node;
                case IParameterSymbol parameter when Inside(parameter): return node;
                case ILocalSymbol { IsConst: true } constant:
                    if (constant.ConstantValue is not { } value || constant.Type.TypeKind == TypeKind.Enum || constant.Type.SpecialType == SpecialType.None) return Fail(node);
                    var literal = SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false);
                    return literal == null ? Fail(node) : SyntaxFactory.ParseExpression(literal).WithTriviaFrom(node);
                case ILocalSymbol or IParameterSymbol:
                    {
                        var type = CapturedType(symbol);
                        if (symbol is ILocalSymbol { RefKind: not RefKind.None } or IParameterSymbol { RefKind: not RefKind.None } || !CopyIsExact(type) || owner.WrittenByNestedFunction(symbol, scope)) return Fail(node);
                        if (!pending.TryGetValue(symbol, out var parameterName) && !owner.captured.TryGetValue(symbol, out parameterName))
                        {
                            parameterName = "__c" + (owner.captured.Count + pending.Count);
                            pending[symbol] = parameterName;
                        }
                        return SyntaxFactory.IdentifierName(parameterName).WithTriviaFrom(node);
                    }
                case INamedTypeSymbol type:
                    return Qualified(type)?.WithTriviaFrom(node) ?? Fail(node);
                case INamespaceSymbol ns:
                    return SyntaxFactory.ParseName("global::" + ns.ToDisplayString()).WithTriviaFrom(node);
                case IFieldSymbol { IsStatic: true } or IPropertySymbol { IsStatic: true } or IFieldSymbol { IsConst: true }:
                    return QualifiedMember(symbol, node) ?? Fail(node);
                case IMethodSymbol { IsStatic: true, MethodKind: MethodKind.Ordinary } method when !IsFrameworkLinq(method):
                    return QualifiedMember(method, node) ?? Fail(node);
                default: return Fail(node);
            }
        }

        private static bool IsFrameworkLinq(IMethodSymbol method) => QueryPlanner.IsFrameworkLinq(method);

        public override SyntaxNode? VisitGenericName(GenericNameSyntax node)
        {
            // A generic type written in the lambda is replaced whole by its qualified form; explicit type arguments of a method are not supported.
            return Model.GetSymbolInfo(node).Symbol is ITypeSymbol type ? Qualified(type)?.WithTriviaFrom(node) ?? Fail(node) : Fail(node);
        }

        public override SyntaxNode? VisitQualifiedName(QualifiedNameSyntax node)
        {
            var symbol = Model.GetSymbolInfo(node).Symbol;
            if (symbol is ITypeSymbol type) return Qualified(type)?.WithTriviaFrom(node) ?? Fail(node);
            return Fail(node);
        }

        public override SyntaxNode? VisitMemberAccessExpression(MemberAccessExpressionSyntax node)
        {
            if (node.Name is GenericNameSyntax) return Fail(node);
            var symbol = Model.GetSymbolInfo(node).Symbol;
            if (symbol is ITypeSymbol type) return Qualified(type)?.WithTriviaFrom(node) ?? Fail(node);
            if (symbol is null) return Fail(node);
            if (symbol is IMethodSymbol method)
            {
                if (QueryPlanner.IsFrameworkLinq(method) || method.IsExtensionMethod && method.ReducedFrom != null || method.MethodKind is MethodKind.LocalFunction or MethodKind.AnonymousFunction) return Fail(node);
            }
            else if (symbol is not (IFieldSymbol or IPropertySymbol or INamespaceSymbol)) return Fail(node);
            if (symbol is not INamespaceSymbol && !owner.Accessible(symbol)) return Fail(node);
            var expression = (ExpressionSyntax?)Visit(node.Expression);
            if (Failed || expression == null) return node;
            return node.WithExpression(expression);
        }

        public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
        {
            if (Model.GetSymbolInfo(node).Symbol is not IMethodSymbol method) return Fail(node);
            if (QueryPlanner.IsFrameworkLinq(method) || method.IsExtensionMethod && method.ReducedFrom != null || method.MethodKind is MethodKind.LocalFunction or MethodKind.AnonymousFunction or MethodKind.FunctionPointerSignature) return Fail(node);
            if (!owner.Accessible(method) && method.MethodKind != MethodKind.DelegateInvoke) return Fail(node);
            return base.VisitInvocationExpression(node);
        }

        public override SyntaxNode? VisitArgument(ArgumentSyntax node)
        {
            if (node.NameColon != null || node.RefKindKeyword.RawKind != 0) return Fail(node);
            return base.VisitArgument(node);
        }

        public override SyntaxNode? VisitObjectCreationExpression(ObjectCreationExpressionSyntax node)
        {
            if (node.Initializer != null || Model.GetSymbolInfo(node).Symbol is not IMethodSymbol constructor || !owner.Accessible(constructor)) return Fail(node);
            return base.VisitObjectCreationExpression(node);
        }

        public override SyntaxNode? VisitConstantPattern(ConstantPatternSyntax node) =>
            node.Expression is LiteralExpressionSyntax ? base.VisitConstantPattern(node) : Fail(node);

        public override SyntaxNode? VisitLocalDeclarationStatement(LocalDeclarationStatementSyntax node) =>
            node.Modifiers.Count != 0 || node.AwaitKeyword.RawKind != 0 ? Fail(node) : base.VisitLocalDeclarationStatement(node);

        // Assignments, increments and decrements only to what the lambda itself declares (its parameters and locals).
        private bool LocalTarget(ExpressionSyntax target) => target is IdentifierNameSyntax id && Model.GetSymbolInfo(id).Symbol is ILocalSymbol or IParameterSymbol && Inside(Model.GetSymbolInfo(id).Symbol!);

        public override SyntaxNode? VisitAssignmentExpression(AssignmentExpressionSyntax node) => LocalTarget(node.Left) ? base.VisitAssignmentExpression(node) : Fail(node);
        public override SyntaxNode? VisitPrefixUnaryExpression(PrefixUnaryExpressionSyntax node) =>
            node.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression && !LocalTarget(node.Operand) ? Fail(node) : base.VisitPrefixUnaryExpression(node);
        public override SyntaxNode? VisitPostfixUnaryExpression(PostfixUnaryExpressionSyntax node) =>
            node.Kind() is SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression && !LocalTarget(node.Operand) ? Fail(node) : base.VisitPostfixUnaryExpression(node);
    }
}
