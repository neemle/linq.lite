using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class Branches
{
    public const string EmptyFirst = "empty first";

    public const string EmptySecond = "empty second";

    public const string NullSecond = "null second";

    public static readonly Situation[] Sources = [Situation.Empty, Situation.One, Situation.Many];

    private static readonly Dictionary<TerminalEmission, Func<IEnumerable<OperatorKind>, string>> Forms = new()
    {
        { TerminalEmission.FusedToList, Collected },
        { TerminalEmission.FusedToArray, Collected },
        { TerminalEmission.AnyCheapLength, _ => "cheap length" },
        { TerminalEmission.AnyFirstPass, _ => "first pass" },
        { TerminalEmission.FirstFound, _ => "found" },
        { TerminalEmission.FirstOrDefaultFound, _ => "found or default" },
        { TerminalEmission.LastFromEnd, FromEnd },
        { TerminalEmission.LastOrDefaultFromEnd, FromEnd },
        { TerminalEmission.LastAtEnd, _ => "selector on the last element" },
        { TerminalEmission.LastOrDefaultAtEnd, _ => "selector on the last element" },
        { TerminalEmission.LastFullScan, FullScan },
        { TerminalEmission.LastOrDefaultFullScan, FullScan },
        { TerminalEmission.FirstMatch, _ => "first match" },
        { TerminalEmission.FirstOrDefaultMatch, _ => "first match or default" },
        { TerminalEmission.LastMatch, _ => "whole source, last match kept" },
        { TerminalEmission.LastOrDefaultMatch, _ => "whole source, last match or default" },
        { TerminalEmission.SingleElement, _ => "single element" },
        { TerminalEmission.SingleOrDefaultElement, _ => "single element or default" },
        { TerminalEmission.SingleMatch, _ => "single match" },
        { TerminalEmission.SingleOrDefaultMatch, _ => "single match or default" },
        { TerminalEmission.ElementAtIndexed, _ => "element at the index" },
        { TerminalEmission.ElementAtOrDefaultIndexed, _ => "element at the index or default" },
        { TerminalEmission.ElementAtCounted, _ => "element after counting" },
        { TerminalEmission.ElementAtOrDefaultCounted, _ => "element after counting or default" },
        { TerminalEmission.ContainsValue, _ => "contains the value" },
        { TerminalEmission.WindowCount, _ => "count of the window" },
        { TerminalEmission.WindowSingle, _ => "single from the count" },
        { TerminalEmission.WindowSingleOrDefault, _ => "single or default from the count" },
        { TerminalEmission.WindowLastMatch, _ => "from the end of the window" },
        { TerminalEmission.WindowLastOrDefaultMatch, _ => "from the end of the window or default" },
        { TerminalEmission.WindowToList, _ => "copied slice" },
        { TerminalEmission.WindowToArray, _ => "copied slice" },
        { TerminalEmission.WindowContains, _ => "searched slice" },
        { TerminalEmission.MappedWindowCount, _ => "selectors over the window" },
        { TerminalEmission.MappedWindowToList, _ => "filled from the window" },
        { TerminalEmission.MappedWindowToArray, _ => "filled from the window" },
        { TerminalEmission.MappedWindowContains, _ => "searched through the selectors" },
        { TerminalEmission.WrappedCount, _ => "count of the parts" },
        { TerminalEmission.WrappedCountOver, _ => "count of the source and the parts" },
        { TerminalEmission.WrappedSum, _ => "sum of the segments" },
        { TerminalEmission.WrappedToList, _ => "copied parts" },
        { TerminalEmission.WrappedToListCounted, _ => "added after the cheap count" },
        { TerminalEmission.WrappedToListBuffered, _ => "buffered segments" },
        { TerminalEmission.WrappedToListFilled, _ => "filled after the cheap count" },
        { TerminalEmission.WrappedAnyCounted, _ => "cheap count of the parts" },
        { TerminalEmission.WrappedAny, _ => "first of the parts" },
        { TerminalEmission.WrappedFirst, _ => "first of the parts" },
        { TerminalEmission.WrappedFirstOrDefault, _ => "first of the parts or default" },
        { TerminalEmission.WrappedLast, _ => "last of the parts" },
        { TerminalEmission.WrappedLastOrDefault, _ => "last of the parts or default" },
        { TerminalEmission.WrappedElementAt, _ => "element of the part at the index" },
        { TerminalEmission.WrappedElementAtOrDefault, _ => "element of the part at the index or default" },
        { TerminalEmission.WrappedContains, _ => "searched part by part" },
        { TerminalEmission.WrappedToArray, _ => "laid out after the count" },
        { TerminalEmission.WrappedToArrayBuffered, _ => "buffered segments" },
        { TerminalEmission.SkipTakeCount, _ => "count of the source less the skipped" },
        { TerminalEmission.SkipTakeAny, _ => "first of the source at the skip" },
        { TerminalEmission.SkipTakeFirst, _ => "element of the source at the skip" },
        { TerminalEmission.SkipTakeFirstOrDefault, _ => "element of the source at the skip or default" },
        { TerminalEmission.SkipTakeElementAt, _ => "element of the source at the index" },
        { TerminalEmission.SkipTakeElementAtOrDefault, _ => "element of the source at the index or default" },
        { TerminalEmission.SkipTakeLast, _ => "forward to the limit, last kept" },
        { TerminalEmission.SkipTakeLastOrDefault, _ => "forward to the limit, last kept or default" },
        { TerminalEmission.IteratorSelectAny, _ => "selector on the first of the source at the skip" },
        { TerminalEmission.IteratorSelectFirst, _ => "selector on the element of the source at the skip" },
        {
            TerminalEmission.IteratorSelectFirstOrDefault,
            _ => "selector on the element of the source at the skip or default"
        },
        { TerminalEmission.IteratorSelectElementAt, _ => "selector on the element of the source at the index" },
        {
            TerminalEmission.IteratorSelectElementAtOrDefault,
            _ => "selector on the element of the source at the index or default"
        },
        { TerminalEmission.IteratorSelectLast, _ => "forward to the limit, selector on the last kept" },
        { TerminalEmission.IteratorSelectLastOrDefault, _ => "forward to the limit, selector on the last or default" },
        { TerminalEmission.GrownToList, _ => "grown by Add" },
        { TerminalEmission.RootCount, _ => "count of the root call" },
        { TerminalEmission.MappedCount, _ => "selectors over the root call" },
        { TerminalEmission.RepeatToList, _ => "filled with the element" },
        { TerminalEmission.RootSingle, _ => "single of the root call" },
        { TerminalEmission.RootSingleOrDefault, _ => "single of the root call or default" },
        { TerminalEmission.RootLastMatch, _ => "from the end of the root call" },
        { TerminalEmission.RootLastOrDefaultMatch, _ => "from the end of the root call or default" },
        { TerminalEmission.RangeContains, _ => "value inside the bounds" },
        { TerminalEmission.RepeatContains, _ => "value equal to the element" },
        { TerminalEmission.RangeToArray, _ => "filled by vectors" },
        { TerminalEmission.RangeToList, _ => "filled by vectors" },
        { TerminalEmission.RepeatToArray, _ => "filled with the element" },
        { TerminalEmission.RootMin, _ => "the first element" },
        { TerminalEmission.RootMax, _ => "the last element" },
    };

    public static string Terminal(
        UnitState state,
        TerminalKind terminal,
        TerminalEmission emission,
        IEnumerable<OperatorKind> operators,
        Situation source) =>
        state.Name + "." + terminal + " " + Form(emission, operators) + " over " + source;

    public static string Outcome(UnitState state, TerminalKind terminal, bool collapsed) =>
        state.Name + "." + terminal + (collapsed ? " of a collapsed chain" : " of a window that stays");

    public static string Argument(RootKind root, OperatorKind op, bool first) =>
        "null argument of " + op + " at " + (first ? "the first stage" : "a later stage") + " of the " + root + " root";

    public static string NullSource(RootKind root, OperatorKind first) =>
        "null source before the first " + first + " of the " + root + " root";

    public static string Intercepted(ChainFamily family, Shape shape, Situation source) =>
        family + " chain " + shape.Label + " of the " + shape.Root + " root over " + source;

    public static string Operand(RootKind root, RootKind operand, string part) =>
        part + " of Concat over a " + operand + " operand of the " + root + " root";

    public static string Refused(Site site) =>
        "refused chain " + site.Text + " of the " + site.Root + " root: " + site.Refusal
        + (site.Link.Length == 0 ? string.Empty : " at link " + site.Link);

    public static IEnumerable<string> Checked(TerminalKind terminal) =>
        FormSignatures.Of(TerminalForms.Argument(terminal)).Arguments
            .Where(argument => argument.Checked)
            .Select(argument => argument.Name);

    public static string? Nulled(CorpusEntry entry, TerminalKind terminal) =>
        entry.NullsTerminal ? Checked(terminal).FirstOrDefault()
        : entry.NullsResult ? Checked(terminal).Skip(1).FirstOrDefault()
        : null;

    public static string NullTerminal(RootKind root, TerminalKind terminal, int link, string argument) =>
        "null " + argument + " of " + terminal + " at link " + link + " of a chain over the " + root + " root";

    public static string TableNullTerminal(UnitState state, TerminalKind terminal, string argument) =>
        state.Name + "." + terminal + " with a null " + argument;

    public static string NullAt(RootKind root, OperatorKind op, int link) =>
        "null argument of " + op + " at link " + link + " of a chain over the " + root + " root";

    public static string RootThrows(ChainFamily family, Shape shape) =>
        family + " chain " + shape.Label + " of a " + shape.Root + " root that throws";

    public static string TableOverflowTail(UnitState state) => state.Name + ".Sum overflows with elements after it";

    public static string OverflowTail(ChainFamily family, Shape shape) =>
        family + " chain " + shape.Label + " of the " + shape.Root + " root overflows with elements after it";

    private static string Form(TerminalEmission emission, IEnumerable<OperatorKind> operators) =>
        Forms.TryGetValue(emission, out var form) ? form(operators) : "fused";

    private static string Collected(IEnumerable<OperatorKind> operators) =>
        operators.Any(OperatorTraits.Filters) ? "buffered" : "sized";

    private static string FromEnd(IEnumerable<OperatorKind> operators) =>
        Selected(operators) ? "from the end, selector on the hit" : "from the end";

    private static string FullScan(IEnumerable<OperatorKind> operators) =>
        Selected(operators) ? "whole source, selector on the last pass" : "whole source, last pass kept";

    private static bool Selected(IEnumerable<OperatorKind> operators) =>
        operators.TakeLast(1).Any(OperatorTraits.Maps);
}
