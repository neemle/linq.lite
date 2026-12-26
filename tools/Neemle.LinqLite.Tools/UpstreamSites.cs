using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record UpstreamSites(
    int Total,
    int Intercepted,
    IReadOnlyDictionary<string, int> Reasons,
    int Attributes);
