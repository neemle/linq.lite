using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record UpstreamCompile(IReadOnlyList<string> Included, IReadOnlyList<string> Skipped);
