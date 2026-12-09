using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static partial class ConcatBoundaryTests
{
    private static readonly string[] Files = ["ConcatOperands.cs", "ConcatLazy.cs", "OperandPolicy.cs"];

    internal static readonly (string Name, Action Check)[] All =
    [
        ("a text scan of the guard finds no function that asks the semantic model other than through ModelQueries",
            GuardUsesTheDoor),
        ("the text scan of the guard sees a helper that asks the semantic model next to the door",
            () => RequireFound("Uncounted(queries.Compilation, call) is IMethodSymbol", HelperMutation)),
        ("the text scan of the guard sees an enclosing-symbol query through the compilation",
            () => RequireFound("queries.Compilation.GetSemanticModel(call.SyntaxTree).GetEnclosingSymbol(0) "
                + "is IMethodSymbol", null)),
    ];

    private const string Helper = """
        private static ISymbol? Uncounted(Compilation compilation, ExpressionSyntax node) =>
            compilation.GetSemanticModel(node.SyntaxTree).GetSymbolInfo(node).Symbol;

        """;

    [GeneratedRegex("^(Get(SymbolInfo|TypeInfo|AliasInfo|Speculative\\w*|DeclaredSymbol|Operation|ConstantValue|"
        + "MemberGroup|Conversion|\\w*Diagnostics)|ClassifyConversion|Analyze\\w*|Lookup\\w*)$")]
    private static partial Regex ModelApi();

    private static string HelperMutation(string source) =>
        source.Replace("    private static ExpressionSyntax Unwrapped(", Helper + "    private static ExpressionSyntax Unwrapped(");

    private static void GuardUsesTheDoor()
    {
        var found = Violations(Files.Select(file => (file, Source(file))));
        Harness.Require(found.Count == 0, "the guard asks the model directly: " + string.Join("; ", found));
    }

    private static void RequireFound(string call, Func<string, string>? extra)
    {
        var mutated = Source("ConcatLazy.cs").Replace("queries.Symbol(call) is IMethodSymbol", call);
        Harness.Require(mutated != Source("ConcatLazy.cs"), "the text of the mutation was not found");
        if (extra != null) mutated = extra(mutated);
        var found = Violations([("ConcatLazy.cs", mutated)]);
        Harness.Require(found.Count > 0, "the scan did not see: " + call);
    }

    private static List<string> Violations(IEnumerable<(string File, string Source)> files)
    {
        var found = new List<string>();
        foreach (var (file, source) in files)
        {
            foreach (var method in Methods(source).Where(TakesQueries))
            {
                var direct = method.DescendantNodes().OfType<IdentifierNameSyntax>()
                    .Select(name => name.Identifier.Text)
                    .FirstOrDefault(text => ModelApi().IsMatch(text));
                if (direct != null) found.Add($"{file}: {method.Identifier.Text} uses {direct}");
            }
        }
        return found;
    }

    private static bool TakesQueries(MethodDeclarationSyntax method) =>
        method.ParameterList.Parameters.Any(parameter => parameter.Type?.ToString() == "ModelQueries");

    private static List<MethodDeclarationSyntax> Methods(string source) =>
        CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();

    private static string Source(string file)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(file)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
