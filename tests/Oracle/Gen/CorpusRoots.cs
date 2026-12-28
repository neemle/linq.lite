using LinqLite.Emit;

namespace LinqLite.Oracle;

// The roots the corpus writes every shape over; the other kinds have differential tests of their own.
internal static class CorpusRoots
{
    public static IReadOnlyList<RootKind> All { get; } = [RootKind.Array, RootKind.List];
}
