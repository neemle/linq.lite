using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record StrictManifest(
    int Index,
    int Count,
    IReadOnlyList<StrictOutcome> Shapes,
    IReadOnlyList<StrictRow> Rows);
