using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed record ConsumerRequest(string Project, string Assembly, string Name, bool Enabled, string Out)
{
    public IReadOnlyList<string> Arguments { get; init; } = [];
}
