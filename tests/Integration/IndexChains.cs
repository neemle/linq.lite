using LinqLite.Emit;
using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

// Every accepted sequence of the given links up to a length that holds an index form (X of Where, Y of Select).
internal static class IndexChains
{
    private static readonly Dictionary<char, OperatorKind> Operators = new()
    {
        ['W'] = OperatorKind.Where,
        ['S'] = OperatorKind.Select,
        ['X'] = OperatorKind.WhereIndexed,
        ['Y'] = OperatorKind.SelectIndexed,
        ['K'] = OperatorKind.Skip,
        ['T'] = OperatorKind.Take,
        ['A'] = OperatorKind.Append,
        ['P'] = OperatorKind.Prepend,
        ['C'] = OperatorKind.Concat,
        ['D'] = OperatorKind.Concat,
    };

    public static IEnumerable<string> Of(string links, int longest)
    {
        List<string> chains = [string.Empty];
        for (var length = 1; length <= longest; length++)
        {
            chains = [.. chains.SelectMany(chain => links.Select(link => chain + link))];
            foreach (var chain in chains.Where(ReleaseShapes.HoldsAnIndex).Where(Accepted))
            {
                yield return chain;
            }
        }
    }

    private static bool Accepted(string chain) => CorpusRoots.All
        .All(root => UnitTable.Fold(root, chain.Select(link => Operators[link]), TerminalKind.Count).Accepted);
}
