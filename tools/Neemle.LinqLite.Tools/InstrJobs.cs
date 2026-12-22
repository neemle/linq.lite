using System;
using System.Globalization;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class InstrJobs
{
    private const int MostPerProcessor = 4;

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
        var most = Environment.ProcessorCount * MostPerProcessor;
        var parsed = int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var jobs);
        return parsed && jobs >= 1 && jobs <= most ? Own(jobs, most) : throw Refusal(most);
    }

    private static int Own(int jobs, int most)
    {
        return Enumerable.Range(1, most).First(n => n == jobs);
    }

    private static ToolFailure Refusal(int most)
    {
        return new ToolFailure($"INSTR_JOBS must be a whole number from 1 to {most}");
    }
}
