using System.Diagnostics;

namespace LinqLite.Integration;

internal static class SmallStackBuild
{
    private const string Request = "--small-stack-build";

    private const int StackBytes = 1024 * 1024;

    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(5);

    public static (int ExitCode, string Log) Run(string program, bool generatorsOn)
    {
        var assembly = typeof(SmallStackBuild).Assembly.Location;
        var start = new ProcessStartInfo("dotnet", [assembly, Request, generatorsOn ? "on" : "off"])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.Environment["DOTNET_STARTUP_HOOKS"] = assembly;
        using var child = Process.Start(start)!;
        var output = child.StandardOutput.ReadToEndAsync();
        var error = child.StandardError.ReadToEndAsync();
        child.StandardInput.Write(program);
        child.StandardInput.Close();
        if (!child.WaitForExit(Patience))
        {
            child.Kill(entireProcessTree: true);
            throw new TimeoutException("the build did not end in " + Patience);
        }

        var log = output.Result + error.Result;
        return (child.ExitCode, log[..Math.Min(log.Length, 4000)]);
    }

    public static void RunIfRequested(string[] arguments)
    {
        var at = Array.IndexOf(arguments, Request);
        if (at < 0)
        {
            return;
        }

        var source = Console.In.ReadToEnd();
        var exitCode = 1;
        var thread = new Thread(
            () =>
            {
                var errors = Harness.Build(source, arguments[at + 1] == "on");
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
