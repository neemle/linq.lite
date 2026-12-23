using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record TrxRun(IReadOnlyList<TrxCase> Cases, TimeSpan Wall);
