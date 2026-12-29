using LinqLite.Emit;
using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

internal static class OracleSpaces
{
    private static readonly TerminalKind[] OverInt = [TerminalKind.Sum, TerminalKind.Min, TerminalKind.Max];

    // Written out, not read from the unit table. Counts and wrappers stand up to three links, Concat once per operand.
    private static readonly OperatorKind[] Delegating = [OperatorKind.Where, OperatorKind.Select];

    private static readonly OperatorKind[] Indexing = [OperatorKind.WhereIndexed, OperatorKind.SelectIndexed];

    private static readonly OperatorKind[] Counted = [OperatorKind.Skip, OperatorKind.Take];

    private static readonly OperatorKind[] Cutting = [.. Counted, OperatorKind.TakeRange];

    private static readonly string[] Wrapping = ["Append", "Prepend", "ConcatArray", "ConcatList"];

    public static IReadOnlySet<OperatorKind> Filtering { get; } =
        new HashSet<OperatorKind> { OperatorKind.Where, OperatorKind.WhereIndexed };

    public static IReadOnlySet<OperatorKind> Mapping { get; } =
        new HashSet<OperatorKind> { OperatorKind.Select, OperatorKind.SelectIndexed };

    public static IReadOnlyList<string> Length(int length, IReadOnlyList<Shape> table)
    {
        var held = table.Select(shape => shape.Key).ToHashSet(StringComparer.Ordinal);
        var delegating = Delegating.Concat(Indexing).Select(op => op.ToString());
        string[] operators = length <= 3
            ? [.. delegating, .. Cutting.Select(op => op.ToString()), .. Wrapping]
            : [.. delegating];
        IEnumerable<string> sequences = [string.Empty];
        for (var position = 0; position < length; position++)
        {
            sequences = sequences.SelectMany(prefix => Extended(prefix, operators)).ToList();
        }

        return
        [
            .. from root in CorpusRoots.All
               from sequence in sequences
               from terminal in TerminalForms.Tabled
               let key = root + ":" + sequence + "." + terminal
               where !held.Contains(key)
               select key,
        ];
    }

    public static IReadOnlyList<string> Reach(int length) =>
    [
        .. from root in CorpusRoots.All
           from operators in Standing(length - 1)
           from terminal in TerminalForms.Tabled
           select root + ":" + string.Join('.', operators) + "." + terminal,
    ];

    // The window stands after Skips, the select after Selects, the window over a select after Selects and a Skip.
    private static IEnumerable<OperatorKind[]> Standing(int length)
    {
        var skips = Enumerable.Repeat(OperatorKind.Skip, length).ToArray();
        var selects = Enumerable.Repeat(OperatorKind.Select, length).ToArray();
        OperatorKind[] cut = [.. selects.Skip(1), OperatorKind.Skip];
        OperatorKind[] windowed = [.. Cutting, OperatorKind.Select, OperatorKind.Where];
        OperatorKind[][] delegated =
        [
            .. windowed.Select(last => Followed(skips, last)),
            .. Cutting.Select(last => Followed(selects, last)),
            .. windowed.Select(last => Followed(cut, last)),
            .. from prefix in Filtered(length)
               from last in Delegating.Concat(Cutting)
               select Followed(prefix, last),
            .. SkipTaking(length),
            .. Enumerating(length),
            .. BehindAnIndex(length),
        ];
        return [.. delegated, .. Indexed(delegated), .. OverAnIndex(length)];
    }

    // An index form follows a count wherever a Where does.
    private static IEnumerable<OperatorKind[]> Indexed(IEnumerable<OperatorKind[]> sequences) =>
        from sequence in sequences
        where sequence[^1] == OperatorKind.Where && sequence[..^1].Any(Counted.Contains)
        from index in Indexing
        select Followed(sequence[..^1], index);

    // An index link over a Skip leaves the sequence of the link, which every link follows. The window under it is
    // another state for each order of the links around the Skip; a Select between the Skip and the link, and a
    // Select of a Where over the sequence, first stand at five links.
    private static IEnumerable<OperatorKind[]> OverAnIndex(int length)
    {
        var wheres = Enumerable.Repeat(OperatorKind.Where, length - 3).ToArray();
        OperatorKind[] selects = [.. Enumerable.Repeat(OperatorKind.Select, length - 2), OperatorKind.Skip];
        OperatorKind[] skipped = [.. wheres, OperatorKind.Skip, OperatorKind.WhereIndexed];
        OperatorKind[][] indexed =
        [
            [OperatorKind.Skip, .. wheres, OperatorKind.Where, OperatorKind.WhereIndexed],
            [.. wheres, OperatorKind.Where, OperatorKind.Skip, OperatorKind.WhereIndexed],
            [.. selects, OperatorKind.WhereIndexed],
            .. Counted.Concat(Delegating).Select(link => Followed(skipped, link)),
        ];
        if (length >= 4)
        {
            indexed =
            [
                .. indexed,
                [.. wheres, OperatorKind.Skip, OperatorKind.Select, OperatorKind.WhereIndexed],
                [OperatorKind.Skip, OperatorKind.WhereIndexed, .. wheres, OperatorKind.Select],
            ];
        }

        return
            from sequence in indexed
            from last in Cutting.Concat(Delegating).Concat(Indexing)
            select Followed(sequence, last);
    }

    // A cut over the sequence of an index link and over a Select of it, then every link after each of the counts.
    private static IEnumerable<OperatorKind[]> BehindAnIndex(int length)
    {
        OperatorKind[] lasts = [.. Cutting, .. Delegating];
        return
        [
            .. from source in Sequences(length)
               from count in Cutting
               select Followed(source, count),
            .. from source in Sequences(length - 1)
               from count in Counted
               from last in lasts
               select Followed(Followed(source, count), last),
        ];
    }

