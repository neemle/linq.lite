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

    private const TerminalArgumentForm Selector = TerminalArgumentForm.Selector;

    private const TerminalArgumentForm Comparer = TerminalArgumentForm.Comparer;

    private const TerminalArgumentForm Key = TerminalArgumentForm.Key;

    private const TerminalArgumentForm KeyOrdered = TerminalArgumentForm.KeyOrdered;

    private const TerminalArgumentForm Projection = TerminalArgumentForm.Projection;

    private const TerminalArgumentForm Equated = TerminalArgumentForm.Equated;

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

    private const TerminalTraits Reducing = TerminalTraits.Reduces;

    private const TerminalTraits Applying = Reducing | TerminalTraits.OwnFrame;

    private const TerminalTraits Numbers = Reducing | TerminalTraits.NumberSource;

    private const TerminalTraits Empty = TerminalTraits.Raises | TerminalTraits.WrittenText;

    private const TerminalTraits Ordering = Applying | Empty | TerminalTraits.TestsNulls;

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
        { TerminalKind.LongCount, ("LongCount", None, ResultForm.Declared, Reducing) },
        { TerminalKind.LongCountPredicate, ("LongCount", Predicate, ResultForm.Declared, Applying) },
        { TerminalKind.SumNumber, ("Sum", None, ResultForm.Declared, Numbers) },
        { TerminalKind.SumSelector, ("Sum", Selector, ResultForm.Declared, Applying) },
        { TerminalKind.Average, ("Average", None, ResultForm.Declared, Numbers | Empty) },
        { TerminalKind.AverageSelector, ("Average", Selector, ResultForm.Declared, Applying | Empty) },
        { TerminalKind.MinNumber, ("Min", None, ResultForm.Declared, Numbers | Empty) },
        { TerminalKind.MaxNumber, ("Max", None, ResultForm.Declared, Numbers | Empty) },
        { TerminalKind.MinSelector, ("Min", Selector, ResultForm.Declared, Applying | Empty) },
        { TerminalKind.MaxSelector, ("Max", Selector, ResultForm.Declared, Applying | Empty) },
        { TerminalKind.MinElement, ("Min", None, ResultForm.ElementOrDefault, Ordering) },
        { TerminalKind.MaxElement, ("Max", None, ResultForm.ElementOrDefault, Ordering) },
        { TerminalKind.MinComparer, ("Min", Comparer, ResultForm.ElementOrDefault, Ordering) },
        { TerminalKind.MaxComparer, ("Max", Comparer, ResultForm.ElementOrDefault, Ordering) },
        { TerminalKind.MinProjected, ("Min", Projection, ResultForm.Projected, Ordering) },
        { TerminalKind.MaxProjected, ("Max", Projection, ResultForm.Projected, Ordering) },
        { TerminalKind.MinBy, ("MinBy", Key, ResultForm.ElementOrDefault, Ordering) },
        { TerminalKind.MaxBy, ("MaxBy", Key, ResultForm.ElementOrDefault, Ordering) },
        { TerminalKind.MinByComparer, ("MinBy", KeyOrdered, ResultForm.ElementOrDefault, Ordering) },
        { TerminalKind.MaxByComparer, ("MaxBy", KeyOrdered, ResultForm.ElementOrDefault, Ordering) },
        { TerminalKind.ContainsComparer, ("Contains", Equated, ResultForm.Bool, Applying) },
    };

    private static readonly Dictionary<TerminalArgumentForm, Dictionary<string, TerminalKind>> Maps =
        Enum.GetValues<TerminalArgumentForm>().ToDictionary(form => form, Named);

    public static IEnumerable<string> Methods =>
        Rows.Values.Select(row => row.Method).Distinct(StringComparer.Ordinal);

    // The terminals the unit table has rows for; a reducing one answers wherever Aggregate does.
    public static TerminalKind[] Tabled => [.. Enum.GetValues<TerminalKind>().Where(kind => !Reduces(kind))];

    public static TerminalArgumentForm Argument(TerminalKind kind) => Row(kind).Argument;

    // The terminal's own lambda sees every element, and it may change a list that is walked.
    internal static bool CallsLambda(TerminalKind kind) => TakesPredicate(kind) || Folds(kind)
        || (Reduces(kind) && (Argument(kind) != None || TestsNulls(kind)));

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

    public static bool Reduces(TerminalKind kind) => Row(kind).Traits.HasFlag(TerminalTraits.Reduces);

    // The reference enumerates a T[] or List<T> for these; for the others it may read the span, with vector code.
    internal static bool EnumeratesRoot(TerminalKind kind) => kind == TerminalKind.LongCount
        || (Reduces(kind) && Argument(kind) is not (None or Comparer or Equated));

    // The call has no type argument: its source is a sequence of one number type.
    internal static bool OverNumber(TerminalKind kind) => OverInt(kind) || ReadsNumbers(kind);

    internal static bool ReadsNumbers(TerminalKind kind) => Row(kind).Traits.HasFlag(TerminalTraits.NumberSource);

    internal static bool TestsNulls(TerminalKind kind) => Row(kind).Traits.HasFlag(TerminalTraits.TestsNulls);

    public static bool SpellsSource(TerminalKind kind) =>
        Argument(kind) == Value || Folds(kind) || (Reduces(kind) && !ReadsNumbers(kind));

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
        ResultForm.Accumulator => FormSignatures.Accumulated,
        ResultForm.Selected => FormSignatures.Selected,
        ResultForm.Projected => FormSignatures.Accumulated,
        _ => "int",
    };

    internal static bool InterfaceNamesElement(TerminalKind kind) =>
        Row(kind).Result is ResultForm.List or ResultForm.Array
        || ReturnsElement(kind)
        || Folds(kind)
        || Argument(kind) is Predicate or Value
        || (Reduces(kind) && Argument(kind) != None);

    private static Form Row(TerminalKind kind) =>
        Rows.TryGetValue(kind, out var row) ? row : (kind.ToString(), None, ResultForm.Int, Plain);

    private static Dictionary<string, TerminalKind> Named(TerminalArgumentForm form) =>
        Enum.GetValues<TerminalKind>()
            .Where(kind => !Reduces(kind) && Rows.TryGetValue(kind, out var row) && row.Argument == form)
            .ToDictionary(kind => Rows[kind].Method, kind => kind, StringComparer.Ordinal);
}
