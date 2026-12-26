using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// One state per row of the Table space: flat, windows, skip-takes, selects over them, where states, and wrappers.
internal static class TableStates
{
    public static IReadOnlyList<UnitState> All { get; } =
        [.. Written().DistinctBy(state => (Root(state), state.Row))];

    private static IEnumerable<UnitState> Written() =>
    [
        .. UnitTable.States,
        UnitTable.ArrayRoot.Next(OperatorKind.Skip)!,
        UnitTable.ListRoot.Next(OperatorKind.Skip)!,
        UnitTable.ArraySelect.Next(OperatorKind.Skip)!,
        UnitTable.ListSelect.Next(OperatorKind.Skip)!,
        .. Filtered(UnitTable.ArrayRoot.Next(OperatorKind.Skip)!),
        .. Filtered(UnitTable.ListRoot.Next(OperatorKind.Skip)!),
        .. Filtered(UnitTable.ArraySelect.Next(OperatorKind.Skip)!),
        .. Filtered(UnitTable.ListSelect.Next(OperatorKind.Skip)!),
        .. Nested(UnitTable.ArrayRoot.Next(OperatorKind.Skip)!),
        .. Nested(UnitTable.ListRoot.Next(OperatorKind.Skip)!),
        .. SkipTakes(UnitTable.ArrayWhere),
        .. SkipTakes(UnitTable.ListWhere),
        .. SkipTakes(UnitTable.ArrayWhereSelect),
        .. SkipTakes(UnitTable.ListWhereSelect),
        .. Filtered(UnitTable.ArrayWhere.Next(OperatorKind.Skip)!),
        .. Filtered(UnitTable.ListWhere.Next(OperatorKind.Skip)!),
        .. SkipTakes(UnitTable.ArrayIEnumerableWhere),
        .. SkipTakes(UnitTable.ListIEnumerableWhere),
        .. SkipTakes(UnitTable.ArrayIEnumerableWhereSelect),
        .. SkipTakes(UnitTable.ListIEnumerableWhereSelect),
        .. Behind(UnitTable.ArrayRoot.Next(OperatorKind.WhereIndexed)!),
        .. Behind(UnitTable.ListRoot.Next(OperatorKind.WhereIndexed)!),
        .. Taken(UnitTable.ArrayRoot.Next(OperatorKind.Skip)!),
        .. Taken(UnitTable.ListRoot.Next(OperatorKind.Skip)!),
        .. Taken(UnitTable.ArraySelect.Next(OperatorKind.Skip)!),
        .. Taken(UnitTable.ListSelect.Next(OperatorKind.Skip)!),
        .. Taken(UnitTable.ArrayWhere.Next(OperatorKind.Skip)!),
        .. Taken(UnitTable.ListWhere.Next(OperatorKind.Skip)!),
        .. Selected(UnitTable.ArrayWhere),
        .. Selected(UnitTable.ListWhere),
        .. Selected(UnitTable.ArrayWhereSelect),
        .. Selected(UnitTable.ListWhereSelect),
        .. Wrappers(UnitTable.ArrayRoot),
        .. Wrappers(UnitTable.ListRoot),
        .. Items(UnitTable.ArrayRoot).Concat(Operands(UnitTable.ArrayRoot)).SelectMany(SkipTakes),
        .. Items(UnitTable.ListRoot).Concat(Operands(UnitTable.ListRoot)).SelectMany(SkipTakes),
        .. Sources.SelectMany(source => Items(source).Concat(Operands(source))),
        .. Items(UnitTable.ArrayRoot).Concat(Operands(UnitTable.ArrayRoot)).SelectMany(Mapped),
        .. Items(UnitTable.ListRoot).Concat(Operands(UnitTable.ListRoot)).SelectMany(Mapped),
        .. Indexed(UnitTable.ArrayRoot),
        .. Indexed(UnitTable.ListRoot),
    ];

