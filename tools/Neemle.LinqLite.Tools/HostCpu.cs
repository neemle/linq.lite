using System;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class HostCpu
{
    private const string Key = "Model name:";

    public static string Read()
    {
        var result = ProcessRunner.Capture("lscpu", []);
        return FromLscpu(result.Output);
    }

    public static string FromLscpu(string text)
    {
        var line = text.Split('\n').FirstOrDefault(l => l.StartsWith(Key, StringComparison.Ordinal));
        var model = line?[Key.Length..].Trim();
        return string.IsNullOrEmpty(model) ? "unknown" : model;
    }
}
