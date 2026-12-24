using System;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// Text of upstream files and tools on one line of a log: no control characters and no runner command.
internal static class UpstreamText
{
    public static string OneLine(string text)
    {
        var flat = string.Concat(text.Select(c => char.IsControl(c) || c is '\u2028' or '\u2029' ? ' ' : c));
        return flat.Replace("##[", "## [", StringComparison.Ordinal).Trim();
    }
}
