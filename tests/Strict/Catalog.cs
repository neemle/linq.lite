namespace Strict;

internal static class Catalog
{
    public static IReadOnlyList<Shape> All() =>
    [
        .. Filters.All(),
        .. Projections.All(),
        .. Terminals.All(),
        .. Windows.All(),
        .. Sequences.All(),
        .. Keyed.All(),
        .. Generics.All(),
    ];
}
