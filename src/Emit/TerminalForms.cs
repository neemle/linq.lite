using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer.Model;
using Form = (
    string Method,
    LinqLite.Emit.TerminalArgumentForm Argument,
    LinqLite.Emit.ResultForm Result,
    LinqLite.Emit.TerminalTraits Traits);

namespace LinqLite.Emit;

public static class TerminalForms
{
    private const TerminalArgumentForm None = TerminalArgumentForm.None;

    private const TerminalArgumentForm Predicate = TerminalArgumentForm.Predicate;

    private const TerminalArgumentForm Index = TerminalArgumentForm.Index;

    private const TerminalArgumentForm Value = TerminalArgumentForm.Value;

    private const TerminalArgumentForm Fold = TerminalArgumentForm.Fold;

    private const TerminalArgumentForm SeededFold = TerminalArgumentForm.SeededFold;

    private const TerminalArgumentForm SelectedFold = TerminalArgumentForm.SelectedFold;

    private const TerminalArgumentForm Keyed = TerminalArgumentForm.KeySelector;

    private const TerminalArgumentForm KeyedElements = TerminalArgumentForm.ElementSelectors;

    private const TerminalTraits Plain = TerminalTraits.None;

    private const TerminalTraits Alone = TerminalTraits.Only;

    private const TerminalTraits Failing = TerminalTraits.Raises;

    private const TerminalTraits Integer = TerminalTraits.IntSource;

    private const TerminalTraits Smaller = TerminalTraits.KeepsSmaller;

    private const TerminalTraits Calling = TerminalTraits.OwnFrame;

    private const TerminalTraits Folding = TerminalTraits.Folds | TerminalTraits.OwnFrame;

    private const TerminalTraits Extreme =
        TerminalTraits.IntSource | TerminalTraits.Raises | TerminalTraits.WrittenText | TerminalTraits.SpanRaise;

    private const TerminalTraits Unseeded = Folding | TerminalTraits.Raises | TerminalTraits.WrittenText;

    private static readonly Dictionary<TerminalKind, Form> Rows = new()
    {
        { TerminalKind.Count, ("Count", None, ResultForm.Int, Plain) },
        { TerminalKind.Sum, ("Sum", None, ResultForm.Int, Integer) },
        { TerminalKind.ToList, ("ToList", None, ResultForm.List, Plain) },
        { TerminalKind.CountPredicate, ("Count", Predicate, ResultForm.Int, Calling) },
        { TerminalKind.AnyPredicate, ("Any", Predicate, ResultForm.Bool, Calling) },
        { TerminalKind.AllPredicate, ("All", Predicate, ResultForm.Bool, Calling) },
        { TerminalKind.Any, ("Any", None, ResultForm.Bool, Plain) },
        { TerminalKind.First, ("First", None, ResultForm.Element, Failing) },
        { TerminalKind.FirstOrDefault, ("FirstOrDefault", None, ResultForm.ElementOrDefault, Plain) },
        { TerminalKind.Last, ("Last", None, ResultForm.Element, Failing) },
        { TerminalKind.LastOrDefault, ("LastOrDefault", None, ResultForm.ElementOrDefault, Plain) },
        { TerminalKind.FirstPredicate, ("First", Predicate, ResultForm.Element, Failing) },
        {
            TerminalKind.FirstOrDefaultPredicate,
            ("FirstOrDefault", Predicate, ResultForm.ElementOrDefault, Plain)
        },
        { TerminalKind.LastPredicate, ("Last", Predicate, ResultForm.Element, Failing) },
        {
            TerminalKind.LastOrDefaultPredicate,
            ("LastOrDefault", Predicate, ResultForm.ElementOrDefault, Plain)
        },
        { TerminalKind.Single, ("Single", None, ResultForm.Element, Alone | Failing) },
        { TerminalKind.SingleOrDefault, ("SingleOrDefault", None, ResultForm.ElementOrDefault, Alone) },
        { TerminalKind.SinglePredicate, ("Single", Predicate, ResultForm.Element, Alone | Failing) },
        {
            TerminalKind.SingleOrDefaultPredicate,
            ("SingleOrDefault", Predicate, ResultForm.ElementOrDefault, Alone)
        },
        { TerminalKind.ElementAt, ("ElementAt", Index, ResultForm.Element, Plain) },
        { TerminalKind.ElementAtOrDefault, ("ElementAtOrDefault", Index, ResultForm.ElementOrDefault, Plain) },
        { TerminalKind.Contains, ("Contains", Value, ResultForm.Bool, Plain) },
        { TerminalKind.ToArray, ("ToArray", None, ResultForm.Array, Plain) },
        { TerminalKind.Min, ("Min", None, ResultForm.Int, Extreme | Smaller) },
        { TerminalKind.Max, ("Max", None, ResultForm.Int, Extreme) },
        { TerminalKind.Aggregate, ("Aggregate", Fold, ResultForm.Element, Unseeded) },
        { TerminalKind.AggregateSeed, ("Aggregate", SeededFold, ResultForm.Accumulator, Folding) },
        { TerminalKind.AggregateSelector, ("Aggregate", SelectedFold, ResultForm.Selected, Folding) },
        { TerminalKind.ToHashSet, ("ToHashSet", None, ResultForm.Set, Plain) },
        { TerminalKind.ToDictionary, ("ToDictionary", Keyed, ResultForm.Dictionary, Plain) },
        { TerminalKind.ToDictionaryElements, ("ToDictionary", KeyedElements, ResultForm.Dictionary, Plain) },
        { TerminalKind.SequenceEqual, ("SequenceEqual", TerminalArgumentForm.Second, ResultForm.Bool, Plain) },
    };

