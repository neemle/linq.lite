using System;
using System.Globalization;

namespace Neemle.LinqLite.Tools;

internal sealed record PruneSettings(long Keep, long Window, DateTime Now, string Self, bool DryRun)
{
    public const string Stamp = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    public const long DefaultKeep = 20;

    public const long DefaultWindow = 7;

    public static PruneSettings Read(ToolContext context)
    {
        var keep = Number(context, "KEEP", DefaultKeep);
        var window = Number(context, "WINDOW_DAYS", DefaultWindow);
        var instant = Set(context, "NOW_UTC") ?? DateTime.UtcNow.ToString(Stamp, CultureInfo.InvariantCulture);
        if (!TryInstant(instant, out var now))
        {
            throw new ToolFailure($"NOW_UTC must look like 2026-12-22T12:00:00Z, got: {instant}");
        }

        var self = Set(context, "GITHUB_RUN_ID") ?? "0";
        return new PruneSettings(keep, window, now, self, Set(context, "DRY_RUN") is not null);
    }

    public static bool TryInstant(string text, out DateTime instant)
    {
        const DateTimeStyles Styles = DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal;
        // .NET 11 reads hour 24 as the next midnight.
        instant = default;
        return !text.Contains("T24", StringComparison.Ordinal)
            && DateTime.TryParseExact(text, Stamp, CultureInfo.InvariantCulture, Styles, out instant);
    }

    private static string? Set(ToolContext context, string name)
    {
        var value = context.Variable(name);
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private static long Number(ToolContext context, string name, long otherwise)
    {
        var value = Set(context, name);
        if (value is null)
        {
            return otherwise;
        }

        return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new ToolFailure($"{name} must be a non-negative integer, got: {value}");
    }
}
