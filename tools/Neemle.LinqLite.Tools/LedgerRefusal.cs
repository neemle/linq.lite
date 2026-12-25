using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// Cells that are refused for a reason of the fixed list: those of the named families ("*" is every family) that
// have every dimension of Where with one of its values.
internal sealed record LedgerRefusal(
    IReadOnlyList<string> Families,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Where,
    string Reason,
    string? Run = null);
