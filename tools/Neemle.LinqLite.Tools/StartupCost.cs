using System;
using System.Globalization;

namespace Neemle.LinqLite.Tools;

// What one process executed in all, and what it had allocated when its first statement ran.
internal sealed record StartupCost(long Instructions, long Bytes)
{
    private const string Prefix = "startup ";

    public static StartupCost Of(Counted run)
    {
        var line = run.Output.Trim();
        var digits = line.StartsWith(Prefix, StringComparison.Ordinal) ? line[Prefix.Length..] : string.Empty;
        return long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var bytes)
            ? new StartupCost(run.Ir, bytes)
            : throw new ToolFailure($"the start-up program printed no byte count: {line}");
    }
}
