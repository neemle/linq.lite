using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Two declarations of one member of a type, or of one type of a namespace.
internal static class ModelMembers
{
    public static string? Twice(CsTypeDeclaration type)
    {
        var methods = type.Members.OfType<CsMethod>().ToList();
        var others = type.Members
            .Where(member => member is not CsMethod and not CsConstructor && member.ExplicitInterface is null)
            .SelectMany(Keys)
            .ToList();
        var overloaded = methods.Where(method => method.ExplicitInterface is null).Select(method => method.Name);
        return Repeated(others)
            ?? others.Intersect(overloaded, StringComparer.Ordinal).FirstOrDefault()
            ?? Repeated(methods.Select(Signature));
    }

    public static string? Twice(CsNamespace space) =>
        Repeated(space.Items.OfType<CsTypeDeclaration>().Select(Key));

    private static string Key(CsTypeDeclaration type) =>
        type.TypeParameters.Count == 0 ? type.Name : type.Name + "`" + type.TypeParameters.Count;

    private static IEnumerable<string> Keys(CsMember member) => member switch
    {
        CsField field => field.AdditionalVariables.Select(variable => variable.Name).Prepend(field.Name),
        CsTypeDeclaration type => [Key(type)],
        CsProperty { IsIndexer: true } indexer => [indexer.Name + Listed(indexer.Parameters)],
        _ => [member.Name],
    };

    private static string Signature(CsMethod method) =>
        (method.ExplicitInterface is { } implemented ? Written(implemented) + "." : string.Empty)
        + method.Name + "`" + method.TypeParameters.Count + Listed(method.Parameters);

    private static string Listed(IEnumerable<CsParameter> parameters) =>
        "(" + string.Join(",", parameters.Select(
            one => (ByReference(one) ? "&" : string.Empty) + (one.Type is { } type ? Written(type) : "?"))) + ")";

    private static bool ByReference(CsParameter parameter) =>
        parameter.Modifier is { } modifier && (modifier.Contains("ref", StringComparison.Ordinal)
            || modifier is "out" or "in");

    private static string Written(CsType type) =>
        type.Form + " " + type.Name + type.Rank
        + (type.Element is { } element ? "[" + Written(element) + "]" : string.Empty)
        + "<" + string.Join(",", type.Arguments.Select(Written)) + ">"
        + "(" + string.Join(",", type.Elements.Select(one => Written(one.Type))) + ")";

    private static string? Repeated(IEnumerable<string> names)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        return names.FirstOrDefault(name => !seen.Add(name));
    }
}
