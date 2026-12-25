using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// A chain of tests/Strict and the cells it stands for: one per stage and one of its sink. Form says whether the
// terminal takes a function.
internal sealed record LedgerShape(
    string Name,
    IReadOnlyList<string> Stages,
    string Sink,
    string Source,
    string Status,
    string Form = "plain",
    string Site = "closed",
    string Element = "value",
    string? Reason = null,
    string? Run = null)
{
    // A shape that is not built shows nothing about its cells.
    public bool Claims => Status != Ledger.NotBuilt;
}
