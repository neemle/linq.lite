using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Integration.Tests;

// The System.Linq side of a row is written Enumerable.X(...) in the program that holds the intercepted side. A call
// through a function pointer is no call site an interceptor can name, allocates nothing and adds no stack frame.
internal sealed class ClassicCalls : CSharpSyntaxRewriter
{
    private const string Holder = "ClassicCallsOfTheProgram";

    private const string Passing = "    internal static T Passed<T>(T value) => value;";

    private const string ImplicitUsings =
        "global using System;\nglobal using System.Collections.Generic;\nglobal using System.IO;\n"
        + "global using System.Linq;\nglobal using System.Threading;\nglobal using System.Threading.Tasks;\n";

    private static readonly SymbolDisplayFormat Format = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    private readonly SemanticModel _model;

    private readonly List<string> _held = [];

    private ClassicCalls(SemanticModel model) => _model = model;

    public static string Of(string program)
    {
        if (!program.Contains("Enumerable.", StringComparison.Ordinal))
        {
            return program;
        }

        var compilation = Harness.Compiled([program, ImplicitUsings]).Output;
        var tree = compilation.SyntaxTrees.First();
        var rewriter = new ClassicCalls(compilation.GetSemanticModel(tree));
        var text = rewriter.Visit(tree.GetRoot()).ToFullString();
        return rewriter._held.Count == 0
            ? text
            : text + "\nstatic unsafe class " + Holder + "\n{\n" + string.Join("\n", rewriter._held) + "\n}\n";
    }

    public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        var visited = (InvocationExpressionSyntax)base.VisitInvocationExpression(node)!;
        if (_model.GetSymbolInfo(node).Symbol is not IMethodSymbol { ReducedFrom: null, IsExtensionMethod: true } method
            || method.ContainingType.ToDisplayString() != "System.Linq.Enumerable")
        {
            return visited;
        }

        var direct = !method.TypeArguments.Any(Unnamed) && Owner(node) is not null;
        var target = direct ? Pointer(method)
            : method.TypeArguments.Any(Unnamed) ? Open(method.OriginalDefinition)
            : Held(method, string.Empty);
        var called = visited.WithExpression(SyntaxFactory.ParseExpression(target).WithTriviaFrom(visited.Expression));
        return direct ? Named(called) : called;
    }

    // The SDK's array analyzer (CA1861) crashes on an array written as an argument of a call through a pointer.
    private InvocationExpressionSyntax Named(InvocationExpressionSyntax call)
    {
        var arrays = call.ArgumentList.Arguments.Select(argument => argument.Expression)
            .Where(value => value is ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax)
            .ToList();
        if (arrays.Count > 0 && !_held.Contains(Passing))
        {
            _held.Add(Passing);
        }

        return call.ReplaceNodes(arrays, (_, value) => SyntaxFactory.InvocationExpression(
            SyntaxFactory.ParseExpression(Holder + ".Passed"),
            SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Argument(value)))));
    }

    public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
    {
        var visited = (MethodDeclarationSyntax)base.VisitMethodDeclaration(node)!;
        return Calls(node) ? visited.WithModifiers(Unsafe(visited.Modifiers)) : visited;
    }

    public override SyntaxNode? VisitFieldDeclaration(FieldDeclarationSyntax node)
    {
        var visited = (FieldDeclarationSyntax)base.VisitFieldDeclaration(node)!;
        return Calls(node) ? visited.WithModifiers(Unsafe(visited.Modifiers)) : visited;
    }

    public override SyntaxNode? VisitLocalFunctionStatement(LocalFunctionStatementSyntax node)
    {
        var visited = (LocalFunctionStatementSyntax)base.VisitLocalFunctionStatement(node)!;
        return Calls(node) ? visited.WithModifiers(Unsafe(visited.Modifiers)) : visited;
    }

    private static SyntaxNode? Owner(SyntaxNode node) => node.Ancestors().FirstOrDefault(
        parent => parent is LocalFunctionStatementSyntax or MethodDeclarationSyntax or FieldDeclarationSyntax);

    private static bool Calls(SyntaxNode owner) => owner.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(
        call => call.ToString().StartsWith("Enumerable.", StringComparison.Ordinal) && Owner(call) == owner);

    private static SyntaxTokenList Unsafe(SyntaxTokenList modifiers) =>
        modifiers.Any(SyntaxKind.UnsafeKeyword)
            ? modifiers
            : modifiers.Insert(
                0,
                SyntaxFactory.Token(SyntaxKind.UnsafeKeyword).WithTrailingTrivia(SyntaxFactory.LineFeed));

    private static string Pointer(IMethodSymbol method)
    {
        var signature = method.Parameters.Select(parameter => Text(parameter.Type)).Append(Text(method.ReturnType));
        return "((delegate*<" + string.Join(", ", signature) + ">)&" + Text(method.ContainingType) + "." + method.Name
            + TypeArguments(method) + ")";
    }

    // An anonymous type has no name to write: the call goes through a method generic as the library's own.
    private string Open(IMethodSymbol definition) => Held(definition, TypeArguments(definition));

    private static bool Unnamed(ITypeSymbol type) => type.IsAnonymousType
        || (type is IArrayTypeSymbol array && Unnamed(array.ElementType))
        || (type is INamedTypeSymbol named && named.TypeArguments.Any(Unnamed));

    // A statement of the program itself is in no declaration that can be unsafe: its call goes through a method.
    private string Held(IMethodSymbol method, string generics)
    {
        var name = "M" + _held.Count;
        var parameters = method.Parameters.Select(parameter => Text(parameter.Type) + " " + parameter.Name);
        var arguments = method.Parameters.Select(parameter => parameter.Name);
        _held.Add("    internal static " + Text(method.ReturnType) + " " + name + generics + "("
            + string.Join(", ", parameters) + ") => " + Pointer(method) + "(" + string.Join(", ", arguments) + ");");
        return Holder + "." + name;
    }

    private static string TypeArguments(IMethodSymbol method) => method.TypeArguments.IsEmpty
        ? string.Empty
        : "<" + string.Join(", ", method.TypeArguments.Select(Text)) + ">";

    private static string Text(ITypeSymbol type) => type.ToDisplayString(Format);
}