    private static OperatorKind[][] Sequences(int length)
    {
        OperatorKind[] sequence =
            [.. Enumerable.Repeat(OperatorKind.Where, length - 1), OperatorKind.WhereIndexed];
        return [sequence, [.. sequence[1..], OperatorKind.Select]];
    }

    private static IEnumerable<OperatorKind[]> Enumerating(int length)
    {
        OperatorKind[][] sources = [Behind(length), [.. Behind(length - 1), OperatorKind.Select]];
        OperatorKind[][] parts = [Behind(length - 1), Recounted(length)];
        if (length >= 4)
        {
            parts =
            [
                .. parts,
                [.. Behind(length - 2), OperatorKind.Select],
                [OperatorKind.Skip, .. Behind(length - 2)[..^2], OperatorKind.Where, OperatorKind.Select],
            ];
        }

        OperatorKind[] lasts = [.. Cutting, .. Delegating];
        return
        [
            .. from source in sources
               from count in Cutting
               select Followed(source, count),
            .. from part in parts
               from count in Counted
               from last in lasts
               select Followed(Followed(part, count), last),
        ];
    }

    private static OperatorKind[] Behind(int length) =>
    [
        .. Enumerable.Repeat(OperatorKind.Where, length - 2), OperatorKind.Select, OperatorKind.Where,
    ];

    private static OperatorKind[] Recounted(int length) =>
    [
        .. Enumerable.Repeat(OperatorKind.Where, length - 3), OperatorKind.Skip, OperatorKind.Where,
    ];

    private static IEnumerable<OperatorKind[]> SkipTaking(int length)
    {
        var wheres = Enumerable.Repeat(OperatorKind.Where, length).ToArray();
        OperatorKind[][] sources = [wheres, [.. wheres[..^1], OperatorKind.Select]];
        OperatorKind[][] parts = [wheres[..^1], [.. wheres[..^2], OperatorKind.Select]];
        OperatorKind[] filtered = [.. wheres[..^2], OperatorKind.Skip, OperatorKind.Where];
        OperatorKind[] glued = [.. wheres[..^2], OperatorKind.Skip, OperatorKind.Select];
        OperatorKind[][] after = length < 4
            ? [filtered, glued]
            : [
                filtered,
                glued,
                [.. wheres[..^3], OperatorKind.Skip, OperatorKind.Where, OperatorKind.Select],
                [.. wheres[..^3], OperatorKind.Skip, OperatorKind.Select, OperatorKind.Where],
            ];
        OperatorKind[] lasts = [.. Cutting, .. Delegating];
        return
        [
            .. from source in sources
               from count in Cutting
               select Followed(source, count),
            .. from part in parts
               from count in Counted
               from last in lasts
               select Followed(Followed(part, count), last),
            .. from prefix in after
               from last in Delegating.Concat(Cutting)
               select Followed(prefix, last),
        ];
    }

    private static OperatorKind[] Followed(OperatorKind[] prefix, OperatorKind last) => [.. prefix, last];

    // The states a Where opens over a window: where and where-select over the window and over the window over a
    // select, and where over a where-select. The last two first stand at four links.
    private static IEnumerable<OperatorKind[]> Filtered(int length)
    {
        OperatorKind[] wheres = [OperatorKind.Skip, .. Enumerable.Repeat(OperatorKind.Where, length - 1)];
        OperatorKind[] selects = [.. Enumerable.Repeat(OperatorKind.Select, length - 2), OperatorKind.Skip];
        yield return wheres;
        yield return [.. wheres[..^1], OperatorKind.Select];
        yield return [.. selects, OperatorKind.Where];
        if (length < 4)
        {
            yield break;
        }

        yield return [.. selects[1..], OperatorKind.Where, OperatorKind.Select];
        yield return [.. wheres[..^2], OperatorKind.Select, OperatorKind.Where];
    }

    public static IReadOnlyList<string> Typed(IReadOnlyList<Shape> table) =>
    [
        .. from domain in Domain.Others
           from shape in table.DistinctBy(shape => shape.Key)
           where !OverInt.Contains(shape.Terminal) && (!Wraps(shape) || shape.Operators.Count == 1)
           select shape.Root + ":" + shape.Text + " of "
               + string.Join(">", Enumerable.Repeat(domain.Name, shape.Operators.Count + 1)),
    ];

    public static IReadOnlyList<string> Cycle(IReadOnlyList<Shape> table) =>
    [
        .. from start in Domain.Cycle
           from shape in table.DistinctBy(shape => shape.Key)
           where shape.Operators.Any(Mapping.Contains)
               && (!Wraps(shape) || (start == Domain.Int && shape.Operators.Count <= 2))
           let path = Path(start, shape)
           where !OverInt.Contains(shape.Terminal) || path[^1] == Domain.Int
           select shape.Root + ":" + shape.Text + " of " + string.Join(">", path.Select(domain => domain.Name)),
    ];

    private static bool Wraps(Shape shape) => shape.Operators
        .Any(op => op is OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat);

    private static IEnumerable<string> Extended(string prefix, IEnumerable<string> operators) =>
        operators.Select(op => prefix.Length == 0 ? op : prefix + "." + op);

    private static List<Domain> Path(Domain start, Shape shape)
    {
        var path = new List<Domain> { start };
        foreach (var step in shape.Operators.Select(op => Mapping.Contains(op) ? 1 : 0))
        {
            path.Add(Domain.Cycle[(Domain.Cycle.ToList().IndexOf(path[^1]) + step) % Domain.Cycle.Count]);
        }

        return path;
    }
}
