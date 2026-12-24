using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Integration.Tests;

internal static class DecoyTypes
{
    private const string Suffix = "Attribute";

    public static string Declarations(string program)
    {
        var output = Harness.Generate([program]).Output;
        var generated = output.SyntaxTrees.Where(tree => tree.FilePath.EndsWith(".g.cs", StringComparison.Ordinal))
            .ToList();
        var types = generated
            .SelectMany(tree => Referred(output.GetSemanticModel(tree)).Concat(Declared(output, tree)))
            .SelectMany(Spellings)
            .GroupBy(type => (type.Name, type.Arity))
            .Select(group => Declaration(group.Key.Name, group.Key.Arity, group.Any(type => type.Attribute)))
            .Order(StringComparer.Ordinal);
        return string.Join("\n", types);
    }

    internal static IEnumerable<INamedTypeSymbol> Referred(SemanticModel model)
    {
        foreach (var name in model.SyntaxTree.GetRoot().DescendantNodes().OfType<SimpleNameSyntax>())
        {
            var symbol = model.GetSymbolInfo(name).Symbol;
            var type = symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor
                ? constructor.ContainingType
                : symbol as INamedTypeSymbol;
            var framework = type is not null
                && !SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, model.Compilation.Assembly);
            var keyword = name is IdentifierNameSyntax { IsVar: true } or IdentifierNameSyntax { IsNint: true };
            if (framework && !keyword)
            {
                yield return type!;
            }
        }
    }

    private static IEnumerable<INamedTypeSymbol> Declared(Compilation output, SyntaxTree tree)
    {
        var model = output.GetSemanticModel(tree);
        return tree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>()
            .Select(type => model.GetDeclaredSymbol(type))
            .OfType<INamedTypeSymbol>();
    }

    private static IEnumerable<(string Name, int Arity, bool Attribute)> Spellings(INamedTypeSymbol type)
    {
        var attribute = IsAttribute(type);
        yield return (type.Name, type.Arity, attribute);
        if (attribute && type.Name.Length > Suffix.Length && type.Name.EndsWith(Suffix, StringComparison.Ordinal))
        {
            yield return (type.Name[..^Suffix.Length], type.Arity, true);
        }
    }

    private static bool IsAttribute(INamedTypeSymbol type) =>
        type.BaseType is { } parent && (parent.ToDisplayString() == "System.Attribute" || IsAttribute(parent));

    private static string Declaration(string name, int arity, bool attribute)
    {
        var text = new StringBuilder("class ").Append(name);
        if (arity > 0)
        {
            text.Append('<').AppendJoin(", ", Enumerable.Range(1, arity).Select(index => "D" + index)).Append('>');
        }

        return text.Append(attribute ? " : global::System.Attribute" : string.Empty).Append(" { }").ToString();
    }
}
