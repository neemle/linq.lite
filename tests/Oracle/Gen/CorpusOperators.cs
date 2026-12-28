using LinqLite.Emit;

namespace LinqLite.Oracle;

// The operators the corpus writes chains of; the later ones have no lambda shape here and tests of their own.
internal static class CorpusOperators
{
    public static OperatorKind[] All { get; } = [.. Enum.GetValues<OperatorKind>().Where(LaterOperators.First)];
}
