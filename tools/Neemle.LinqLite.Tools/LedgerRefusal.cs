using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// Cells refused for a fixed reason: of the named families ("*" is all), with every dimension of Where met.
internal sealed record LedgerRefusal(
    IReadOnlyList<string> Families,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Where,
    string Reason,
    string? Run = null);
