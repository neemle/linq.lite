using System.Collections;
using System.Reflection;
using Microsoft.CodeAnalysis;

namespace LinqLite.Integration.Tests;

internal static class PipelineAudit
{
    private static readonly Type[] Forbidden = [typeof(Compilation), typeof(SyntaxNode), typeof(SyntaxTree), typeof(ISymbol), typeof(SemanticModel), typeof(Location)];

    public static IEnumerable<string> Violations(object? value)
    {
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        return Walk(value, "root", seen);
    }

    private static IEnumerable<string> Walk(object? value, string path, HashSet<object> seen)
    {
        if (value is null || value is string || value.GetType().IsPrimitive || value.GetType().IsEnum)
        {
            yield break;
        }

        if (!seen.Add(value) && !value.GetType().IsValueType)
        {
            yield break;
        }

        var type = value.GetType();
        if (Forbidden.Any(forbidden => forbidden.IsAssignableFrom(type)))
        {
            yield return path + ": " + type;
            yield break;
        }

        foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            foreach (var violation in Walk(field.GetValue(value), path + "." + field.Name, seen))
            {
                yield return violation;
            }
        }

        if (value is IEnumerable items && value is not string)
        {
            var index = 0;
            foreach (var item in items)
            {
                foreach (var violation in Walk(item, path + "[" + index++ + "]", seen))
                {
                    yield return violation;
                }
            }
        }
    }
}
