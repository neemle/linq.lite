using LinqLite.Emit;
using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

internal static class OracleSpaces
{
    private static readonly TerminalKind[] OverInt = [TerminalKind.Sum, TerminalKind.Min, TerminalKind.Max];

    public static IReadOnlySet<OperatorKind> Filtering { get; } =
        new HashSet<OperatorKind> { OperatorKind.Where };

    public static IReadOnlySet<OperatorKind> Mapping { get; } =
        new HashSet<OperatorKind> { OperatorKind.Select };

    public static IReadOnlyList<string> Length(int length, IReadOnlyList<Shape> table)
    {
        var held = table.Select(shape => shape.Key).ToHashSet(StringComparer.Ordinal);
        var operators = Enum.GetValues<OperatorKind>()
            .Where(op => length <= 3 || op is OperatorKind.Where or OperatorKind.Select)
            .ToList();
        IEnumerable<string> sequences = [string.Empty];
        for (var position = 0; position < length; position++)
        {
            sequences = sequences.SelectMany(prefix => Extended(prefix, operators)).ToList();
        }

        return
        [
            .. from root in Enum.GetValues<RootKind>()
               from sequence in sequences
               from terminal in Enum.GetValues<TerminalKind>()
               let key = root + ":" + sequence + "." + terminal
               where !held.Contains(key)
               select key,
        ];
    }

    public static IReadOnlyList<string> Typed(IReadOnlyList<Shape> table) =>
    [
        .. from domain in Domain.Others
           from shape in table.DistinctBy(shape => shape.Key)
           where !OverInt.Contains(shape.Terminal)
           select shape.Root + ":" + shape.Text + " of "
               + string.Join(">", Enumerable.Repeat(domain.Name, shape.Operators.Count + 1)),
    ];

    public static IReadOnlyList<string> Cycle(IReadOnlyList<Shape> table) =>
    [
        .. from start in Domain.Cycle
           from shape in table.DistinctBy(shape => shape.Key)
           where shape.Operators.Any(Mapping.Contains)
           let path = Path(start, shape)
           where !OverInt.Contains(shape.Terminal) || path[^1] == Domain.Int
           select shape.Root + ":" + shape.Text + " of " + string.Join(">", path.Select(domain => domain.Name)),
    ];

    private static IEnumerable<string> Extended(string prefix, IEnumerable<OperatorKind> operators) =>
        operators.Select(op => prefix.Length == 0 ? op.ToString() : prefix + "." + op);

    private static List<Domain> Path(Domain start, Shape shape)
    {
        var path = new List<Domain> { start };
        foreach (var op in shape.Operators)
        {
            var step = Mapping.Contains(op) ? 1 : 0;
            path.Add(Domain.Cycle[(Domain.Cycle.ToList().IndexOf(path[^1]) + step) % Domain.Cycle.Count]);
        }

        return path;
    }
}
