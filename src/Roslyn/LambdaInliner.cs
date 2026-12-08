using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Neemle.LinqLite.Roslyn;

// Inlining of the lambda arguments of a compiled query (LINQ-97, batch 24). The planner used to hand every lambda to its generated helper as a Func<> and invoke it once per element; here the body of
// a lambda that passes the rules below becomes a local function of the helper (`__arg0_0(item)` keeps its spelling, so no emitter changes) and the helper takes the values of the variables the lambda
// reads from its enclosing method as arguments. A lambda that does not pass keeps the delegate.
//
// The rule set (each one is a reason to keep the delegate; when a rule cannot be made exact the delegate stays, and the report says so in its `lambdas` field):
//  - The body is built only from a closed list of syntax: literals, operators, casts, conditionals, member reads, calls of accessible static methods and of instance methods, array and indexer reads,
//    `new` of an accessible type, null tests, and in a block: locals declared in the lambda, assignments to them, if, return, throw. Nothing that resolves names through the enclosing type or the file
//    (`this`, implicit instance members, extension methods, local functions, nested lambdas, LINQ, generic methods with explicit type arguments, interpolation, switch, loops, await, yield).
//  - Every name is bound by the compiler's own symbol and written back fully qualified (`global::System.Math.Abs`), so a helper in another class binds to the same symbol; a symbol the helper class
//    cannot access (private members, private types) keeps the delegate.
//  - A constant local of the enclosing method keeps the delegate (a constant has static-type and constant-expression semantics (overload resolution, implicit constant conversions, constant folding)
//    that neither a literal nor a parameter reproduces).
//  - A call that omits an optional argument supplied by a caller-info attribute (CallerMemberName, CallerLineNumber, CallerFilePath, CallerArgumentExpression) keeps the delegate: the compiler would
//    supply the facts of the helper, not of the consumer.
//  - A lambda under an active `#pragma warning disable`, or in an obsolete member or type, keeps the delegate: the moved body would warn where the original did not, and a project that treats
//    warnings as errors would stop building.
//  - A variable of the enclosing method that the lambda reads is passed by value at the call of the helper, after every other argument (the BCL reads it when a lambda runs, which is after all arguments
//    of the call were evaluated). The BCL reads it at each invocation, so the value must be equal at every invocation. That holds when no lambda, anonymous method or local function of the enclosing
//    member writes it or exposes its storage (an assignment, increment, ref/out/in argument, an argument passed by an implicit `in`/`ref` parameter, a ref extension receiver, deconstruction, address-of
//    anywhere), when it is not a parameter of a primary constructor (other members of the type can write it), and when its type is one whose value cannot change through a member call (a primitive,
//    an enum, a string, a readonly struct, a reference type: the reference is copied, the object is shared). Writes in the straight-line code of the method happen before the call or between calls
//    of the query, not while it runs.
//  - The call order, the call count and the exceptions are those of the lambda: the local function is called exactly where the delegate was invoked. What is NOT preserved: the debugger and stack
//    trace show the generated file for the body (no #line mapping), and the lambda is not a closure object any more.
public sealed class LambdaInliner
{
    private readonly SemanticModel model;
    private readonly Func<ITypeSymbol, string> typeName;
    private readonly Dictionary<ISymbol, string> captured = new(SymbolEqualityComparer.Default);
    private readonly List<(string Parameter, string Argument)> capturedParameters = new();
    private readonly List<(string Name, string Text)> localFunctions = new();

    public LambdaInliner(SemanticModel model, Func<ITypeSymbol, string> typeName) { this.model = model; this.typeName = typeName; }

    // The parameters and arguments the helper and its call gain for the captured variables, in first-use order.
    public IReadOnlyList<(string Parameter, string Argument)> CapturedParameters => capturedParameters;

