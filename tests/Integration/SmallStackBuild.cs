using System.Diagnostics;

namespace LinqLite.Integration;

internal static class SmallStackBuild
{
    private const string Request = "--small-stack-build";

    private const int StackBytes = 1024 * 1024;

    public static (int ExitCode, string Log) Run(string program, bool generatorsOn)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, program);
            var assembly = typeof(SmallStackBuild).Assembly.Location;
            var start = new ProcessStartInfo(
                Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
                [assembly, Request, path, generatorsOn ? "on" : "off"])
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            start.Environment["DOTNET_STARTUP_HOOKS"] = assembly;
            using var child = Process.Start(start)!;
            var output = child.StandardOutput.ReadToEndAsync();
            var error = child.StandardError.ReadToEnd();
            child.WaitForExit();
            var log = output.Result + error;
            return (child.ExitCode, log[..Math.Min(log.Length, 4000)]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    public static void RunIfRequested(string[] arguments)
    {
        var at = Array.IndexOf(arguments, Request);
        if (at < 0)
        {
            return;
        }

        var source = File.ReadAllText(arguments[at + 1]);
        var exitCode = 1;
        var thread = new Thread(
            () =>
            {
                var errors = Harness.Build(source, arguments[at + 2] == "on");
                foreach (var error in errors)
                {
                    Console.WriteLine(error);
                }

                exitCode = errors.IsEmpty ? 0 : 1;
            },
            StackBytes);
        thread.Start();
        thread.Join();
        Environment.Exit(exitCode);
    }
}
