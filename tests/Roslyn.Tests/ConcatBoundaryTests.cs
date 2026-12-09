using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static partial class ConcatBoundaryTests
{
    private static readonly string[] Files = ["ConcatOperands.cs", "ConcatLazy.cs", "OperandPolicy.cs"];

    internal static readonly (string Name, Action Check)[] All =
    [
        ("a function of the guard that takes ModelQueries asks the semantic model through it and not directly",
            GuardUsesTheDoor),
    ];

    [GeneratedRegex("^(Get(SymbolInfo|TypeInfo|AliasInfo|Speculative\\w*|DeclaredSymbol|Operation|ConstantValue|"
        + "MemberGroup|Conversion|\\w*Diagnostics)|ClassifyConversion|Analyze\\w*|Lookup\\w*)$")]
    private static partial Regex ModelApi();

    private static void GuardUsesTheDoor()
    {
        var checkedMethods = 0;
        foreach (var file in Files)
        {
            foreach (var method in Methods(file).Where(TakesQueries))
            {
                checkedMethods++;
                var direct = method.DescendantNodes().OfType<InvocationExpressionSyntax>()
                    .Select(call => call.Expression)
                    .OfType<MemberAccessExpressionSyntax>()
                    .Where(access => ModelApi().IsMatch(access.Name.Identifier.Text))
                    .Select(access => access.ToString()).FirstOrDefault();
                Harness.Require(direct == null,
                    $"{file}: {method.Identifier.Text} asks the model directly: {direct}");
                var model = method.ParameterList.Parameters
                    .Any(parameter => parameter.Type?.ToString().Contains("SemanticModel") == true);
                Harness.Require(!model,
                    $"{file}: {method.Identifier.Text} takes a semantic model next to ModelQueries");
            }
        }
        Harness.Require(checkedMethods >= 10, "the scan found only " + checkedMethods + " functions of the guard");
    }

    private static bool TakesQueries(MethodDeclarationSyntax method) =>
        method.ParameterList.Parameters.Any(parameter => parameter.Type?.ToString() == "ModelQueries");

    private static IEnumerable<MethodDeclarationSyntax> Methods(string file)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(file)!;
        using var reader = new StreamReader(stream);
        return CSharpSyntaxTree.ParseText(reader.ReadToEnd()).GetRoot().DescendantNodes()
            .OfType<MethodDeclarationSyntax>().ToList();
    }
}