    // The local functions the finished body actually calls (an emitter that does not use an argument leaves it unused, and an unused local function is a warning in the project).
    public string LocalFunctionsFor(string body) => string.Concat(localFunctions.Where(f => body.Contains(f.Name + "(", StringComparison.Ordinal)).Select(f => f.Text + "\n"));

    // Puts the local functions at the start of the body of a finished helper method `... Query<id>(<parameters>) <constraints> { <body> }`.
    public string InsertInto(string helper, int id)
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
    public string? TryInline(LambdaExpressionSyntax lambda, IMethodSymbol invoke, string name)
    {
        if (lambda is not (SimpleLambdaExpressionSyntax or ParenthesizedLambdaExpressionSyntax) || lambda.AsyncKeyword.RawKind != 0) return null;
        var parameters = lambda switch { SimpleLambdaExpressionSyntax simple => [simple.Parameter], ParenthesizedLambdaExpressionSyntax parenthesized => parenthesized.ParameterList.Parameters.ToArray(), _ => [] };
        if (parameters.Length != invoke.Parameters.Length || invoke.ReturnsVoid || invoke.ReturnsByRef) return null;
        if (parameters.Any(p => p.Modifiers.Count != 0 || p.Default != null || p.Identifier.ValueText == "_" || p.Identifier.ValueText.StartsWith("__", StringComparison.Ordinal))) return null;
        if (invoke.Parameters.Any(p => p.RefKind != RefKind.None || Exotic(p.Type)) || Exotic(invoke.ReturnType)) return null;
        if (lambda.Body is not (ExpressionSyntax or BlockSyntax)) return null;
        if (WarningsSuppressedAt(lambda) || InObsoleteContext(lambda)) return null;
        var scope = lambda.Ancestors().FirstOrDefault(n => n is MemberDeclarationSyntax and not GlobalStatementSyntax) ?? lambda.SyntaxTree.GetRoot();
        if (lambda.Body.DescendantTrivia().Any(t => t.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia || t.IsDirective)) return null;
        var pending = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
        var qualifier = new Qualifier(this, lambda, scope, pending);
        var body = qualifier.Visit(lambda.Body);
        if (qualifier.Failed || body == null) return null;
        var signature = string.Join(", ", parameters.Select((p, i) => typeName(invoke.Parameters[i].Type) + " " + p.Identifier.Text));
        var attribute = "[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] ";
        // A lambda written inside a checked or unchecked region keeps that arithmetic when it moves into a helper (the helper itself is outside the region).
        var arithmetic = lambda.Ancestors().Select(a => a switch { CheckedExpressionSyntax c => c.Keyword.Text, CheckedStatementSyntax c => c.Keyword.Text, _ => "" }).FirstOrDefault(k => k.Length != 0);
        var text = body is BlockSyntax block
            ? $"{attribute}{typeName(invoke.ReturnType)} {name}({signature}) {(arithmetic != null ? "{ " + arithmetic + " " : "")}{block.ToFullString().Trim()}{(arithmetic != null ? " }" : "")}"
            : $"{attribute}{typeName(invoke.ReturnType)} {name}({signature}) => {(arithmetic != null && body is not ThrowExpressionSyntax ? arithmetic + "(" + body.ToFullString().Trim() + ")" : body.ToFullString().Trim())};";
        foreach (var (symbol, parameter) in pending)
        {
            captured[symbol] = parameter;
            capturedParameters.Add((typeName(CapturedType(symbol)) + " " + parameter, (SyntaxFacts.GetKeywordKind(symbol.Name) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(symbol.Name) != SyntaxKind.None ? "@" : "") + symbol.Name));
        }
        localFunctions.Add((name, text));
        return text;
    }

