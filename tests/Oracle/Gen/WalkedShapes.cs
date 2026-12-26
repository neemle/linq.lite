using LinqLite.Emit;

namespace LinqLite.Oracle;

// Skips whose counts pass int.MaxValue over a collection System.Linq enumerates, its calls traced (LINQ-563).
internal static class WalkedShapes
{
    private static readonly SpelledKind Twice = new("Walked")
    {
        Skipped = "int.MaxValue",
        Index = "0",
        Beyond = "0",
        Guarded = false,
    };

    private static readonly SpelledKind Past = Twice with { Name = "WalkedPast", Index = "5", Beyond = "5" };

    private static readonly TerminalKind[] Enumerating =
    [
        TerminalKind.Any, TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.ElementAt,
        TerminalKind.ElementAtOrDefault, TerminalKind.Count, TerminalKind.CountPredicate, TerminalKind.AnyPredicate,
        TerminalKind.AllPredicate, TerminalKind.Last, TerminalKind.LastOrDefault, TerminalKind.Single,
        TerminalKind.SingleOrDefault, TerminalKind.FirstPredicate, TerminalKind.Sum, TerminalKind.Min,
        TerminalKind.Max, TerminalKind.Aggregate, TerminalKind.AggregateSeed, TerminalKind.Contains,
        TerminalKind.ToList, TerminalKind.ToArray, TerminalKind.ToHashSet, TerminalKind.ToDictionary,
    ];

    public static List<Shape> All() =>
    [
        .. from terminal in Enumerating
           let shape = SpelledShapes.At(Twice, RootKind.Collection, [OperatorKind.Skip, OperatorKind.Skip], terminal)
           where shape.Fold.Accepted
           select shape,
        .. from terminal in new[] { TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault }
           select SpelledShapes.At(Past, RootKind.Collection, [OperatorKind.Skip], terminal),
    ];
}
