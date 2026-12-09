using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class ConcatBoundaryTests
{
    private const string Helper = """
        private static ISymbol? Uncounted(Compilation compilation, ExpressionSyntax node) =>
            compilation.GetSemanticModel(node.SyntaxTree).GetSymbolInfo(node).Symbol;

        private static ExpressionSyntax Unwrapped(
        """;

    private static readonly HashSet<string> Api = ModelApi();

    internal static readonly (string Name, Action Check)[] All =
    [
        ("a text scan (a tripwire, not a proof) finds the guard files and no name of a semantic model API in them",
            GuardUsesTheDoor),
        ("the text scan of the guard sees a helper that asks the semantic model next to the door",
            () => RequireFound("Uncounted(queries.Compilation, call) is IMethodSymbol", Helper)),
        ("the text scan of the guard sees an enclosing-symbol query through the compilation",
            () => RequireFound("queries.Compilation.GetSemanticModel(call.SyntaxTree).GetEnclosingSymbol(0) "
                + "is IMethodSymbol", null)),
        ("the text scan of the guard sees a query of the model written with a conditional access",
            () => RequireFound("((SemanticModel?)null)?.GetSymbolInfo(call).Symbol is IMethodSymbol", null)),
    ];

    private static HashSet<string> ModelApi()
    {
        var names = new HashSet<string> { "GetSemanticModel" };
        var types = new[]
        {
            typeof(SemanticModel), typeof(Microsoft.CodeAnalysis.CSharp.CSharpExtensions), typeof(ModelExtensions),
        };
        foreach (var type in types)
        {
            var flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            foreach (var method in type.GetMethods(flags).Where(m => !m.IsSpecialName && TakesModel(m)))
                names.Add(method.Name);
        }
        return names;
    }

    private static bool TakesModel(MethodInfo method) =>
        !method.IsStatic || method.IsDefined(typeof(ExtensionAttribute), false)
        && typeof(SemanticModel).IsAssignableTo(method.GetParameters()[0].ParameterType);

    private static List<string> GuardFiles() =>
        [.. Assembly.GetExecutingAssembly().GetManifestResourceNames()
            .Where(name => name.StartsWith("guard/", StringComparison.Ordinal))];

    private static void GuardUsesTheDoor()
    {
        foreach (var name in new[] { "GetEnclosingSymbol", "ClassifyConversion", "GetSymbolInfo", "GetConversion" })
            Harness.Require(Api.Contains(name), "the list of model APIs lacks " + name);
        var files = GuardFiles();
        foreach (var expected in new[] { "ConcatOperands.cs", "ConcatLazy.cs", "ConcatChain.cs", "Purity.cs" })
            Harness.Require(files.Contains("guard/" + expected), "the guard file " + expected + " is not scanned");
        var found = Violations(files.Select(file => (file, Source(file))));
        Harness.Require(found.Count == 0, "the guard asks the model directly: " + string.Join("; ", found));
    }

    private static void RequireFound(string call, string? helper)
    {
        var original = Source("guard/ConcatLazy.cs");
        var mutated = original.Replace("queries.Symbol(call) is IMethodSymbol", call);
        if (helper != null) mutated = mutated.Replace("private static ExpressionSyntax Unwrapped(", helper);
        Harness.Require(mutated != original, "the text of the mutation was not found");
        var found = Violations([("guard/ConcatLazy.cs", mutated)]);
        Harness.Require(found.Count > 0, "the scan did not see: " + call);
    }

    private static List<string> Violations(IEnumerable<(string File, string Source)> files) =>
    [
        .. files.SelectMany(file => CSharpSyntaxTree.ParseText(file.Source).GetRoot().DescendantNodes()
            .OfType<IdentifierNameSyntax>().Select(name => name.Identifier.Text).Where(Api.Contains).Distinct()
            .Select(name => $"{file.File} names {name}")),
    ];

    private static string Source(string file)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(file)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
