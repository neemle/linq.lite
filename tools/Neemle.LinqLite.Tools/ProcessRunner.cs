using System.Collections.Generic;
using System.Diagnostics;

namespace Neemle.LinqLite.Tools;

internal static class ProcessRunner
{
    private static readonly Dictionary<string, string> NoVariables = [];

    public static ProcessResult Capture(
        string file,
        IEnumerable<string> arguments,
        IReadOnlyDictionary<string, string>? variables = null)
    {
        using var process = Start(file, arguments, variables, true);
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        var result = new ProcessResult(0, output.Result, errors.Result);
        process.WaitForExit();
        return result with { ExitCode = process.ExitCode };
    }

    public static int Inherit(
        string file,
        IEnumerable<string> arguments,
        IReadOnlyDictionary<string, string>? variables = null)
    {
        using var process = Start(file, arguments, variables, false);
        process.WaitForExit();
        return process.ExitCode;
    }

    private static Process Start(
        string file,
        IEnumerable<string> arguments,
        IReadOnlyDictionary<string, string>? variables,
        bool redirect)
    {
        var info = new ProcessStartInfo(file)
        {
            UseShellExecute = false,
            RedirectStandardOutput = redirect,
            RedirectStandardError = redirect,
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        foreach (var pair in variables ?? NoVariables)
        {
            info.Environment[pair.Key] = pair.Value;
        }

        return Process.Start(info) ?? throw new ToolFailure($"could not start {file}");
    }
}
