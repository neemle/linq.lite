using System.Collections;
using System.Reflection;
using Microsoft.CodeAnalysis;

namespace LinqLite.Integration.Tests;

internal static class PipelineAudit
{
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly Type[] Forbidden =
    [
        typeof(Compilation), typeof(SyntaxNode), typeof(SyntaxTree), typeof(ISymbol), typeof(SemanticModel),
        typeof(Location),
    ];

    public static IEnumerable<string> Violations(object? value)
    {
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        return Walk(value, "root", seen);
    }

    private static IEnumerable<string> Walk(object? value, string path, HashSet<object> seen)
    {
        if (value is null || IsLeaf(value) || (!seen.Add(value) && !value.GetType().IsValueType))
        {
            yield break;
        }

        var type = value.GetType();
        if (Forbidden.Any(forbidden => forbidden.IsAssignableFrom(type)))
        {
            yield return path + ": " + type;
            yield break;
        }

        foreach (var violation in Fields(value, path, seen).Concat(Items(value, path, seen)))
        {
            yield return violation;
        }
    }

    // A default ImmutableArray holds nothing and throws when it is enumerated.
    private static bool IsDefaultArray(object value) =>
        value.GetType().GetProperty("IsDefault")?.GetValue(value) is true;

    private static bool IsLeaf(object value) =>
        value is string || value.GetType().IsPrimitive || value.GetType().IsEnum;

    private static IEnumerable<string> Fields(object value, string path, HashSet<object> seen) =>
        value.GetType().GetFields(Declared)
            .SelectMany(field => Walk(field.GetValue(value), path + "." + field.Name, seen));

    private static IEnumerable<string> Items(object value, string path, HashSet<object> seen) =>
        value is IEnumerable items && !IsDefaultArray(value)
            ? items.Cast<object?>().SelectMany((item, index) => Walk(item, path + "[" + index + "]", seen))
            : [];
}
