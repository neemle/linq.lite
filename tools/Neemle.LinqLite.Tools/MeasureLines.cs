using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal static class MeasureLines
{
    public static List<SweepEvent> Events(int run, string errors)
    {
        var events = new List<SweepEvent>();
        foreach (var line in errors.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var found = Read(run, line.Trim());
            if (found is not null)
            {
                events.Add(found);
            }
        }

        return events;
    }

    private static SweepEvent? Read(int run, string line)
    {
        var parts = line.Split(' ');
        if (parts[0] is "note" or "ctx" && parts.Length > 1)
        {
            return new SweepEvent(run, parts[1], parts[0], line);
        }

        var allocated = parts.Length == 3 && long.TryParse(parts[1], out var bytes) && bytes > 0;
        return allocated && parts[2] == "zero" ? new SweepEvent(run, parts[0], "nonzero", line) : null;
    }
}