    private static readonly Dictionary<TerminalArgumentForm, Dictionary<string, TerminalKind>> Maps =
        Enum.GetValues<TerminalArgumentForm>().ToDictionary(form => form, Named);

    public static IEnumerable<string> Methods =>
        Maps.Values.SelectMany(map => map.Keys).Distinct(StringComparer.Ordinal);

    public static TerminalArgumentForm Argument(TerminalKind kind) => Row(kind).Argument;

    // ElementAt and ElementAtOrDefault over a System.Index: the same terminals, the position read from the value.
    public static bool CountsFromEnd(Terminal terminal) =>
        Argument(terminal.Kind) == Index
        && terminal.Arguments.Length == 1
        && IsIndexValue(terminal.Arguments[0].TypeText);

    public static bool IsIndexValue(string type) => type is "global::System.Index" or "System.Index";

    // A default value or a comparer makes an overload the same terminal with one argument more, the last one.
    public static TerminalArgument? Trailing(Terminal terminal) =>
        (TakesFallback(terminal.Kind) || TakesComparer(terminal.Kind))
        && terminal.Arguments.Length > Declared(terminal)
            ? terminal.Arguments[terminal.Arguments.Length - 1]
            : null;

    public static TerminalArgument? Fallback(Terminal terminal) =>
        TakesFallback(terminal.Kind) ? Trailing(terminal) : null;

    public static TerminalArgument? Comparer(Terminal terminal) =>
        TakesComparer(terminal.Kind) ? Trailing(terminal) : null;

    public static bool TakesFallback(TerminalKind kind) => Row(kind).Result == ResultForm.ElementOrDefault;

    public static bool TakesComparer(TerminalKind kind) => Builds(kind);

    public static string TrailingType(TerminalKind kind, string last, string key) => TakesFallback(kind)
        ? last
        : "global::System.Collections.Generic.IEqualityComparer<" + (Keys(kind) ? key : last) + ">?";

    // The terminals whose source System.Linq hands to a collection it builds or compares with.
    public static bool Builds(TerminalKind kind) =>
        Row(kind).Result == ResultForm.Set || Keys(kind) || Argument(kind) == TerminalArgumentForm.Second;

    public static bool Keys(TerminalKind kind) => Row(kind).Result == ResultForm.Dictionary;

    // The arguments a terminal calls or compares with, without a default value or a comparer.
    public static IEnumerable<TerminalArgument> Applied(Terminal terminal) =>
        terminal.Arguments.Take(Declared(terminal));

    // A dictionary of KeyValuePair or tuple elements names no selector: the element is its own key and value.
    public static bool TakesPairs(Terminal terminal) =>
        Keys(terminal.Kind)
        && terminal.SourceElement is not null
        && (terminal.Arguments.Length == 0 || terminal.Arguments[0].Name == "comparer");

