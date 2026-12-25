using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// Cast<T> or OfType<T> over an array: a call that hands the array itself on to the chain.
public sealed record SourceCall(
    string Method,
    Location Location,
    string Cell,
    bool Filters,
    bool Shared = false,
    bool Converts = false)
{
    public bool Vector { get; init; }

    private bool KnowsCount => Method == "Cast";

    internal int? FailingLink(IReadOnlyList<OperatorKind> links, TerminalKind terminal)
    {
        var counted = false;
        var mapped = false;
        for (var index = 0; index < links.Count; index++)
        {
            var op = links[index];
            if (Wraps(op))
            {
                return index;
            }

            if (OperatorTraits.Filters(op) || OperatorTraits.Indexed(op))
            {
                return null;
            }

            var maps = OperatorTraits.Maps(op);
            if (Misplaced(maps, mapped, counted))
            {
                return index;
            }

            mapped |= maps;
            counted |= !maps && !mapped;
        }

        return Refused(links, terminal, mapped) ? links.Count : null;
    }

    private bool Misplaced(bool maps, bool mapped, bool counted) => !maps && (Converts || (mapped && !counted));

    private static bool Wraps(OperatorKind op) =>
        op is OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat;

    private bool Refused(IReadOnlyList<OperatorKind> links, TerminalKind terminal, bool mapped) =>
        (KnowsCount && Asks(links, terminal, mapped)) || Passes(links, terminal);

    private bool Passes(IReadOnlyList<OperatorKind> links, TerminalKind terminal) =>
        Converts
        && links.Count > 0
        && terminal is TerminalKind.ElementAt or TerminalKind.ElementAtOrDefault
        && links.All(OperatorTraits.Maps);

    private static bool Asks(IReadOnlyList<OperatorKind> links, TerminalKind terminal, bool mapped) => terminal switch
    {
        TerminalKind.Any => mapped,
        TerminalKind.ToArray => links.Count > 0 && Skips(links),
        _ => false,
    };

    private static bool Skips(IReadOnlyList<OperatorKind> links)
    {
        foreach (var op in links)
        {
            if (op != OperatorKind.Skip)
            {
                return false;
            }
        }

        return true;
    }
}
