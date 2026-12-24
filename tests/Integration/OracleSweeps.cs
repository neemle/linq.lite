using LinqLite.Emit;
using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

// Reads a record run by run, and derives the count tuples that its runs were made with.
internal static class OracleSweeps
{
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
        var shape = new Shape(root, Links(parts), Enum.Parse<TerminalKind>(parts[^2]));
        return ArgumentSlots.Tuples(shape, Entry(parts[^1]));
    }

    // For each run of a counted row, the elements that its Skip and Take leave; Select keeps their number.
    public static IReadOnlyList<int> Left(string id, int runs)
    {
        var parts = id.Split('.');
        var counted = Links(parts).Where(ArgumentSlots.Holds).ToList();
        var length = Entry(parts[^1]).Values?.Count ?? 0;
        var tuples = Tuples(id);
        return [.. Enumerable.Range(0, runs).Select(run => Left(length, counted, tuples[run * tuples.Count / runs]))];
    }

    private static List<OperatorKind> Links(string[] parts) =>
    [
        .. parts[2..^2]
            .Where(part => Enum.TryParse<OperatorKind>(part, out _))
            .Select(Enum.Parse<OperatorKind>),
    ];

    private static int Left(int length, List<OperatorKind> counted, IReadOnlyList<int> counts)
    {
        var elements = Enumerable.Range(0, length);
        for (var link = 0; link < counted.Count; link++)
        {
            elements = counted[link] == OperatorKind.Skip
                ? elements.Skip(counts[link])
                : elements.Take(counts[link]);
        }

        return elements.Count();
    }
}
