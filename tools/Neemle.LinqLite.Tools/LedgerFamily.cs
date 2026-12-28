using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// A stage family has a neighbour class; a sink family is a value of the sink dimension. Done forbids "not built".
internal sealed record LedgerFamily(
    string Name,
    string Kind,
    IReadOnlyList<string> Operators,
    string? Class = null,
    bool Done = false)
{
    public const string Stage = "stage";

    public const string Sink = "sink";
}
