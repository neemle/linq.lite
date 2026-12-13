using System;
using System.Collections.Generic;
using System.Linq;
using Form = (string Method, bool TakesPredicate, LinqLite.Emit.ResultForm Result);

namespace LinqLite.Emit;

public static class TerminalForms
{
    private static readonly Dictionary<TerminalKind, Form> Rows = new()
    {
        { TerminalKind.Count, ("Count", false, ResultForm.Int) },
        { TerminalKind.Sum, ("Sum", false, ResultForm.Int) },
        { TerminalKind.ToList, ("ToList", false, ResultForm.List) },
        { TerminalKind.CountPredicate, ("Count", true, ResultForm.Int) },
        { TerminalKind.AnyPredicate, ("Any", true, ResultForm.Bool) },
        { TerminalKind.AllPredicate, ("All", true, ResultForm.Bool) },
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

    internal static ResultForm Result(TerminalKind kind) => Row(kind).Result;

    private static Form Row(TerminalKind kind) =>
        Rows.TryGetValue(kind, out var row) ? row : (kind.ToString(), false, ResultForm.Int);

    private static Dictionary<string, TerminalKind> Named(bool takesPredicate) => Enum.GetValues<TerminalKind>()
        .Where(kind => Rows.TryGetValue(kind, out var row) && row.TakesPredicate == takesPredicate)
        .ToDictionary(kind => Rows[kind].Method, kind => kind, StringComparer.Ordinal);
}
