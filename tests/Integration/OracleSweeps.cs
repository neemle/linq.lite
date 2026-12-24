using LinqLite.Emit;
using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

// Reads a record run by run, and derives the argument tuples that its runs were made with.
internal static class OracleSweeps
{
    private const string Concat = nameof(OperatorKind.Concat);

    private const int NullOperand = 3;

    public static IReadOnlyList<OracleSweep> Of(string record)
    {
        var fields = record.Split('\t');
        var outcomes = fields[1].Split('|');
        var sections = fields[2].Split('#');
        var calls = sections.Length > 1 ? sections[1..] : sections;
        return [.. outcomes.Zip(calls, (outcome, run) => new OracleSweep(outcome, run.Trim()))];
    }

    public static CorpusEntry Entry(string name) => Corpus.Entries.Single(entry => entry.Name == name);

    // The count tuples of a family row id, such as Length3.Array.Skip.Where.Take.ToList.n5, in the order of its runs.
    public static IReadOnlyList<IReadOnlyList<int>> Tuples(string id)
    {
        var parts = id.Split('.');
        var root = Enum.Parse<RootKind>(parts[1]);
        var shape = new Shape(root, Links(parts), Enum.Parse<TerminalKind>(parts[^2]), Operands: Operands(parts));
        return ArgumentSlots.Tuples(shape, Entry(parts[^1]));
    }

    // For each run of a counted row, the elements that its Skip, Take, Append, Prepend and Concat leave; Select keeps
    // their number. A null operand raises at its Concat, so it leaves none to that link and to every later one.
    public static IReadOnlyList<int> Left(string id, int runs)
    {
        var counted = Links(id.Split('.')).Where(ArgumentSlots.Holds).ToList();
        return [.. Arguments(id, runs).Select(counts => Sizes(Length(id), counted, counts)[^1])];
    }

    // For each run, whether a Skip or the start of a range passes the end of what is there ahead of the first Append or
    // Prepend, with nothing but Skip and Take before that item.
    public static IReadOnlyList<bool> SkipsPastTheEndBeforeAnItem(string id, int runs)
    {
        var links = Links(id.Split('.'));
        var item = links.FindIndex(op => op is OperatorKind.Append or OperatorKind.Prepend);
        var before = links.Take(Math.Max(item, 0)).ToList();
        if (item < 0 || !before.All(ArgumentSlots.Counts))
        {
            return new bool[runs];
        }

        return [.. Arguments(id, runs).Select(counts => Overruns(before, counts, Sizes(Length(id), before, counts)))];
    }

    private static bool Overruns(List<OperatorKind> links, IReadOnlyList<int> counts, List<int> sizes) =>
        Enumerable.Range(0, links.Count)
            .Any(link => Skipped(links[link], counts[link]) > sizes[link]);

    // A range that is empty or counts from the end leaves no window that begins behind the source.
    private static int Skipped(OperatorKind op, int count) =>
        op == OperatorKind.Skip ? count
        : op == OperatorKind.TakeRange ? Begun(SlotValues.Cut(count))
        : 0;

    private static int Begun(Range range) =>
        range.Start.IsFromEnd || range.End.IsFromEnd || range.Start.Value >= range.End.Value ? 0 : range.Start.Value;

    private static int Length(string id) => Entry(id.Split('.')[^1]).Values?.Count ?? 0;

    private static IEnumerable<IReadOnlyList<int>> Arguments(string id, int runs)
    {
        var tuples = Tuples(id);
        return Enumerable.Range(0, runs).Select(run => tuples[run * tuples.Count / runs]);
    }

    private static List<OperatorKind> Links(string[] parts) =>
    [
        .. parts[2..^2]
            .Select(part => part.StartsWith(Concat, StringComparison.Ordinal) ? Concat : part)
            .Where(part => Enum.TryParse<OperatorKind>(part, out _))
            .Select(Enum.Parse<OperatorKind>),
    ];

    private static List<RootKind> Operands(string[] parts) =>
    [
        .. parts[2..^2].Where(part => part.StartsWith(Concat, StringComparison.Ordinal))
            .Select(part => Enum.Parse<RootKind>(part[Concat.Length..])),
    ];

    private static IEnumerable<int> Joined(IEnumerable<int> elements, int length, int operand) => operand switch
    {
        4 => elements.Concat(Enumerable.Repeat(0, length)),
        _ => elements.Concat(Enumerable.Repeat(0, operand == 2 ? 3 : operand)),
    };

    // The number of elements ahead of each link with an argument, and after the last one.
    private static List<int> Sizes(int length, List<OperatorKind> counted, IReadOnlyList<int> counts)
    {
        var elements = Enumerable.Range(0, length);
        List<int> sizes = [length];
        for (var link = 0; link < counted.Count; link++)
        {
            if (counted[link] == OperatorKind.Concat && counts[link] == NullOperand)
            {
                sizes.AddRange(Enumerable.Repeat(0, counted.Count - link));
                break;
            }

            elements = counted[link] switch
            {
                OperatorKind.Skip => elements.Skip(counts[link]),
                OperatorKind.Take => elements.Take(counts[link]),
                OperatorKind.TakeRange => elements.Take(SlotValues.Cut(counts[link])),
                OperatorKind.Append => elements.Append(0),
                OperatorKind.Prepend => elements.Prepend(0),
                OperatorKind.Concat => Joined(elements, length, counts[link]),
                _ => throw new NotSupportedException("No size for " + counted[link]),
            };
            sizes.Add(elements.Count());
        }

        return sizes;
    }
}
