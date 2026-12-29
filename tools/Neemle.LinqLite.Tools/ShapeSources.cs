using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Tools;

// The ledger's source of a shape's method: a property of Data or a parameter by its type, or an Enumerable factory.
internal static class ShapeSources
{
    private const string Holder = "Data";

    public static IReadOnlyDictionary<string, string> Read(IReadOnlyList<SyntaxNode> files)
    {
        var held = files.SelectMany(file => file.DescendantNodes().OfType<ClassDeclarationSyntax>())
            .Where(type => type.Identifier.Text == Holder)
            .SelectMany(type => type.Members.OfType<PropertyDeclarationSyntax>())
            .ToDictionary(property => property.Identifier.Text, property => property.Type);
        return files.SelectMany(file => file.DescendantNodes().OfType<MethodDeclarationSyntax>())
            .Select(method => (Name: method.Identifier.Text, Source: Of(method, held)))
            .Where(one => one.Source is not null)
            .GroupBy(one => one.Name)
            .ToDictionary(group => group.Key, group => group.First().Source!);
    }

    private static string? Of(MethodDeclarationSyntax method, Dictionary<string, TypeSyntax> held)
    {
        var parameters = method.ParameterList.Parameters
            .ToDictionary(parameter => parameter.Identifier.Text, parameter => parameter.Type);
        SyntaxNode? body = method.ExpressionBody is { } arrow ? arrow : method.Body;
        return body?.DescendantNodes().Select(node => Named(node, parameters, held))
            .FirstOrDefault(source => source is not null);
    }

    private static string? Named(
        SyntaxNode node, Dictionary<string, TypeSyntax?> parameters, Dictionary<string, TypeSyntax> held)
    {
        return node switch
        {
            MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax owner } access =>
                owner.Identifier.Text == "Enumerable" ? Made(access.Name.Identifier.Text)
                : parameters.GetValueOrDefault(owner.Identifier.Text)?.ToString() == Holder
                    ? Kind(held.GetValueOrDefault(access.Name.Identifier.Text))
                    : null,
            IdentifierNameSyntax name => Kind(parameters.GetValueOrDefault(name.Identifier.Text)),
            _ => null,
        };
    }

    private static string? Made(string factory)
    {
        return factory switch { "Range" => "range", "Repeat" => "repeat", "Empty" => "empty", _ => null };
    }

    private static string? Kind(TypeSyntax? type)
    {
        return type switch
        {
            ArrayTypeSyntax => "array",
            GenericNameSyntax { Identifier.Text: "List" } => "list",
            GenericNameSyntax { Identifier.Text: "ICollection" } => "collection",
            GenericNameSyntax { Identifier.Text: "IEnumerable" } => "enumerable",
            _ => null,
        };
    }
}
