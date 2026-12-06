#:property PublishAot=false
#:property NuGetAudit=false
using System.Diagnostics;
using System.Text.Json;

try
{
    if (args.Length != 1) throw new ArgumentException("expected repository root");
    var root = Path.GetFullPath(args[0]);
    var host = Path.Combine(root, "src/Linq.Lite.Build/bin/Debug/net10.0/Linq.Lite.Build.dll");
    var fixture = Path.Combine(root, "tests/CompilerIntegration/Fixture");
    var artifacts = Path.Combine(root, "artifacts");
    var assertions = 0;
    var statuses = 0;
    void Assert(bool condition, string message = "assertion failed")
    {
        assertions++;
        if (!condition) throw new AssertionException(message);
    }
    string Run(int expected, params string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("could not start dotnet");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        Task.WaitAll(stdout, stderr);
        statuses++;
        if (process.ExitCode != expected) throw new AssertionException($"dotnet exit {process.ExitCode}, expected {expected}\n{stdout.Result}\n{stderr.Result}");
        return stdout.Result;
    }
    string Build(string mode, string scenario = "supported")
    {
        var output = Path.Combine(artifacts, mode + "-" + scenario);
        Run(mode == "Strict" ? 1 : 0, host, mode, fixture, output, scenario);
        return output;
    }
    string[] Lines(string s)
    {
        if (s.Length == 0) return [];
        const string separators = "\n\r\v\f\x1c\x1d\x1e\x85\u2028\u2029";
        var normalized = s.Replace("\r\n", "\n");
        var lines = normalized.Split(separators.ToCharArray());
        return separators.Contains(normalized[^1]) ? lines[..^1] : lines;
    }
    var baseline = Build("Baseline"); var soft = Build("Soft"); var strict = Build("Strict");
    var outputs = new[] { Lines(Run(0, Path.Combine(baseline, "Fixture.dll"))), Lines(Run(0, Path.Combine(soft, "Fixture.dll"))) };
    Assert(outputs[0].SkipLast(1).SequenceEqual(outputs[1].SkipLast(1)));
    Assert(outputs[1][^1] == "allocation:0");
    Assert(outputs[0].Contains("null:source"));
    Assert(outputs[0].Contains("typed:True"));
    Assert(!File.Exists(Path.Combine(strict, "Fixture.dll")));
    using (var report = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(soft, "report.json"))))
        Assert(report.RootElement.GetProperty("queries").EnumerateArray().Select(q => q.GetProperty("status").GetString()).SequenceEqual(new[] { "Compiled", "Compiled" }));
    Assert(File.ReadAllText(Path.Combine(soft, "Program.rewritten.cs")).Contains("PocKernel.Execute(numbers)"));
    Assert(File.ReadAllText(Path.Combine(soft, "GeneratedQueries.rewritten.cs")).Contains("PocKernel.Execute(numbers)"));
    var pdb = Run(0, host, "pdb", Path.Combine(soft, "Fixture.pdb"));
    Assert(pdb.Contains("Program.cs:") && pdb.Contains("GeneratedQueries.g.cs:"));
    var old = File.ReadAllBytes(Path.Combine(soft, "report.json"));
    Build("Soft");
    Assert(old.SequenceEqual(File.ReadAllBytes(Path.Combine(soft, "report.json"))), "report is not deterministic");
    var softBad = Build("Soft", "unsupported"); var strictBad = Build("Strict", "unsupported");
    Assert(Run(0, Path.Combine(softBad, "Fixture.dll")).Contains("unknown provider"));
    Assert(File.ReadAllText(Path.Combine(softBad, "report.json")).Contains("Fallback"));
    Assert(File.ReadAllText(Path.Combine(strictBad, "report.json")).Contains("Error"));
    Assert(!File.Exists(Path.Combine(strictBad, "Fixture.dll")));
    Console.WriteLine("PASS: differential results, null, allocation, generator, PDB documents, report determinism, provider modes, fail-closed Strict and stale output");
    Console.WriteLine($"baseline {outputs[0][^1]} optimized {outputs[1][^1]}");
    Console.WriteLine($"verify: {assertions} assertions, {statuses} process-status checks");
    return 0;
}
catch (AssertionException e) { Console.Error.WriteLine("AssertionError: " + e.Message); return 1; }
catch (Exception e) { Console.Error.WriteLine("Error: " + e); return 1; }

sealed class AssertionException(string message) : Exception(message);
