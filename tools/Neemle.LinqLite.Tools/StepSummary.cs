using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal static class StepSummary
{
    public static void Publish(string text)
    {
        Console.Write(text);
        var file = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
        if (!string.IsNullOrEmpty(file))
        {
            File.AppendAllText(file, text);
        }
    }
}
