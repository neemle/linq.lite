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

    private const TerminalTraits Plain = TerminalTraits.None;

    private const TerminalTraits Alone = TerminalTraits.Only;

    private const TerminalTraits Failing = TerminalTraits.Raises;

    private const TerminalTraits Integer = TerminalTraits.IntSource;

    private static readonly Dictionary<TerminalKind, Form> Rows = new()
    {
        { TerminalKind.Count, ("Count", None, ResultForm.Int, Plain) },
        { TerminalKind.Sum, ("Sum", None, ResultForm.Int, Integer) },
        { TerminalKind.ToList, ("ToList", None, ResultForm.List, Plain) },
        { TerminalKind.CountPredicate, ("Count", Predicate, ResultForm.Int, Plain) },
        { TerminalKind.AnyPredicate, ("Any", Predicate, ResultForm.Bool, Plain) },
        { TerminalKind.AllPredicate, ("All", Predicate, ResultForm.Bool, Plain) },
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
        { TerminalKind.Min, ("Min", None, ResultForm.Int, Integer | Failing) },
        { TerminalKind.Max, ("Max", None, ResultForm.Int, Integer | Failing) },
    };

    private static readonly Dictionary<TerminalKind, CsOperator> Comparisons = new()
    {
        { TerminalKind.Min, CsOperator.LessThan },
        { TerminalKind.Max, CsOperator.GreaterThan },
    };

    private static readonly Dictionary<TerminalArgumentForm, Dictionary<string, TerminalKind>> Maps =
        Enum.GetValues<TerminalArgumentForm>().ToDictionary(form => form, Named);

    public static IEnumerable<string> Methods =>
        Maps.Values.SelectMany(map => map.Keys).Distinct(StringComparer.Ordinal);

    public static TerminalArgumentForm Argument(TerminalKind kind) => Row(kind).Argument;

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

    internal static CsOperator Replacing(TerminalKind kind) => Comparisons[kind];

    public static string ResultType(TerminalKind kind, string last) => Row(kind).Result switch
    {
        ResultForm.List => "global::System.Collections.Generic.List<" + last + ">",
        ResultForm.Array => last + "[]",
        ResultForm.Bool => "bool",
        ResultForm.Element => last,
        ResultForm.ElementOrDefault => last + "?",
        _ => "int",
    };

    internal static bool InterfaceNamesElement(TerminalKind kind) =>
        Row(kind).Result is ResultForm.List or ResultForm.Array
        || ReturnsElement(kind)
        || Argument(kind) is Predicate or Value;

    private static Form Row(TerminalKind kind) =>
        Rows.TryGetValue(kind, out var row) ? row : (kind.ToString(), None, ResultForm.Int, Plain);

    private static Dictionary<string, TerminalKind> Named(TerminalArgumentForm form) =>
        Enum.GetValues<TerminalKind>()
            .Where(kind => Rows.TryGetValue(kind, out var row) && row.Argument == form)
            .ToDictionary(kind => Rows[kind].Method, kind => kind, StringComparer.Ordinal);
}
