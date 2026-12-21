using System;
using System.Globalization;
using System.Threading;

namespace Neemle.LinqLite.Tools;

internal static class LoadGate
{
    public static void Wait(double limit)
    {
        while (OneMinute() > limit)
        {
            Thread.Sleep(TimeSpan.FromSeconds(20));
        }
    }

    private static double OneMinute()
    {
        if (!OperatingSystem.IsMacOS())
        {
            return 0;
        }

        var text = ProcessRunner.Capture("sysctl", ["-n", "vm.loadavg"]).Output.Trim('{', '}', ' ', '\n');
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var parsed = double.TryParse(parts.Length > 0 ? parts[0] : "", NumberStyles.Float, CultureInfo.InvariantCulture, out var load);
        return parsed ? load : 0;
    }
}
