using System.Collections.Immutable;
using LinqLite.Emit;
using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

// The shapes written in generic form: every rule row, edge and terminal of the unit table, the longer chains without
// an index overload, which set the object layout, and the scenarios. Every other shape is read from the oracle legs.
internal static class CorpusShapes
{
    private static readonly Lazy<ImmutableArray<Shape>> Shapes = new(Read);

    public static ImmutableArray<Shape> All => Shapes.Value;

    private static ImmutableArray<Shape> Read()
    {
        var table = ChainWalk.TableShapes();
        var families = FamilySelections.All(table)
            .Where(selection => Longer(selection.Family) || Scenario(selection.Family))
            .SelectMany(selection => selection.Shapes.Where(shape => !Longer(selection.Family) || Plain(shape)));
        return [.. table.Concat(families).DistinctBy(shape => shape.Key)];
    }

    private static bool Longer(ChainFamily family) => family is ChainFamily.Length4 or ChainFamily.Length5;

    private static bool Scenario(ChainFamily family) =>
        family is ChainFamily.Twice or ChainFamily.Nested or ChainFamily.Recursive or ChainFamily.Configuring;

    private static bool Plain(Shape shape) => !shape.Operators.Any(OperatorTraits.Indexed);
}
