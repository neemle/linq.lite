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
    (int ExitCode, string Stdout, string Stderr) ProcessDotnet(params string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("could not start dotnet");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        Task.WaitAll(stdout, stderr);
        return (process.ExitCode, stdout.Result, stderr.Result);
    }
    string Run(int expected, params string[] arguments)
    {
        var result = ProcessDotnet(arguments);
        statuses++;
        if (result.ExitCode != expected) throw new AssertionException($"dotnet exit {result.ExitCode}, expected {expected}\n{result.Stdout}\n{result.Stderr}");
        return result.Stdout;
    }
    string Build(string mode, string scenario = "supported")
    {
        var output = Path.Combine(artifacts, mode + "-" + scenario);
        Run(mode == "Strict" && scenario == "unsupported" ? 1 : 0, host, mode, fixture, output, scenario);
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
    var outputs = new[] { Lines(Run(0, Path.Combine(baseline, "Fixture.dll"))), Lines(Run(0, Path.Combine(soft, "Fixture.dll"))), Lines(Run(0, Path.Combine(strict, "Fixture.dll"))) };
    Assert(outputs[0].SkipLast(1).SequenceEqual(outputs[1].SkipLast(1)));
    Assert(outputs[0].SkipLast(1).SequenceEqual(outputs[2].SkipLast(1)));
    Assert(outputs[1][^1] == "allocation:0" && outputs[2][^1] == "allocation:0");
    Assert(outputs[0].Contains("null:source"));
    Assert(outputs[0].Contains("typed:True"));
    Assert(File.Exists(Path.Combine(strict, "Fixture.dll")));
    foreach (var output in new[] { soft, strict })
    {
        using var report = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(output, "report.json")));
        var pocQueries = report.RootElement.GetProperty("queries").EnumerateArray().ToArray();
        Assert(pocQueries.Length >= 4 && pocQueries.All(q => q.GetProperty("status").GetString() == "Compiled"));
        Assert(File.Exists(Path.Combine(output, "Program.rewritten.cs")));
        Assert(File.Exists(Path.Combine(output, "GeneratedQueries.rewritten.cs")));
        var pdb = Run(0, host, "pdb", Path.Combine(output, "Fixture.pdb"));
        Assert(pdb.Contains("Program.cs:") && (pdb.Contains("GeneratedQueries.g.cs:") || pdb.Contains("GeneratedQueries.cs:")));
    }
    var old = File.ReadAllBytes(Path.Combine(soft, "report.json"));
    Build("Soft");
    Assert(old.SequenceEqual(File.ReadAllBytes(Path.Combine(soft, "report.json"))), "report is not deterministic");
    var softBad = Build("Soft", "unsupported"); var strictBad = Build("Strict", "unsupported");
    Assert(Run(0, Path.Combine(softBad, "Fixture.dll")).Contains("unknown provider"));
    Assert(File.ReadAllText(Path.Combine(softBad, "report.json")).Contains("Fallback"));
    if (File.Exists(Path.Combine(strictBad, "report.json"))) Assert(File.ReadAllText(Path.Combine(strictBad, "report.json")).Contains("Error"));
    Assert(!File.Exists(Path.Combine(strictBad, "Fixture.dll")));
    Console.WriteLine("PASS: differential results, null, allocation, generator, PDB documents, report determinism, provider modes, fail-closed Strict and stale output");
    Console.WriteLine($"baseline {outputs[0][^1]} optimized {outputs[1][^1]}");

    string CorpusBuild(string name, string mode, string scenario, bool expectSuccess = true)
    {
        var directory = Path.Combine(root, "tests/CompilerIntegration", name);
        var output = Path.Combine(artifacts, name.Replace('/', '-') + "-" + mode);
        var result = ProcessDotnet(host, mode, directory, output, scenario);
        statuses++;
        Assert((result.ExitCode == 0) == expectSuccess, $"{name} {mode}: exit {result.ExitCode}\n{result.Stdout}\n{result.Stderr}");
        if (expectSuccess)
            foreach (var filename in new[] { "Fixture.dll", "Fixture.pdb", "Fixture.runtimeconfig.json", "report.json" })
                Assert(File.Exists(Path.Combine(output, filename)), $"{name} {mode}: missing {filename}");
        else
            Assert(!Directory.EnumerateFileSystemEntries(output).Any(), $"{name} {mode}: Strict left output: {string.Join(", ", Directory.EnumerateFileSystemEntries(output))}");
        return output;
    }
    string[] CorpusOutput(string directory) => Lines(Run(0, Path.Combine(directory, "Fixture.dll")));
    (string[] Lines, long[] Allocations) SeparateAllocation(string[] lines) =>
        (lines.Where(line => !line.StartsWith("allocation:", StringComparison.Ordinal)).ToArray(),
         lines.Where(line => line.StartsWith("allocation:", StringComparison.Ordinal)).Select(line => long.Parse(line["allocation:".Length..], System.Globalization.CultureInfo.InvariantCulture)).ToArray());

    var corpus = new[] { CorpusBuild("Corpus", "Baseline", "supported"), CorpusBuild("Corpus", "Soft", "supported") };
    using var corpusReport = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(corpus[1], "report.json")));
    var queries = corpusReport.RootElement.GetProperty("queries").EnumerateArray().ToArray();
    var corpusDir = Path.Combine(root, "tests/CompilerIntegration/Corpus");
    var entries = new List<string>();
    foreach (var query in queries)
    {
        var location = query.GetProperty("location").GetString()!;
        var separator = location.LastIndexOf(':');
        var source = Path.Combine(corpusDir, location[..separator]);
        Assert(File.Exists(source), $"unexpected query location: {location}");
        var line = int.Parse(location[(separator + 1)..], System.Globalization.CultureInfo.InvariantCulture);
        var shape = Lines(File.ReadAllText(source))[line - 1].Trim();
        entries.Add(location + " " + query.GetProperty("status").GetString() + " " + shape);
    }
    var compiled = queries.Count(q => q.GetProperty("status").GetString() == "Compiled");
    var fallback = queries.Count(q => q.GetProperty("status").GetString() == "Fallback");
    Console.WriteLine($"COVERAGE: compiled={compiled} fallback={fallback} of {queries.Length}");
    Assert(compiled + fallback == queries.Length && queries.Length >= 80, corpusReport.RootElement.ToString());
    var corpusResults = corpus.Select(p => SeparateAllocation(CorpusOutput(p))).ToArray();
    Assert(corpusResults[0].Lines.SequenceEqual(corpusResults[1].Lines), "corpus differential output changed");
    Assert(corpusResults.All(result => result.Allocations.Length == 1), "expected one corpus allocation line per run");
    var baselineAllocation = corpusResults[0].Allocations[0];
    var softAllocation = corpusResults[1].Allocations[0];
    Console.WriteLine($"corpus allocation: baseline {baselineAllocation} soft {softAllocation}");
    Assert(softAllocation <= baselineAllocation, $"corpus allocation: baseline {baselineAllocation} soft {softAllocation}");

    var statusFile = Path.Combine(corpusDir, "expected-status.txt");
    var actualStatus = string.Join("\n", entries) + "\n";
    if (Environment.GetEnvironmentVariable("CORPUS_UPDATE_STATUS") == "1")
    {
        File.WriteAllText(statusFile, actualStatus);
        Console.WriteLine("STATUS TABLE BEGIN\n" + actualStatus + "STATUS TABLE END");
    }
    else
    {
        var expectedStatus = Lines(File.ReadAllText(statusFile));
        var actualLines = Lines(actualStatus);
        for (var index = 0; index < Math.Max(expectedStatus.Length, actualLines.Length); index++)
        {
            var expected = index < expectedStatus.Length ? expectedStatus[index] : "<missing>";
            var actual = index < actualLines.Length ? actualLines[index] : "<missing>";
            Assert(expected == actual, $"corpus status changed at entry {index + 1}: expected {expected}; actual {actual}; engine owner: review and update expected-status.txt");
        }
    }
    var strictQueries = queries.Where(q => q.GetProperty("location").GetString()!.StartsWith("strict-set/", StringComparison.Ordinal)).ToArray();
    Assert(strictQueries.Length > 0, "strict-set must contain reported query sites");
    Assert(strictQueries.All(q => q.GetProperty("status").GetString() == "Compiled"), "strict-set contains non-Compiled query sites");
    var corpusStrict = CorpusBuild("Corpus/strict-set", "Strict", "supported");
    var strictBaseline = CorpusBuild("Corpus/strict-set", "Baseline", "supported");
    var strictResults = new[] { SeparateAllocation(CorpusOutput(strictBaseline)), SeparateAllocation(CorpusOutput(corpusStrict)) };
    Assert(strictResults[0].Lines.SequenceEqual(strictResults[1].Lines), "strict-set differential output changed");
    Assert(strictResults.All(result => result.Allocations.Length == 1), "expected one strict-set allocation line per run");
    Assert(strictResults[1].Allocations[0] <= strictResults[0].Allocations[0], "strict-set allocation increased");

    var badBaseline = CorpusBuild("CorpusUnsupported", "Baseline", "unsupported");
    var badSoft = CorpusBuild("CorpusUnsupported", "Soft", "unsupported");
    CorpusBuild("CorpusUnsupported", "Strict", "unsupported", expectSuccess: false);
    Assert(CorpusOutput(badBaseline).SequenceEqual(CorpusOutput(badSoft)), "unsupported corpus differential output changed");
    using var badReport = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(badSoft, "report.json")));
    var badQueries = badReport.RootElement.GetProperty("queries").EnumerateArray().ToArray();
    Assert(badQueries.Any(q => q.GetProperty("status").GetString() == "Fallback"), badReport.RootElement.ToString());
    Assert(badQueries.Any(q => q.GetProperty("status").GetString() == "Compiled"), badReport.RootElement.ToString());
    Console.WriteLine("PASS: corpus differential output, status table, Strict set and rejection, allocation");
    Console.WriteLine($"verify: {assertions} assertions, {statuses} process-status checks");
    return 0;
}
catch (AssertionException e) { Console.Error.WriteLine("AssertionError: " + e.Message); return 1; }
catch (Exception e) { Console.Error.WriteLine("Error: " + e); return 1; }

sealed class AssertionException(string message) : Exception(message);
