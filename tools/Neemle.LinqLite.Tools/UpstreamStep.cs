using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record UpstreamStep(
    string File,
    IReadOnlyList<string> Arguments,
    string Directory,
    IReadOnlyDictionary<string, string> Variables,
    TimeSpan? Limit);
