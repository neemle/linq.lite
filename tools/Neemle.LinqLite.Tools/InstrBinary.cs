using System.Collections.Generic;
using System.Globalization;

namespace Neemle.LinqLite.Tools;

internal sealed record InstrBinary(
    string Label,
    IReadOnlyList<string> Command,
    IReadOnlyDictionary<string, string>? Variables)
{
    public Counted Run(string directory, string scenario, long calls)
    {
        var count = calls.ToString(CultureInfo.InvariantCulture);
        return CachegrindRun.Count(directory, [.. Command, "--repeat", scenario, count], Variables);
    }
}
