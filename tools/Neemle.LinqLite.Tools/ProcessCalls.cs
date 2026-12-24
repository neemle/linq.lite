using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Neemle.LinqLite.Tools;

internal static class ProcessCalls
{
    public static ProcessResult Run(ProcessCall call)
    {
        using var process = Start(call);
        if (call.Inherited)
        {
            process.WaitForExit();
            return new ProcessResult(process.ExitCode, "", "");
        }

        var output = Drain(process.StandardOutput, call.OutputFile);
        var errors = Drain(process.StandardError, call.ErrorFile);
        var result = new ProcessResult(0, output.Result, errors.Result);
        process.WaitForExit();
        return result with { ExitCode = process.ExitCode };
    }

    public static void Require(Func<ProcessCall, ProcessResult> run, string file, params string[] arguments)
    {
        var code = run(new ProcessCall(file, arguments) { Inherited = true }).ExitCode;
        if (code != 0)
        {
            throw new ToolFailure($"{file} {string.Join(' ', arguments)} failed with exit code {code}");
        }
    }

    private static Process Start(ProcessCall call)
    {
        var info = new ProcessStartInfo(call.File, call.Arguments)
        {
            UseShellExecute = false,
            RedirectStandardOutput = !call.Inherited,
            RedirectStandardError = !call.Inherited,
            WorkingDirectory = call.Folder ?? "",
        };
        if (call.ClearVariables)
        {
            info.Environment.Clear();
        }

        foreach (var pair in call.Variables ?? ProcessRunner.NoVariables)
        {
            info.Environment[pair.Key] = pair.Value;
        }

        try
        {
            return Process.Start(info) ?? throw new ToolFailure($"could not start {call.File}");
        }
        catch (Win32Exception failure)
        {
            throw new ToolFailure($"could not start {call.File}: {failure.Message}");
        }
    }

    private static async Task<string> Drain(StreamReader stream, string? file)
    {
        if (file is null)
        {
            return await stream.ReadToEndAsync();
        }

        await using var target = File.Create(file);
        await stream.BaseStream.CopyToAsync(target);
        return "";
    }
}
