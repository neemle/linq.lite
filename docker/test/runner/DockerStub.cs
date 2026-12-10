using System.Diagnostics;
using System.Text.RegularExpressions;

namespace LinqRunner;

// The self-check's docker stand-in: this binary copied to <dir>/docker. One length-safe record per call (spaces, newlines and leading dashes
// are asserted exactly), scripted answers from <dir>/scenario, and anything else forwarded to the real docker by absolute path.
internal static class DockerStub
{
    private const string FakeId = "sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    internal static int Run(string[] args)
    {
        var directory = Path.GetDirectoryName(Environment.ProcessPath)!;
        var scenario = File.ReadAllLines(Path.Combine(directory, "scenario")).Select(l => l.Split('=', 2)).Where(p => p.Length == 2).ToDictionary(p => p[0], p => p[1]);
        string Get(string key, string fallback) => scenario.TryGetValue(key, out var value) ? value : fallback;
        File.AppendAllText(Path.Combine(directory, "calls.log"), Core.EncodeCall(args));
        File.AppendAllText(Path.Combine(directory, "calls.log"), string.Empty);
        var pulled = File.Exists(Path.Combine(directory, "pulled"));
        switch (args.FirstOrDefault())
        {
            case "info": return int.Parse(Get("info", "0"));
            case "pull":
                {
                    var code = int.Parse(Get("pull", "0"));
                    if (code == 0) File.WriteAllText(Path.Combine(directory, "pulled"), string.Empty);
                    else Console.Error.WriteLine(Regex.Unescape(Get("error", string.Empty)));
                    return code;
                }
            case "image" when args.Length > 1 && args[1] == "inspect":
                if (Get("absent", "0") == "1" && !pulled) return 1;
                if (Get("forward", "0") == "1") return Forward(Get("real", string.Empty), args);
                if (!args.Contains("--format")) return 0;
                var inspect = int.Parse(Get("inspect-format", "0"));
                if (inspect != 0) Console.Error.WriteLine(Regex.Unescape(Get("error", string.Empty)));
                else Console.WriteLine(FakeId);
                return inspect;
            case "build":
                {
                    Console.In.ReadToEnd();
                    var code = int.Parse(Get("build", "0"));
                    var iid = Array.IndexOf(args, "--iidfile");
                    if (code == 0 && iid >= 0 && iid + 1 < args.Length) File.WriteAllText(args[iid + 1], FakeId);
                    return code;
                }
            case "run":
                if (Get("forward", "0") == "1") return Forward(Get("real", string.Empty), args);
                if (Get("started", "0") == "1") Console.WriteLine("RUNNER-STAGE-START");
                if (Get("sleep", "0") != "0")
                {
                    File.WriteAllText(Path.Combine(directory, "sleeping"), string.Empty);
                    Thread.Sleep(TimeSpan.FromSeconds(double.Parse(Get("sleep", "0"))));
                }
                return int.Parse(Get("run", "0"));
            default:
                return Get("forward", "0") == "1" ? Forward(Get("real", string.Empty), args) : 99;
        }
    }

    private static int Forward(string real, string[] args)
    {
        var start = new ProcessStartInfo(real) { UseShellExecute = false };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        process.WaitForExit();
        return process.ExitCode;
    }

    internal static bool IsForbiddenHostTool(string name) => name is "dotnet" or "python" or "python3" or "pip";

    // A host tool the runner must never start: it records the call and fails like a missing program.
    internal static int Forbidden(string name, string[] args)
    {
        var directory = Path.GetDirectoryName(Environment.ProcessPath)!;
        File.AppendAllText(Path.Combine(directory, "host-tool-called"), name + "\n");
        return 127;
    }
}