    // The iterator sources a wrapper is tabled over: one of each class it tells apart.
    private static IEnumerable<UnitState> Sources =>
    [
        UnitTable.ArrayWhere, UnitTable.ListWhere, UnitTable.ArraySelect, UnitTable.ListSelect,
        UnitTable.ArrayRoot.Next(OperatorKind.Skip)!, UnitTable.ListRoot.Next(OperatorKind.Skip)!,
    ];

    public static int Cells => All.Sum(state =>
        Enum.GetValues<OperatorKind>().Where(op => state.Next(op) is not null)
            .Sum(op => op == OperatorKind.Concat || Concatenates(state) ? 2 : 1)
        + (TerminalForms.Tabled.Count(terminal => state.Answer(terminal) is not null)
            * (Concatenates(state) ? 2 : 1)));

    private static bool Concatenates(UnitState state) =>
        state.Kind is UnitKind.Concat2 or UnitKind.ConcatN || (state.Source is { } source && Concatenates(source));

    private static RootKind Root(UnitState state) => state.Source is { } source ? Root(source)
        : state.Name.StartsWith("Array", StringComparison.Ordinal) ? RootKind.Array
        : RootKind.List;

    private static IEnumerable<UnitState> Wrappers(UnitState root) =>
    [
        .. Items(root),
        .. Operands(root),
        .. Items(root.Next(OperatorKind.Concat)!),
        .. Operands(root.Next(OperatorKind.Append)!),
    ];

    // An index form over each structural source, and what stands behind the first of them.
    private static IEnumerable<UnitState> Indexed(UnitState root)
    {
        var skipped = root.Next(OperatorKind.Where)!.Next(OperatorKind.Skip)!;
        UnitState[] sources =
        [
            root.Next(OperatorKind.Skip)!, root.Next(OperatorKind.Select)!.Next(OperatorKind.Skip)!, skipped,
            skipped.Next(OperatorKind.Select)!, root.Next(OperatorKind.Append)!,
            root.Next(OperatorKind.Append)!.Next(OperatorKind.Append)!, .. Operands(root),
        ];
        UnitState[] opaque = [.. sources.Select(source => source.Next(OperatorKind.WhereIndexed)!)];
        return opaque.Append(opaque[0].Next(OperatorKind.Select)!)
            .Concat(Filtered(opaque[0])).Concat(SkipTakes(opaque[0]));
    }

    private static UnitState[] Items(UnitState source) =>
    [
        source.Next(OperatorKind.Append)!, source.Next(OperatorKind.Prepend)!,
        source.Next(OperatorKind.Append)!.Next(OperatorKind.Prepend)!,
    ];

    private static UnitState[] Operands(UnitState source) =>
        [source.Next(OperatorKind.Concat)!, source.Next(OperatorKind.Concat)!.Next(OperatorKind.Concat)!];

    private static UnitState[] SkipTakes(UnitState source) =>
        [source.Next(OperatorKind.Skip)!, source.Next(OperatorKind.Take)!];

    private static UnitState[] Behind(UnitState sequence) =>
        [.. SkipTakes(sequence), .. SkipTakes(sequence.Next(OperatorKind.Select)!)];

    private static IEnumerable<UnitState> Taken(UnitState source) =>
        from opened in Filtered(source)
        from part in SkipTakes(opened)
        from state in Filtered(part).Prepend(part)
        select state;

    private static IEnumerable<UnitState> Selected(UnitState source) =>
        from part in SkipTakes(source)
        let glued = part.Next(OperatorKind.Select)!
        from state in Filtered(glued).Prepend(glued)
        select state;

    private static UnitState[] Filtered(UnitState window)
    {
        var where = window.Next(OperatorKind.Where)!;
        return [where, where.Next(OperatorKind.Select)!];
    }

    private static IEnumerable<UnitState> Mapped(UnitState wrapper) =>
        Filtered(wrapper).Prepend(wrapper.Next(OperatorKind.Select)!);

    private static UnitState[] Nested(UnitState window) => Filtered(Filtered(window)[1]);
}
