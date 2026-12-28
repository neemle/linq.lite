using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record OverlapRun(string Name, IReadOnlyList<OverlapRow> Rows);
