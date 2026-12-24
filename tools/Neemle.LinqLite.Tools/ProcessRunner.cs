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

    public static Process Pipe(
        string file,
        IEnumerable<string> arguments,
        IReadOnlyDictionary<string, string>? variables = null)
    {
        var info = Describe(file, arguments, variables);
        info.RedirectStandardInput = true;
        info.RedirectStandardOutput = true;
        return Launch(info);
    }

    private static Process Start(
        string file,
        IEnumerable<string> arguments,
        IReadOnlyDictionary<string, string>? variables,
        bool redirect)
    {
        var info = Describe(file, arguments, variables);
        info.RedirectStandardOutput = redirect;
        info.RedirectStandardError = redirect;
        return Launch(info);
    }

    private static Process Launch(ProcessStartInfo info)
    {
        return Process.Start(info) ?? throw new ToolFailure($"could not start {info.FileName}");
    }

    private static ProcessStartInfo Describe(
        string file,
        IEnumerable<string> arguments,
        IReadOnlyDictionary<string, string>? variables)
    {
        var info = new ProcessStartInfo(file) { UseShellExecute = false };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        foreach (var pair in variables ?? NoVariables)
        {
            info.Environment[pair.Key] = pair.Value;
        }

        return info;
    }
}
