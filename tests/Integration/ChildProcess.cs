// Runs a child process with a deadline; a process that does not finish is killed with its tree and throws.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace LinqLite.Integration.Tests;

internal static class ChildProcess
{
    // The host of the runtime this process is on, three folders up from shared/<framework>/<version>/.
    private static readonly string Host =
        Path.GetFullPath(Path.Join(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", "dotnet"));

    public static ProcessStartInfo Dotnet(string workingDirectory, IEnumerable<string> arguments)
    {
        var start = new ProcessStartInfo(Host)
        {
            WorkingDirectory = workingDirectory,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_NOLOGO"] = "1";
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        return start;
    }

    // Output is the standard output alone; Text also has the standard error, for messages.
    public static (int ExitCode, string Output, string Text) Run(ProcessStartInfo start, TimeSpan deadline)
    {
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        using var process = Process.Start(start)!;
        var output = new StringBuilder();
        var text = new StringBuilder();
        process.OutputDataReceived += (_, e) => Append(e.Data, output, text);
        process.ErrorDataReceived += (_, e) => Append(e.Data, text);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        using var cancellation = new CancellationTokenSource(deadline);
        try
        {
            process.WaitForExitAsync(cancellation.Token).GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException(
                start.FileName + " " + string.Join(' ', start.ArgumentList) + " did not finish within " + deadline
                + " and was killed; its output so far:" + Environment.NewLine + Snapshot(text));
        }

        return (process.ExitCode, output.ToString(), text.ToString());
    }

    private static string Snapshot(StringBuilder text)
    {
        lock (text)
        {
            return text.ToString();
        }
    }

    private static void Append(string? line, params StringBuilder[] targets)
    {
        if (line is null)
        {
            return;
        }

        foreach (var target in targets)
        {
            lock (target)
            {
                target.AppendLine(line);
            }
        }
    }
}
