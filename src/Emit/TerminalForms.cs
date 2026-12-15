using System;
using System.Collections.Generic;
using System.Linq;
using Form = (
    string Method,
    LinqLite.Emit.TerminalArgumentForm Argument,
    LinqLite.Emit.ResultForm Result,
    bool Stops,
    bool Only);

namespace LinqLite.Emit;

public static class TerminalForms
{
    private const TerminalArgumentForm None = TerminalArgumentForm.None;

    private const TerminalArgumentForm Predicate = TerminalArgumentForm.Predicate;

    private const TerminalArgumentForm Index = TerminalArgumentForm.Index;

    private const TerminalArgumentForm Value = TerminalArgumentForm.Value;

    private static readonly Dictionary<TerminalKind, Form> Rows = new()
    {
        { TerminalKind.Count, ("Count", None, ResultForm.Int, false, false) },
        { TerminalKind.Sum, ("Sum", None, ResultForm.Int, false, false) },
        { TerminalKind.ToList, ("ToList", None, ResultForm.List, false, false) },
        { TerminalKind.CountPredicate, ("Count", Predicate, ResultForm.Int, false, false) },
        { TerminalKind.AnyPredicate, ("Any", Predicate, ResultForm.Bool, true, false) },
        { TerminalKind.AllPredicate, ("All", Predicate, ResultForm.Bool, true, false) },
        { TerminalKind.Any, ("Any", None, ResultForm.Bool, true, false) },
        { TerminalKind.First, ("First", None, ResultForm.Element, true, false) },
        { TerminalKind.FirstOrDefault, ("FirstOrDefault", None, ResultForm.ElementOrDefault, true, false) },
        { TerminalKind.Last, ("Last", None, ResultForm.Element, false, false) },
        { TerminalKind.LastOrDefault, ("LastOrDefault", None, ResultForm.ElementOrDefault, false, false) },
        { TerminalKind.FirstPredicate, ("First", Predicate, ResultForm.Element, true, false) },
        {
            TerminalKind.FirstOrDefaultPredicate,
            ("FirstOrDefault", Predicate, ResultForm.ElementOrDefault, true, false)
        },
        { TerminalKind.LastPredicate, ("Last", Predicate, ResultForm.Element, false, false) },
        {
            TerminalKind.LastOrDefaultPredicate,
            ("LastOrDefault", Predicate, ResultForm.ElementOrDefault, false, false)
        },
        { TerminalKind.Single, ("Single", None, ResultForm.Element, true, true) },
        { TerminalKind.SingleOrDefault, ("SingleOrDefault", None, ResultForm.ElementOrDefault, true, true) },
        { TerminalKind.SinglePredicate, ("Single", Predicate, ResultForm.Element, true, true) },
        {
            TerminalKind.SingleOrDefaultPredicate,
            ("SingleOrDefault", Predicate, ResultForm.ElementOrDefault, true, true)
        },
        { TerminalKind.ElementAt, ("ElementAt", Index, ResultForm.Element, true, false) },
        { TerminalKind.ElementAtOrDefault, ("ElementAtOrDefault", Index, ResultForm.ElementOrDefault, true, false) },
        { TerminalKind.Contains, ("Contains", Value, ResultForm.Bool, true, false) },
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

    public static bool Stops(TerminalKind kind) => Row(kind).Stops;

    public static bool ReturnsElement(TerminalKind kind) =>
        Row(kind).Result is ResultForm.Element or ResultForm.ElementOrDefault;

    internal static ResultForm Result(TerminalKind kind) => Row(kind).Result;

    internal static bool Only(TerminalKind kind) => Row(kind).Only;

    internal static bool AccumulatesFlag(TerminalKind kind) =>
        (ReturnsBool(kind) || ReturnsElement(kind)) && !Only(kind);

    public static string ResultType(TerminalKind kind, string last) => Row(kind).Result switch
    {
        ResultForm.List => "global::System.Collections.Generic.List<" + last + ">",
        ResultForm.Bool => "bool",
        ResultForm.Element => last,
        ResultForm.ElementOrDefault => last + "?",
        _ => "int",
    };

    internal static bool InterfaceNamesElement(TerminalKind kind) =>
        Row(kind).Result is ResultForm.List || ReturnsElement(kind) || Argument(kind) is Predicate or Value;

    private static Form Row(TerminalKind kind) =>
        Rows.TryGetValue(kind, out var row) ? row : (kind.ToString(), None, ResultForm.Int, false, false);

    private static Dictionary<string, TerminalKind> Named(TerminalArgumentForm form) =>
        Enum.GetValues<TerminalKind>()
            .Where(kind => Rows.TryGetValue(kind, out var row) && row.Argument == form)
            .ToDictionary(kind => Rows[kind].Method, kind => kind, StringComparer.Ordinal);
}
