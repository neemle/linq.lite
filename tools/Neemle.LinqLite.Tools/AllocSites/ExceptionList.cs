using System;
using System.Collections.Immutable;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class ExceptionList
{
    private ExceptionList(ImmutableArray<AllocationException> entries) => Entries = entries;

    public ImmutableArray<AllocationException> Entries { get; }

    public static ExceptionList Of(params AllocationException[] entries)
    {
        foreach (var entry in entries)
        {
            if (Missing(entry) is { } field)
            {
                throw new ArgumentException("exception entry '" + entry.Name + "' has no " + field);
            }
        }

        var names = entries.Select(entry => entry.Name).Distinct(StringComparer.Ordinal).Count();
        return names == entries.Length
            ? new ExceptionList([.. entries])
            : throw new ArgumentException("two exception entries share a name");
    }

    private static string? Missing(AllocationException entry)
    {
        (bool Missing, string Field)[] checks =
        [
            (string.IsNullOrWhiteSpace(entry.Name), "name"),
            (string.IsNullOrWhiteSpace(entry.What.Instruction), "instruction"),
            (string.IsNullOrWhiteSpace(entry.What.Subject), "subject"),
            (entry.Where.Terminals.IsDefaultOrEmpty, "terminal"),
            (entry.Where.Shapes.IsDefaultOrEmpty, "shape"),
            (!Stated(entry.How.Guard), "stated guard"),
            (string.IsNullOrWhiteSpace(entry.Reason), "reason"),
        ];
        return checks.FirstOrDefault(check => check.Missing).Field;
    }

    private static bool Stated(Guard guard) => guard.Kind switch
    {
        GuardKind.Unrecognised => false,
        GuardKind.NullTest => guard.Origin != GuardOrigin.None,
        GuardKind.TypeTest => guard.Origin != GuardOrigin.None
            && guard.Tested is Guard.CreatedType or Guard.OtherType,
        _ => true,
    };
}