    public static bool TakesKeyValuePairs(Terminal terminal) => TakesPairs(terminal)
        && terminal.SourceElement!.StartsWith(
            "global::System.Collections.Generic.KeyValuePair<", StringComparison.Ordinal);

    // The terminal's own lambda sees every element, and it may change a list that is walked.
    internal static bool CallsLambda(TerminalKind kind) => TakesPredicate(kind) || Folds(kind) || Builds(kind);

    public static bool TakesPredicate(TerminalKind kind) => Argument(kind) == Predicate;

    public static bool ReturnsBool(TerminalKind kind) => Row(kind).Result == ResultForm.Bool;

    public static string Method(TerminalKind kind) => Row(kind).Method;

    public static bool TryForm(TerminalArgumentForm form, string method, out TerminalKind kind) =>
        Maps[form].TryGetValue(method, out kind);

    public static bool ReturnsElement(TerminalKind kind) =>
        Row(kind).Result is ResultForm.Element or ResultForm.ElementOrDefault;

    internal static ResultForm Result(TerminalKind kind) => Row(kind).Result;

    internal static bool Only(TerminalKind kind) => Row(kind).Traits.HasFlag(TerminalTraits.Only);

    internal static bool Raises(TerminalKind kind) => Row(kind).Traits.HasFlag(TerminalTraits.Raises);

    public static bool OverInt(TerminalKind kind) => Row(kind).Traits.HasFlag(TerminalTraits.IntSource);

    public static bool Folds(TerminalKind kind) => Row(kind).Traits.HasFlag(TerminalTraits.Folds);

    public static bool SpellsSource(TerminalKind kind) => Argument(kind) == Value || Folds(kind) || Keys(kind);

    internal static bool WrittenText(TerminalKind kind) => Row(kind).Traits.HasFlag(TerminalTraits.WrittenText);

    internal static bool SpanRaise(TerminalKind kind) => Row(kind).Traits.HasFlag(TerminalTraits.SpanRaise);

    public static bool OwnFrame(TerminalKind kind) => Row(kind).Traits.HasFlag(TerminalTraits.OwnFrame);

    internal static CsOperator Replacing(TerminalKind kind) =>
        Row(kind).Traits.HasFlag(TerminalTraits.KeepsSmaller) ? CsOperator.LessThan : CsOperator.GreaterThan;

    public static string ResultType(TerminalKind kind, string last) => Row(kind).Result switch
    {
        ResultForm.List => "global::System.Collections.Generic.List<" + last + ">",
        ResultForm.Array => last + "[]",
        ResultForm.Bool => "bool",
        ResultForm.Element => last,
        ResultForm.ElementOrDefault => last + "?",
        ResultForm.Set => "global::System.Collections.Generic.HashSet<" + last + ">",
        ResultForm.Dictionary => DictionaryType(kind, last),
        ResultForm.Accumulator => FormSignatures.Accumulated,
        ResultForm.Selected => FormSignatures.Selected,
        _ => "int",
    };

    private static string DictionaryType(TerminalKind kind, string last) =>
        "global::System.Collections.Generic.Dictionary<" + FormSignatures.Accumulated + ", "
        + (Argument(kind) == Keyed ? last : FormSignatures.Selected) + ">";

    internal static bool InterfaceNamesElement(TerminalKind kind) =>
        Row(kind).Result is ResultForm.List or ResultForm.Array
        || Builds(kind)
        || ReturnsElement(kind)
        || Folds(kind)
        || Argument(kind) is Predicate or Value;

    internal static int Declared(Terminal terminal) =>
        TakesPairs(terminal) ? 0 : FormSignatures.Of(Argument(terminal.Kind)).Arguments.Count;

    private static Form Row(TerminalKind kind) =>
        Rows.TryGetValue(kind, out var row) ? row : (kind.ToString(), None, ResultForm.Int, Plain);

    private static Dictionary<string, TerminalKind> Named(TerminalArgumentForm form) =>
        Enum.GetValues<TerminalKind>()
            .Where(kind => Rows.TryGetValue(kind, out var row) && row.Argument == form)
            .ToDictionary(kind => Rows[kind].Method, kind => kind, StringComparer.Ordinal);
}
