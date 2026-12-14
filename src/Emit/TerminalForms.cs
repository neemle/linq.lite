using System;
using System.Collections.Generic;
using System.Linq;
using Form = (string Method, bool TakesPredicate, LinqLite.Emit.ResultForm Result, bool Stops, bool Only);

namespace LinqLite.Emit;

public static class TerminalForms
{
    private static readonly Dictionary<TerminalKind, Form> Rows = new()
    {
        { TerminalKind.Count, ("Count", false, ResultForm.Int, false, false) },
        { TerminalKind.Sum, ("Sum", false, ResultForm.Int, false, false) },
        { TerminalKind.ToList, ("ToList", false, ResultForm.List, false, false) },
        { TerminalKind.CountPredicate, ("Count", true, ResultForm.Int, false, false) },
        { TerminalKind.AnyPredicate, ("Any", true, ResultForm.Bool, true, false) },
        { TerminalKind.AllPredicate, ("All", true, ResultForm.Bool, true, false) },
        { TerminalKind.Any, ("Any", false, ResultForm.Bool, true, false) },
        { TerminalKind.First, ("First", false, ResultForm.Element, true, false) },
        { TerminalKind.FirstOrDefault, ("FirstOrDefault", false, ResultForm.ElementOrDefault, true, false) },
        { TerminalKind.Last, ("Last", false, ResultForm.Element, false, false) },
        { TerminalKind.LastOrDefault, ("LastOrDefault", false, ResultForm.ElementOrDefault, false, false) },
        { TerminalKind.FirstPredicate, ("First", true, ResultForm.Element, true, false) },
        { TerminalKind.FirstOrDefaultPredicate, ("FirstOrDefault", true, ResultForm.ElementOrDefault, true, false) },
        { TerminalKind.LastPredicate, ("Last", true, ResultForm.Element, false, false) },
        { TerminalKind.LastOrDefaultPredicate, ("LastOrDefault", true, ResultForm.ElementOrDefault, false, false) },
        { TerminalKind.Single, ("Single", false, ResultForm.Element, true, true) },
        { TerminalKind.SingleOrDefault, ("SingleOrDefault", false, ResultForm.ElementOrDefault, true, true) },
        { TerminalKind.SinglePredicate, ("Single", true, ResultForm.Element, true, true) },
        { TerminalKind.SingleOrDefaultPredicate, ("SingleOrDefault", true, ResultForm.ElementOrDefault, true, true) },
    };

    private static readonly Dictionary<string, TerminalKind> Plain = Named(takesPredicate: false);

    private static readonly Dictionary<string, TerminalKind> WithPredicate = Named(takesPredicate: true);

    public static IEnumerable<string> Methods => Plain.Keys.Concat(WithPredicate.Keys).Distinct(StringComparer.Ordinal);

    public static bool TakesPredicate(TerminalKind kind) => Row(kind).TakesPredicate;

    public static bool ReturnsBool(TerminalKind kind) => Row(kind).Result == ResultForm.Bool;

    public static string Method(TerminalKind kind) => Row(kind).Method;

    public static bool TryPlain(string method, out TerminalKind kind) => Plain.TryGetValue(method, out kind);

    public static bool TryPredicate(string method, out TerminalKind kind) =>
        WithPredicate.TryGetValue(method, out kind);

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
        Row(kind).Result is ResultForm.List || ReturnsElement(kind) || TakesPredicate(kind);

    private static Form Row(TerminalKind kind) =>
        Rows.TryGetValue(kind, out var row) ? row : (kind.ToString(), false, ResultForm.Int, false, false);

    private static Dictionary<string, TerminalKind> Named(bool takesPredicate) => Enum.GetValues<TerminalKind>()
        .Where(kind => Rows.TryGetValue(kind, out var row) && row.TakesPredicate == takesPredicate)
        .ToDictionary(kind => Rows[kind].Method, kind => kind, StringComparer.Ordinal);
}