    // True when a `#pragma warning disable` is active at the lambda: the moved body would not be under it. A tree without directives costs nothing.
    private static bool WarningsSuppressedAt(SyntaxNode node)
    {
        var all = false;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var root = node.SyntaxTree.GetRoot();
        if (!root.ContainsDirectives) return false;
        foreach (var directive in root.DescendantTrivia(new Microsoft.CodeAnalysis.Text.TextSpan(0, node.SpanStart), descendIntoTrivia: false).Where(t => t.IsKind(SyntaxKind.PragmaWarningDirectiveTrivia)).Select(t => t.GetStructure()).OfType<PragmaWarningDirectiveTriviaSyntax>())
        {
            var names = directive.ErrorCodes.Select(code => code.ToString().Trim()).ToArray();
            if (directive.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword))
            {
                if (names.Length == 0) all = true; else ids.UnionWith(names);
            }
            else if (names.Length == 0) { all = false; ids.Clear(); }
            else ids.ExceptWith(names);
        }
        return all || ids.Count != 0;
    }

    // True when the lambda is inside an obsolete member or type: calling an obsolete member there does not warn, the generated helper is not obsolete. Only an enclosing declaration that names an Obsolete attribute is asked
    // the semantic model.
    private bool InObsoleteContext(SyntaxNode node)
    {
        if (!node.Ancestors().Any(a => a.ChildNodes().OfType<AttributeListSyntax>().Any(list => list.Attributes.Any(attribute => attribute.Name.ToString().Contains("Obsolete", StringComparison.Ordinal))))) return false;
        for (var symbol = model.GetEnclosingSymbol(node.SpanStart); symbol != null; symbol = symbol.ContainingSymbol)
            if (symbol.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.ObsoleteAttribute")) return true;
        return false;
    }

    // True when a parameter the call leaves out is filled in by the compiler from the call site (caller-info attributes).
    private static bool OmitsCallerInfo(IEnumerable<IParameterSymbol> parameters, int supplied) =>
        parameters.Skip(supplied).Any(p => p.GetAttributes().Any(a => a.AttributeClass is { Name: "CallerMemberNameAttribute" or "CallerLineNumberAttribute" or "CallerFilePathAttribute" or "CallerArgumentExpressionAttribute" } c && c.ContainingNamespace.ToDisplayString() == "System.Runtime.CompilerServices"));

    // A parameter of a primary constructor is a field-like capture of the whole type: any member can write it.
    private static bool IsPrimaryConstructorParameter(ISymbol symbol) =>
        symbol is IParameterSymbol && symbol.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is ParameterSyntax { Parent: ParameterListSyntax { Parent: TypeDeclarationSyntax } });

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

    // True when any lambda, anonymous method or local function of the enclosing member writes the variable, passes it by reference or takes its address, or when its address is taken anywhere in the member.
    private bool WrittenByNestedFunction(ISymbol symbol, SyntaxNode scope)
    {
        foreach (var id in scope.DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            if (id.Identifier.ValueText != symbol.Name) continue;
            var nested = id.Ancestors().TakeWhile(a => a != scope).Any(a => a is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax);
            if (!nested && !IsAddressTaken(id)) continue;
            if (!SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(id).Symbol, symbol)) continue;
            if (nested ? IsWriteContext(id) : IsAddressTaken(id)) return true;
        }
        return false;
    }

    private static bool IsAddressTaken(SyntaxNode node)
    {
        for (var current = node; current.Parent != null; current = current.Parent)
        {
            if (current.Parent is PrefixUnaryExpressionSyntax prefix && prefix.IsKind(SyntaxKind.AddressOfExpression)) return true;
            if (current.Parent is not (ParenthesizedExpressionSyntax or CastExpressionSyntax)) break;
        }
        return false;
    }

    private bool IsWriteContext(SyntaxNode node)
    {
        for (var current = node; current.Parent != null; current = current.Parent)
        {
            var parent = current.Parent;
            if (parent is AssignmentExpressionSyntax assignment && assignment.Left == current) return true;
            if (parent is PrefixUnaryExpressionSyntax prefix && prefix.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression or SyntaxKind.AddressOfExpression) return true;
            if (parent is PostfixUnaryExpressionSyntax postfix && postfix.Kind() is SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression) return true;
            if (parent is ArgumentSyntax argument && (argument.RefKindKeyword.Kind() is SyntaxKind.RefKeyword or SyntaxKind.OutKeyword or SyntaxKind.InKeyword || PassedByReference(argument))) return true;
            if (parent is RefExpressionSyntax || parent is DeclarationExpressionSyntax) return true;
            // The receiver of a call of an extension method whose first parameter is ref or in: `value.Bump()`.
            if (parent is MemberAccessExpressionSyntax access && access.Expression == current && access.Parent is InvocationExpressionSyntax call && model.GetSymbolInfo(call).Symbol is IMethodSymbol { ReducedFrom: { } reduced } && reduced.Parameters.Length != 0 && reduced.Parameters[0].RefKind != RefKind.None) return true;
            if (parent is ArgumentSyntax or TupleExpressionSyntax or ParenthesizedExpressionSyntax) continue;
            break;
        }
        return false;
    }

    // The argument is bound to a ref, out or in parameter (with or without the keyword at the call): the callee holds a reference to the variable. An argument that cannot be resolved counts as passed by reference.
    private bool PassedByReference(ArgumentSyntax argument)
    {
        var owner = argument.Parent?.Parent;
        if (owner == null) return true;
        var operation = model.GetOperation(owner);
        IEnumerable<IArgumentOperation>? arguments = operation switch
        {
            IInvocationOperation invocation => invocation.Arguments,
            IObjectCreationOperation creation => creation.Arguments,
            IPropertyReferenceOperation property => property.Arguments,
            IArrayElementReferenceOperation => Array.Empty<IArgumentOperation>(),
            _ => null,
        };
        if (arguments == null) return owner is InvocationExpressionSyntax or ObjectCreationExpressionSyntax or ElementAccessExpressionSyntax or ImplicitObjectCreationExpressionSyntax;
        return arguments.Any(a => a.Parameter is { RefKind: not RefKind.None } && (a.Syntax == argument || a.Value.Syntax == argument.Expression));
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
                case ILocalSymbol { IsConst: true }: return Fail(node);
                case ILocalSymbol or IParameterSymbol:
                    {
                        var type = CapturedType(symbol);
                        if (symbol is ILocalSymbol { RefKind: not RefKind.None } or IParameterSymbol { RefKind: not RefKind.None } || !CopyIsExact(type) || owner.WrittenByNestedFunction(symbol, scope) || IsPrimaryConstructorParameter(symbol)) return Fail(node);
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

        private static bool IsFrameworkLinq(IMethodSymbol method) => FrameworkLinqSymbols.IsFrameworkLinq(method);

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
                if (FrameworkLinqSymbols.IsFrameworkLinq(method) || method.IsExtensionMethod && method.ReducedFrom != null || method.MethodKind is MethodKind.LocalFunction or MethodKind.AnonymousFunction) return Fail(node);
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
            if (FrameworkLinqSymbols.IsFrameworkLinq(method) || method.IsExtensionMethod && method.ReducedFrom != null || method.MethodKind is MethodKind.LocalFunction or MethodKind.AnonymousFunction or MethodKind.FunctionPointerSignature) return Fail(node);
            if (!owner.Accessible(method) && method.MethodKind != MethodKind.DelegateInvoke) return Fail(node);
            if (OmitsCallerInfo(method.Parameters, node.ArgumentList.Arguments.Count)) return Fail(node);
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
            if (OmitsCallerInfo(constructor.Parameters, node.ArgumentList?.Arguments.Count ?? 0)) return Fail(node);
            return base.VisitObjectCreationExpression(node);
        }

        public override SyntaxNode? VisitElementAccessExpression(ElementAccessExpressionSyntax node) =>
            Model.GetSymbolInfo(node).Symbol is IPropertySymbol indexer && OmitsCallerInfo(indexer.Parameters, node.ArgumentList.Arguments.Count) ? Fail(node) : base.VisitElementAccessExpression(node);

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
