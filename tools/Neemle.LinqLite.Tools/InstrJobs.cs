using System;
using System.Globalization;

namespace Neemle.LinqLite.Tools;

internal static class InstrJobs
{
    public static int Read()
    {
        return From(Environment.GetEnvironmentVariable("INSTR_JOBS"));
    }

    public static int From(string? text)
    {
        return string.IsNullOrEmpty(text) ? Environment.ProcessorCount : Parse(text);
    }

    public static int Parse(string text)
    {
        var parsed = int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var jobs);
        return parsed && jobs > 0 ? jobs : throw new ToolFailure($"INSTR_JOBS must be positive, got '{text}'");
    }
}
