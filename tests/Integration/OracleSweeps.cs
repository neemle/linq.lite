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

    // For each run, whether a Range or a Repeat operand raises for its count before the chain reaches the link that
    // refuses the entry's null: the arguments of a link are built before its call, after the calls ahead of it.
    public static IReadOnlyList<bool> RefusesACount(string id, int runs)
    {
        var parts = id.Split('.');
        var operands = Operands(parts);
        if (!operands.Exists(RootTraits.Generated))
        {
            return new bool[runs];
        }

        var links = Links(parts);
        var refusing = NullRefusingLink(links, parts[^1]);
        var joins = Enumerable.Range(0, links.Count)
            .Where(link => links[link] == OperatorKind.Concat)
            .Select((link, operand) => (Link: link, Kind: operands[operand],
                Slot: links.Take(link).Count(ArgumentSlots.Holds)))
            .Where(join => join.Link <= refusing)
            .ToList();
        return [.. Arguments(id, runs).Select(arguments => RaisesFirst(joins, arguments))];
    }

    // The links are called in order, so the first operand that raises, for its count or as a null one, decides.
    private static bool RaisesFirst(List<(int Link, RootKind Kind, int Slot)> joins, IReadOnlyList<int> arguments)
    {
        foreach (var join in joins)
        {
            if (RootTraits.Generated(join.Kind) ? arguments[join.Slot] < 0 : arguments[join.Slot] == NullOperand)
            {
                return RootTraits.Generated(join.Kind);
            }
        }

        return false;
    }

    // A null source is refused by the first link, a null lambda by its own link, and everything else by no link.
    private static int NullRefusingLink(List<OperatorKind> links, string entry)
    {
        var refusing = entry switch
        {
            "nullSource" => 0,
            "nullPredicate" => links.FindIndex(OperatorTraits.Filters),
            "nullSelector" => links.FindIndex(op => op is OperatorKind.Select or OperatorKind.SelectIndexed),
            _ => -1,
        };
        return refusing < 0 ? links.Count : refusing;
    }

    // For each run of a ToArray row, whether it copies a list slice that a Skip has taken past the end of its list.
    public static IReadOnlyList<bool> CopiesPastTheEnd(string id, int runs)
    {
        var parts = id.Split('.');
        var links = Links(parts);
        var operands = Operands(parts);
        var source = HeldSequence.Source(Enum.Parse<RootKind>(parts[1]), Length(id));
        return [.. Arguments(id, runs).Select(arguments => Held(source, links, operands, arguments).CopyThrows)];
    }

    // For each run, whether a Count row runs no Select's lambda because a Concat behind the last Select asks its first
    // sequence for a cheap count, which a Select over an array or a list gives without running. A Where or an index
    // form gives none, a Take behind the Concat enumerates it, and an empty array operand hands the first sequence on
    // to Count itself.
    public static IReadOnlyList<bool> CountsWithoutSelectors(string id, int runs)
    {
        var parts = id.Split('.');
        var links = Links(parts);
        var selected = links.LastIndexOf(OperatorKind.Select);
        var behind = Math.Max(selected, links.FindLastIndex(op => OperatorTraits.Cuts(op, OperatorKind.Take)));
        if (parts[^2] != nameof(TerminalKind.Count) || selected < 0 || links.Exists(Enumerates)
            || links.LastIndexOf(OperatorKind.Concat) <= behind)
        {
            return new bool[runs];
        }

        var operands = Operands(parts);
        return [.. Arguments(id, runs).Select(arguments => Enumerable.Range(behind + 1, links.Count - behind - 1)
            .Any(link => links[link] == OperatorKind.Concat && !EmptyArray(links, operands, arguments, link))
            && !RangedFromTheEnd(links, arguments))];
    }

    // Take(Range) with a bound from the end is an iterator with no cheap count, so Count walks it and its Selects.
    private static bool RangedFromTheEnd(List<OperatorKind> links, IReadOnlyList<int> arguments) =>
        Enumerable.Range(0, links.Count)
            .Where(link => links[link] == OperatorKind.TakeRange)
            .Select(link => SlotValues.Cut(arguments[links.Take(link).Count(ArgumentSlots.Holds)]))
            .Any(range => range.Start.IsFromEnd || range.End.IsFromEnd);

    private static bool Enumerates(OperatorKind op) => OperatorTraits.Filters(op) || OperatorTraits.Indexed(op);

    private static bool EmptyArray(
        List<OperatorKind> links,
        List<RootKind> operands,
        IReadOnlyList<int> arguments,
        int link)
    {
        var before = links.Take(link).ToList();
        var operand = operands[before.Count(op => op == OperatorKind.Concat)];
        // Range and Repeat answer a count of zero with the empty array.
        return (operand == RootKind.Array || RootTraits.Generated(operand))
            && arguments[before.Count(ArgumentSlots.Holds)] == 0;
    }

    // A null operand raises at its Concat, so nothing is converted.
    private static HeldSequence Held(
        HeldSequence source,
        List<OperatorKind> links,
        List<RootKind> operands,
        IReadOnlyList<int> arguments)
    {
        var held = source;
        var slot = 0;
        var joined = 0;
        foreach (var link in links)
        {
            var argument = ArgumentSlots.Holds(link) ? arguments[slot++] : 0;
            var operand = source;
            if (link == OperatorKind.Concat)
            {
                if (argument == NullOperand)
                {
                    return source;
                }

                operand = HeldSequence.Source(operands[joined++], OperandSize(argument, source.Length));
            }

            held = held.After(link, argument, operand);
        }

        return held;
    }

    // The operands in the order of their index: empty, one element, three, a null, and the source itself.
    private static int OperandSize(int operand, int length) => operand switch
    {
        4 => length,
        2 => 3,
        _ => operand,
    };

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

    private static IEnumerable<int> Joined(IEnumerable<int> elements, int length, int operand) =>
        elements.Concat(Enumerable.Repeat(0, OperandSize(operand, length)));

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
