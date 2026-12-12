using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

public static class TerminalForms
{
    private static readonly Dictionary<string, TerminalKind> Plain = new(StringComparer.Ordinal)
    {
        ["Count"] = TerminalKind.Count,
        ["Sum"] = TerminalKind.Sum,
        ["ToList"] = TerminalKind.ToList,
    };

    private static readonly Dictionary<string, TerminalKind> WithPredicate = new(StringComparer.Ordinal)
    {
        ["Count"] = TerminalKind.CountPredicate,
    };

    public static IEnumerable<string> Methods => Plain.Keys.Concat(WithPredicate.Keys).Distinct(StringComparer.Ordinal);

    public static bool TakesPredicate(TerminalKind kind) => kind is TerminalKind.CountPredicate;

    public static string Method(TerminalKind kind) => kind switch
    {
        TerminalKind.CountPredicate => nameof(TerminalKind.Count),
        _ => kind.ToString(),
    };

    public static bool TryPlain(string method, out TerminalKind kind) => Plain.TryGetValue(method, out kind);

    public static bool TryPredicate(string method, out TerminalKind kind) =>
        WithPredicate.TryGetValue(method, out kind);
}
