using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace LinqRunner;

// The only way the runner touches the engine: the docker CLIENT, started with an argument list (no shell, no concatenation, no word splitting),
// found through PATH, with an explicit minimal environment. No host environment variable reaches a container.
internal static class DockerClient
{
    private static readonly string[] ClientEnvironment = ["PATH", "HOME", "DOCKER_HOST", "DOCKER_CONTEXT", "DOCKER_CONFIG"];

    internal static string? Find()
    {
        foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(':', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!Path.IsPathRooted(directory)) continue;
            var candidate = Path.Combine(directory, "docker");
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    private static ProcessStartInfo Start(string exe, IEnumerable<string> argv)
    {
        var start = new ProcessStartInfo(exe) { UseShellExecute = false };
        start.Environment.Clear();
        foreach (var name in ClientEnvironment)
            if (Environment.GetEnvironmentVariable(name) is { } value) start.Environment[name] = value;
        foreach (var arg in argv) start.ArgumentList.Add(arg);
        return start;
    }

    private static Process? Launch(ProcessStartInfo start)
    {
        try { return Process.Start(start); }
        catch (Win32Exception exception)
        {
            Console.Error.WriteLine("runner: docker client could not be started: " + exception.Message);
            return null;
        }
    }

    // Quiet call: both streams are captured and returned.
    internal static (int Code, string Out, string Error) Capture(params string[] argv)
    {
        var exe = Find();
        if (exe == null) return (127, string.Empty, "docker client not found on PATH");
        var start = Start(exe, argv);
        start.RedirectStandardOutput = true; start.RedirectStandardError = true; start.RedirectStandardInput = true;
        using var process = Launch(start);
        if (process == null) return (127, string.Empty, "docker client could not be started");
        process.StandardInput.Close();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        return (process.ExitCode, stdout.Result, stderr.Result);
    }

    // Build call: stdout and stderr are echoed line by line as they arrive (BuildKit prints its progress on stderr) and returned together; stdin is closed.
    internal static (int Code, string Output) Run(IEnumerable<string> argv)
    {
        var exe = Find();
        if (exe == null) { Console.Error.WriteLine("runner: docker client not found on PATH"); return (127, string.Empty); }
        var start = Start(exe, argv);
        start.RedirectStandardOutput = true; start.RedirectStandardError = true; start.RedirectStandardInput = true;
        using var process = Launch(start);
        if (process == null) return (127, string.Empty);
        process.StandardInput.Close();
        var captured = new StringBuilder();
        var gate = new object();
        void Pump(StreamReader reader, TextWriter echo)
        {
            string? line;
            while ((line = reader.ReadLine()) != null) { lock (gate) { echo.WriteLine(line); captured.Append(line).Append('\n'); } }
        }
        var pumps = new[] { Task.Run(() => Pump(process.StandardOutput, Console.Out)), Task.Run(() => Pump(process.StandardError, Console.Error)) };
        process.WaitForExit();
        Task.WaitAll(pumps);
        return (process.ExitCode, captured.ToString());
    }

    internal static Process? Running;

    // Streaming call: stdout is echoed line by line and also returned; stderr passes straight through; optional text is written to stdin.
    internal static (int Code, string Out) Stream(IEnumerable<string> argv, string? stdin = null)
    {
        var exe = Find();
        if (exe == null) { Console.Error.WriteLine("runner: docker client not found on PATH"); return (127, string.Empty); }
        var start = Start(exe, argv);
        start.RedirectStandardOutput = true;
        start.RedirectStandardInput = stdin != null;
        using var process = Launch(start);
        if (process == null) return (127, string.Empty);
        Running = process;
        var captured = new StringBuilder();
        var reader = Task.Run(() =>
        {
            string? line;
            while ((line = process.StandardOutput.ReadLine()) != null) { Console.Out.WriteLine(line); captured.Append(line).Append('\n'); }
        });
        if (stdin != null)
        {
            try { process.StandardInput.Write(stdin); process.StandardInput.Close(); } catch (IOException) { }
        }
        process.WaitForExit();
        reader.Wait();
        Running = null;
        return (process.ExitCode, captured.ToString());
    }
}
