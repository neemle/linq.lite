using System.Collections.Immutable;
using LinqLite.Emit;
using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

// The element type at every position of a generic chain: a new type parameter after every map.
internal static class CorpusElements
{
    public const string Int = "int";

    // A terminal over int gets its int from the last map; a chain without a map keeps its type parameter.
    public static ImmutableArray<string> Of(Shape shape, string mark)
    {
        var counted = TerminalForms.OverInt(shape.Terminal)
            ? shape.Operators.ToList().FindLastIndex(OperatorTraits.Maps)
            : -1;
        var elements = new List<string> { Parameter(mark, 0) };
        for (var position = 0; position < shape.Operators.Count; position++)
        {
            var mapped = position == counted ? Int : Parameter(mark, Generics(elements).Length);
            elements.Add(OperatorTraits.Maps(shape.Operators[position]) ? mapped : elements[^1]);
        }

        return [.. elements];
    }

    public static ImmutableArray<string> Generics(IEnumerable<string> types) =>
        [.. types.Where(type => type.StartsWith('T')).Distinct()];

    private static string Parameter(string mark, int index) => "T" + mark + index;
}
