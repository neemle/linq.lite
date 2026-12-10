#:property PublishAot=false
#:property NuGetAudit=false
using System.Diagnostics;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Xml.Linq;
using PlantedFamily = (string Family, string Code, string Class, string Body);
using EvaluatedProject = (System.Collections.Generic.Dictionary<string, string> Properties, string[] ConfigFiles);

try
{
    // Slices of one script (CI runs them as separate jobs, see docs/ci.md): "fixtures" (the first fixture builds), "shard:K" (the corpus sites of shard K, differential Baseline against Soft; writes the shard file),
    // "gate" (merges the shard files: spec matrix, status report and Strict-set rules), "strict-set", "probe" (unsupported, source-defined and generator corpora, framework identity), "measure"
    // (provider builds, efficiency gate, reflection gate), "audit" (the final-audit proofs and their planted mutants), "core" (fixtures, every shard, gate, strict-set, probe, measure: one process) and "all" (core and audit).
    // Arguments: repository root, slice, and optionally the directory of the shard files (default artifacts/shards).
    if (args.Length is not (1 or 2 or 3)) throw new ArgumentException("expected repository root, an optional slice and an optional shard directory");
    var slice = args.Length >= 2 ? args[1] : "all";
    const int ShardCount = 4; // equals Core.ShardCount of the runner; the gate also reads the count from every shard file
    var shardSlice = slice.StartsWith("shard:", StringComparison.Ordinal) && int.TryParse(slice["shard:".Length..], out var shardNumber) && shardNumber >= 1 && shardNumber <= ShardCount ? shardNumber : 0;
    if (slice is not ("all" or "core" or "audit" or "fixtures" or "gate" or "strict-set" or "probe" or "measure") && shardSlice == 0) throw new ArgumentException("unknown slice " + slice);
    var whole = slice is "all" or "core";
    var runFixtures = whole || slice == "fixtures";
    var shardList = whole ? Enumerable.Range(1, ShardCount).ToArray() : shardSlice != 0 ? [shardSlice] : [];
    var runGate = whole || slice == "gate";
    var runStrictSet = whole || slice == "strict-set";
    var runProbe = whole || slice == "probe";
    var runMeasure = whole || slice == "measure";
    var runAudit = slice is "all" or "audit";
    var phase = Stopwatch.StartNew();
    void Phase(string name) { Console.WriteLine($"PHASE {name}: {phase.Elapsed.TotalSeconds:F1} s"); phase.Restart(); }
    var root = Path.GetFullPath(args[0]);
    var host = Path.Combine(root, "src/Linq.Lite.Build/bin/Debug/net10.0/Linq.Lite.Build.dll");
    var fixture = Path.Combine(root, "tests/CompilerIntegration/Fixture");
    var artifacts = Path.Combine(root, "artifacts");
    var assertions = 0;
    var statuses = 0;
    void Assert(bool condition, string message = "assertion failed")
    {
        Interlocked.Increment(ref assertions);
        if (!condition) throw new AssertionException(message);
    }
    const int ProcessLimitMilliseconds = 480000;
    // A child that outlives the call (a build server or a compiler server the build started) can keep the redirected pipes open after the process itself has ended, and a child that hangs would hold the whole script until the job's own limit. So the
    // wait for the process is bounded (the process tree is killed and the call reports exit code -1 with the reason), and so is the wait for the pipes after the process has ended; what the pipes held by then is returned.
    (int ExitCode, string Stdout, string Stderr) ProcessDotnet(params string[] arguments) => RunDotnet(ProcessLimitMilliseconds, arguments);
    // The corpus builds are bounded by the job's own timeout and not by this limit: the time of one shard's corpus phase varies a lot between runs on the same code (275 to 645 s were seen), so a cap below that range would turn runner variance into a red job.
    // A corpus build that hangs is still stopped by the job's timeout, and the log still names the process.
    (int ExitCode, string Stdout, string Stderr) ProcessDotnetUnbounded(params string[] arguments) => RunDotnet(Timeout.Infinite, arguments);
    (int ExitCode, string Stdout, string Stderr) RunDotnet(int limitMilliseconds, string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("could not start dotnet");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        var exited = process.WaitForExit(limitMilliseconds);
        if (!exited) { try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { } process.WaitForExit(); }
        Task.WaitAll([stdout, stderr], 20000);
        var output = stdout.IsCompletedSuccessfully ? stdout.Result : "";
        var error = stderr.IsCompletedSuccessfully ? stderr.Result : "";
        return exited ? (process.ExitCode, output, error) : (-1, output, error + $"\nthe process did not end within {limitMilliseconds / 1000} s and was stopped: dotnet {string.Join(' ', arguments.Select(a => Path.GetFileName(a)))}");
    }
    // The builds of the planted mutant hosts: no build node that outlives the build (its processes can hold the pipes of the build), and no vulnerability query to a feed that a stage container cannot reach (it only costs time there).
    string[] MutantBuildArguments(string project) => ["build", project, "-nologo", "-nodeReuse:false", "-p:NuGetAudit=false"];
    // Hosts built side by side: a stage container has 4 GB (docker/test/runner/Core.cs), and since the host reaches the emitter and its package a build of one copy holds the memory of five projects and a compiler; four at once ran the container out of memory ("Out of memory", exit 134, in the probe job).
    const int MutantHostBuilds = 2;
    // The rewrite host is the project src/Linq.Lite.Build and the projects it references (src/Roslyn, src/Core; LINQ-100 PR 1c moved the front's classifiers and the lambda inliner there; PR 1d-3 added the emitter and the Runtime library). A mutant builds a copy of those five project trees (sources and
    // project files, in the same layout) next to a copy of Directory.Build.props, so that the references between them resolve as they do in the checkout; an edit names the file by its name, which is unique in the three trees.
    string[] HostProjects = ["src/Linq.Lite.Build", "src/Roslyn", "src/Core", "src/Emit", "src/Runtime"];
    void CopyHost(string directory)
    {
        Directory.CreateDirectory(directory);
        File.Copy(Path.Combine(root, "Directory.Build.props"), Path.Combine(directory, "Directory.Build.props"));
        foreach (var project in HostProjects)
            foreach (var path in Directory.EnumerateFiles(Path.Combine(root, project), "*", SearchOption.AllDirectories).Where(f => (f.EndsWith(".cs", StringComparison.Ordinal) || f.EndsWith(".csproj", StringComparison.Ordinal)) && !Path.GetRelativePath(root, f).Split(Path.DirectorySeparatorChar).Any(c => c is "bin" or "obj")))
            {
                var target = Path.Combine(directory, Path.GetRelativePath(root, path));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(path, target);
            }
    }
    string HostFile(string directory, string name)
    {
        var found = HostProjects.SelectMany(project => Directory.EnumerateFiles(Path.Combine(directory, project), name, SearchOption.AllDirectories)).ToArray();
        if (found.Length != 1) throw new AssertionException($"mutant source {name} must be one file of the host, found {found.Length}");
        return found[0];
    }
    string HostProject(string directory) => Path.Combine(directory, "src/Linq.Lite.Build/Linq.Lite.Build.csproj");
    string HostDll(string directory) => Path.Combine(directory, "src/Linq.Lite.Build/bin/Debug/net10.0/Linq.Lite.Build.dll");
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
    if (runFixtures) {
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
    var fixtureSources = new[] { soft, strict }.SelectMany(o => Directory.EnumerateFiles(o, "*.rewritten.cs", SearchOption.AllDirectories)).ToArray();
    Assert(fixtureSources.Length > 0 && fixtureSources.Sum(ReflectionGate.ScanSource) == 0, "fixtures: no rewritten source, or the reflection gate found banned references in it");
    // The generated helpers are compiled in memory by the host; it also writes their source as LinqLiteGenerated.rewritten.cs, and that file is scanned like every rewritten file (it must exist where a site was compiled).
    Assert(fixtureSources.Any(path => Path.GetFileName(path) == "LinqLiteGenerated.rewritten.cs"), "fixtures: the host wrote no generated helper source, so the reflection gate did not scan the helpers");
    // Planted violations: the gate must fail on a helper source that holds a GetType or GetTypeHandle call (any object-to-type capability), an Activator, a System.Reflection use or a MakeGenericType call, and must pass an indexer loop.
    var plantedDirectory = Path.Combine(artifacts, "reflection-planted");
    Directory.CreateDirectory(plantedDirectory);
    var plantedPath = Path.Combine(plantedDirectory, "LinqLiteGenerated.rewritten.cs");
    foreach (var violation in new[] { "if (__plist.GetType() == typeof(global::System.Collections.Generic.List<int>)) return;", "if (global::System.Type.GetTypeHandle(__plist).Equals(typeof(int).TypeHandle)) return;", "var o = global::System.Activator.CreateInstance(typeof(int));", "var m = typeof(int).GetMethod(\"ToString\");", "var t = typeof(System.Collections.Generic.List<>).MakeGenericType(typeof(int));", "var a = global::System.Reflection.Assembly.GetExecutingAssembly();" })
    {
        File.WriteAllText(plantedPath, "internal static class Planted { static void F(System.Collections.Generic.IList<int> __plist) { " + violation + " } }\n");
        Assert(ReflectionGate.ScanSource(plantedPath) >= 1, "reflection gate planted violation not caught: " + violation);
    }
    string[] furtherCalls =
    [
        "__t.GetConstructor(null)", "__t.GetConstructors()", "__t.GetMember(\"x\")", "__t.GetMembers()",
        "__t.GetNestedType(\"x\")", "__t.GetNestedTypes()", "__t.GetInterface(\"x\")",
        "__t.GetRuntimeMethod(\"x\", null)", "__t.GetRuntimeMethods()", "__t.GetRuntimeProperty(\"x\")",
        "__t.GetRuntimeProperties()", "__t.GetRuntimeField(\"x\")", "__t.GetRuntimeFields()",
        "__t.GetRuntimeEvent(\"x\")", "__t.GetRuntimeEvents()", "__t.GetRuntimeInterfaceMap(null)",
        "__t.GetTypeInfo()", "__t.MakeArrayType()", "global::System.Array.CreateInstance(__t, 1)",
        "global::System.Array.CreateInstanceFromArrayType(__t, 1)",
    ];
    foreach (var call in furtherCalls)
    {
        File.WriteAllText(plantedPath,
            "internal static class Planted { static void F(System.Type __t) { var __x = " + call + "; } }\n");
        Assert(ReflectionGate.ScanSource(plantedPath) >= 1, "reflection gate planted violation not caught: " + call);
    }
    File.WriteAllText(plantedPath, "internal static class Planted { static void F(System.Collections.Generic.IList<int> __plist, int[] __array) { for (int __i = 0; __i < __array.Length; __i++) __array[__i] = __plist[__i]; } }\n");
    Assert(ReflectionGate.ScanSource(plantedPath) == 0, "reflection gate flags an indexer loop");
    Directory.Delete(plantedDirectory, true);
    Phase("fixture builds and differential");
    }

    string CorpusBuild(string name, string mode, string scenario, bool expectSuccess = true, string? label = null)
    {
        var directory = Path.IsPathRooted(name) ? name : Path.Combine(root, "tests/CompilerIntegration", name);
        var output = Path.Combine(artifacts, (label ?? name).Replace('/', '-') + "-" + mode);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var result = ProcessDotnetUnbounded(host, mode, directory, output, scenario);
        // The aggregate cost of composing the helpers and where the host's time went, printed by the host, go into the log next to the PHASE lines, and the time of this build alone (the two builds of a shard run side by side, so the PHASE line of the shard is the longer of them).
        foreach (var line in result.Stdout.Split('\n').Where(l => l.StartsWith("EMIT-COST", StringComparison.Ordinal) || l.StartsWith("HOST-COST", StringComparison.Ordinal))) Console.WriteLine($"{line.TrimEnd()} ({label ?? name} {mode})");
        Console.WriteLine($"BUILD-TIME {label ?? name} {mode}: {clock.Elapsed.TotalSeconds:F1} s");
        Interlocked.Increment(ref statuses);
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

    var corpusDir = Path.Combine(root, "tests/CompilerIntegration/Corpus");
    var shardDirectory = args.Length == 3 ? Path.GetFullPath(args[2]) : Path.Combine(artifacts, "shards");
    // The corpus is partitioned by case file. A case file lives in a family folder under Corpus/ (ordering/, grouping-joins/, ...) and declares at least one entry method, marked [CorpusEntry]; the shard fixture calls the entry
    // methods of its files itself (a generated file, below), so no registry has to be edited when a file is added. Every file directly under Corpus/ and the strict-set host are base files: support types, the output helpers,
    // Program.cs; they are compiled into every shard and their sites are owned by shard 1. The case files are spread over the shards by weight (their cost, below), largest first, each to the lightest shard so far: balanced, and
    // computed from the files themselves (no table to maintain; the shard files carry the tree digest, so a shard file of another corpus is refused).
    var entryPattern = new Regex(@"\[CorpusEntry\]\s*(?:(?:internal|private|public)\s+)?static\s+void\s+(\w+)\s*\(\s*\)", RegexOptions.CultureInvariant);
    // The cost of a file is its length in characters. The corpus phase of a shard (the Baseline and the Soft build together) tracks the size of the case files it holds much better than it tracks the sites of a member times its size, which is what the weight was
    // before and which left some shards much lighter than others; composing the sites is a small share of the phase, so the number of composed sites is not the cost; and the phase varies a lot from run to run on the same code, so a single shard can read high.
    long Weight(string text) => Math.Max(text.Length, 1);
    List<(string File, string[] Entries, int Shard)> Partition()
    {
        var files = Directory.EnumerateFiles(corpusDir, "*.cs", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(corpusDir, f).Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal).ToArray();
        var cases = new List<(string File, string[] Entries, long Weight)>();
        var result = new List<(string, string[], int)>();
        foreach (var file in files)
        {
            var isBase = !file.Contains('/') || file.StartsWith("strict-set/", StringComparison.Ordinal);
            var text = File.ReadAllText(Path.Combine(corpusDir, file));
            var entries = entryPattern.Matches(text).Select(m => m.Groups[1].Value).Distinct().ToArray();
            if (isBase) { Assert(entries.Length == 0, "a base file declares an entry method (move it into a family folder): " + file); result.Add((file, entries, 1)); }
            else { Assert(entries.Length != 0, "a case file declares no [CorpusEntry] method, so its rows would never run: " + file); cases.Add((file, entries, Weight(text))); }
        }
        var load = new long[ShardCount];
        foreach (var (file, entries, weight) in cases.OrderByDescending(c => c.Weight).ThenBy(c => c.File, StringComparer.Ordinal))
        {
            var lightest = Array.IndexOf(load, load.Min());
            load[lightest] += weight;
            result.Add((file, entries, lightest + 1));
        }
        var allEntries = result.SelectMany(r => r.Item2).ToArray();
        Assert(allEntries.Distinct(StringComparer.Ordinal).Count() == allEntries.Length, "two case files declare the same entry method: " + string.Join(", ", allEntries.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key)));
        return result.OrderBy(r => r.Item1, StringComparer.Ordinal).ToList();
    }
    var parts = Partition();
    // What a shard file was computed from: the corpus, the compiler host and the runtime sources, and this script. A shard file of another tree (an old local run) is refused by the gate.
    string TreeDigest()
    {
        using var hash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        var roots = new[] { "tests/CompilerIntegration/Corpus", "src/Linq.Lite.Build", "src/Roslyn", "src/Core", "src/Emit", "src/Runtime", "src/Linq.Lite", "eng/scripts/Verify.cs" };
        foreach (var file in roots.SelectMany(r => File.Exists(Path.Combine(root, r)) ? [Path.Combine(root, r)] : Directory.EnumerateFiles(Path.Combine(root, r), "*", SearchOption.AllDirectories))
                     .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/')).Where(f => !f.Split('/').Any(c => c is "bin" or "obj") && (f.EndsWith(".cs", StringComparison.Ordinal) || f.EndsWith(".csproj", StringComparison.Ordinal))).OrderBy(f => f, StringComparer.Ordinal))
        {
            hash.AppendData(System.Text.Encoding.UTF8.GetBytes(file + "\0"));
            hash.AppendData(File.ReadAllBytes(Path.Combine(root, file)));
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }
    IEnumerable<string> Owned(int shard) => parts.Where(part => part.Entries.Length != 0 ? part.Shard == shard : shard == 1).Select(part => part.File);
    string SiteFile(string location) => location[..location.LastIndexOf(':')];
    int SiteLine(string location) => int.Parse(location[(location.LastIndexOf(':') + 1)..], System.Globalization.CultureInfo.InvariantCulture);
    foreach (var shard in shardList)
    {
        // The fixture of a shard: the base files, its case files and a generated file that calls their entry methods (the Extra partial method of Program.cs), in the order of the file paths.
        var shardFixtureDirectory = Path.Combine(artifacts, "corpus-shard-" + shard);
        if (Directory.Exists(shardFixtureDirectory)) Directory.Delete(shardFixtureDirectory, true);
        foreach (var part in parts.Where(part => part.Entries.Length == 0 || part.Shard == shard))
        {
            var target = Path.Combine(shardFixtureDirectory, part.File);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(corpusDir, part.File), target);
        }
        File.WriteAllText(Path.Combine(shardFixtureDirectory, "CorpusEntries.g.cs"), "internal static partial class Program\n{\n    static partial void Extra()\n    {\n" + string.Concat(parts.Where(part => part.Entries.Length != 0 && part.Shard == shard).SelectMany(part => part.Entries).Select(name => "        " + name + "();\n")) + "    }\n}\n");
        // The two builds are independent processes; they run side by side.
        var corpusBuilds = new[] { Task.Run(() => CorpusBuild(shardFixtureDirectory, "Baseline", "supported", label: "corpus-shard-" + shard)), Task.Run(() => CorpusBuild(shardFixtureDirectory, "Soft", "supported", label: "corpus-shard-" + shard)) };
        Task.WaitAll(corpusBuilds);
        var corpus = corpusBuilds.Select(t => t.Result).ToArray();
        Phase($"shard {shard}: corpus Baseline and Soft builds");
        using var corpusReport = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(corpus[1], "report.json")));
        var owned = Owned(shard).ToHashSet(StringComparer.Ordinal);
        var queries = corpusReport.RootElement.GetProperty("queries").EnumerateArray().Where(q => owned.Contains(SiteFile(q.GetProperty("location").GetString()!))).ToArray();
        var compiled = queries.Count(q => q.GetProperty("status").GetString() == "Compiled");
        var fallback = queries.Count(q => q.GetProperty("status").GetString() == "Fallback");
        Console.WriteLine($"COVERAGE shard {shard}: compiled={compiled} fallback={fallback} of {queries.Length} ({owned.Count} files)");
        foreach (var query in queries.Where(q => q.GetProperty("status").GetString() == "Fallback"))
            Console.WriteLine("FALLBACK-REASON: " + query.GetProperty("location").GetString() + ": " + query.GetProperty("reason").GetString());
        Assert(compiled + fallback == queries.Length && queries.Length >= 1, "shard " + shard + " reported no usable site");
        var corpusResults = corpus.Select(c => SeparateAllocation(CorpusOutput(c))).ToArray();
        Assert(corpusResults[0].Lines.SequenceEqual(corpusResults[1].Lines), $"corpus shard {shard} differential output changed: " + string.Join(" || ", corpusResults[0].Lines.Zip(corpusResults[1].Lines, (plain, rewritten) => plain == rewritten ? null : "plain=" + plain + " rewritten=" + rewritten).Where(line => line != null)));
        Assert(corpusResults.All(result => result.Allocations.Length == 1), "expected one corpus allocation line per run");
        var baselineAllocation = corpusResults[0].Allocations[0];
        var softAllocation = corpusResults[1].Allocations[0];
        Console.WriteLine($"corpus shard {shard} allocation: baseline {baselineAllocation} soft {softAllocation}");
        // The reflection gate over the sources this shard generated (the measure job scans the ones of its own projects).
        var shardSources = Directory.EnumerateFiles(corpus[1], "*.rewritten.cs", SearchOption.AllDirectories).ToArray();
        Assert(shardSources.Length > 0 && shardSources.Sum(ReflectionGate.ScanSource) == 0, $"corpus shard {shard}: no rewritten source, or the reflection gate found banned references in it");
        Assert(shardSources.Any(path => Path.GetFileName(path) == "LinqLiteGenerated.rewritten.cs"), $"corpus shard {shard}: the host wrote no generated helper source, so the reflection gate did not scan the helpers");
        Assert(softAllocation <= baselineAllocation, $"corpus shard {shard} allocation: baseline {baselineAllocation} soft {softAllocation}");
        // The shard file: what the gate merges. It names the files it owns, so a missing, duplicated or foreign file is detected there.
        Directory.CreateDirectory(shardDirectory);
        File.WriteAllText(Path.Combine(shardDirectory, $"shard-{shard}.json"), "{\"shard\":" + shard + ",\"shards\":" + ShardCount + ",\"tree\":\"" + TreeDigest() + "\",\"files\":" + JsonSerializer.Serialize(owned.OrderBy(f => f, StringComparer.Ordinal).ToArray()) + ",\"queries\":[" + string.Join(",", queries.Select(q => q.GetRawText())) + "]}\n");
        Phase($"shard {shard}: differential, markers, shard file");
    }
    if (runGate)
    {
    // The merge of the shard files: every shard present once, the files exactly the partition of the corpus, the sites in one stable order (file, line, report order).
    var treeDigest = TreeDigest();
    var mergedQueries = new List<JsonElement>();
    var seenFiles = new HashSet<string>(StringComparer.Ordinal);
    for (var shard = 1; shard <= ShardCount; shard++)
    {
        var shardPath = Path.Combine(shardDirectory, $"shard-{shard}.json");
        Assert(File.Exists(shardPath), "missing shard file " + shardPath + " (the job of that shard did not run or did not succeed)");
        var shardDocument = JsonDocument.Parse(File.ReadAllBytes(shardPath));
        Assert(shardDocument.RootElement.GetProperty("shard").GetInt32() == shard && shardDocument.RootElement.GetProperty("shards").GetInt32() == ShardCount, $"shard file {shard} names another shard or shard count");
        Assert(shardDocument.RootElement.GetProperty("tree").GetString() == treeDigest, $"shard file {shard} was computed from another tree (corpus, compiler host, runtime sources or Verify.cs differ)");
        var shardFiles = shardDocument.RootElement.GetProperty("files").EnumerateArray().Select(f => f.GetString()!).ToArray();
        Assert(shardFiles.SequenceEqual(Owned(shard).OrderBy(f => f, StringComparer.Ordinal)), $"shard {shard} owns other files than the partition of the corpus assigns (the corpus changed after the shard ran?)");
        foreach (var file in shardFiles) Assert(seenFiles.Add(file), "file in two shards: " + file);
        foreach (var query in shardDocument.RootElement.GetProperty("queries").EnumerateArray())
        {
            Assert(shardFiles.Contains(SiteFile(query.GetProperty("location").GetString()!)), "shard " + shard + " reports a site of a file it does not own: " + query.GetProperty("location").GetString());
            mergedQueries.Add(query);
        }
    }
    Assert(seenFiles.SetEquals(parts.Select(part => part.File)), "the shards do not cover the corpus files exactly");
    var queries = mergedQueries.Select((q, index) => (Query: q, Index: index)).OrderBy(x => SiteFile(x.Query.GetProperty("location").GetString()!), StringComparer.Ordinal).ThenBy(x => SiteLine(x.Query.GetProperty("location").GetString()!)).ThenBy(x => x.Index).Select(x => x.Query).ToArray();
    var gateCompiled = queries.Count(q => q.GetProperty("status").GetString() == "Compiled");
    var gateFallback = queries.Count(q => q.GetProperty("status").GetString() == "Fallback");
    Console.WriteLine($"COVERAGE: compiled={gateCompiled} fallback={gateFallback} of {queries.Length}");
    Assert(gateCompiled + gateFallback == queries.Length && queries.Length > 0, "merged corpus sites: " + queries.Length);
    Phase("gate: merge of the shard files");
    // The conformance matrix is generated from the spec, the pinned System.Linq and this corpus; a listed operator without a corpus row fails the gate.
    string[] Strings(JsonElement element, string name) => element.TryGetProperty(name, out var value) ? value.EnumerateArray().Select(item => item.GetString()!).ToArray() : [];
    var matrixSites = queries.Select(q => new SpecMatrix.Site(q.GetProperty("location").GetString()!, q.GetProperty("status").GetString()!, q.GetProperty("reason").GetString() ?? "", Strings(q, "operators"), Strings(q, "clauses"), Strings(q, "context"))).ToArray();
    var corpusLines = Directory.EnumerateFiles(corpusDir, "*.cs", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal).SelectMany(File.ReadAllLines).ToArray();
    var matrix = SpecMatrix.Build(File.ReadAllText(Path.Combine(root, "Linq.Lite-Specification.md")), matrixSites, corpusLines);
    foreach (var failure in matrix.Failures) Console.Error.WriteLine("SPEC-MATRIX: " + failure);
    // The matrix is a product of the run, not a committed file: the gate prints it between two marker lines, the runner takes it from there, CI uploads it and the benchmark publication puts it beside the benchmark report.
    // Only the substantive checks fail the gate (an operator of the specification without a corpus row, an overload the pinned System.Linq does not have): matrix.Failures.
    Console.WriteLine("SPEC MATRIX DOCUMENT BEGIN\n" + matrix.Document + "SPEC MATRIX DOCUMENT END");
    // The status of every site as the engine reported it: informational, published beside the matrix, never compared with anything committed.
    var statusReport = new System.Text.StringBuilder("# Corpus site status (generated)\n\nGenerated by the integration gate of every CI run from the Soft reports of the corpus shards; informational, not compared with anything. `lambdas`: what became of the lambda arguments of the helper (none, inlined, delegate, partial, retried).\n\n| site | status | lambdas | reason |\n|---|---|---|---|\n");
    foreach (var query in queries)
        statusReport.Append("| ").Append(query.GetProperty("location").GetString()!.Replace('|', '/')).Append(" | ").Append(query.GetProperty("status").GetString()).Append(" | ").Append(query.TryGetProperty("lambdas", out var lambdasValue) ? lambdasValue.GetString() : "-").Append(" | ").Append((query.GetProperty("reason").GetString() ?? "").Replace('|', '/').Replace('\n', ' ')).Append(" |\n");
    Console.WriteLine("CORPUS STATUS REPORT BEGIN\n" + statusReport + "CORPUS STATUS REPORT END");
    Assert(matrix.Failures.Count == 0, "spec conformance matrix: " + string.Join(" | ", matrix.Failures.Take(40)) + (matrix.Failures.Count > 40 ? $" | and {matrix.Failures.Count - 40} more" : ""));
    Phase("gate: conformance matrix");
    var strictQueries = queries.Where(q => q.GetProperty("location").GetString()!.StartsWith("strict-set/", StringComparison.Ordinal)).ToArray();
    Assert(strictQueries.Length > 0, "strict-set must contain reported query sites");
    Assert(strictQueries.All(q => q.GetProperty("status").GetString() == "Compiled"), "strict-set contains non-Compiled query sites");
    }
    if (runStrictSet)
    {
    var corpusStrict = CorpusBuild("Corpus/strict-set", "Strict", "supported");
    var strictBaseline = CorpusBuild("Corpus/strict-set", "Baseline", "supported");
    var strictResults = new[] { SeparateAllocation(CorpusOutput(strictBaseline)), SeparateAllocation(CorpusOutput(corpusStrict)) };
    Assert(strictResults[0].Lines.SequenceEqual(strictResults[1].Lines), "strict-set differential output changed");
    Assert(strictResults.All(result => result.Allocations.Length == 1), "expected one strict-set allocation line per run");
    Assert(strictResults[1].Allocations[0] <= strictResults[0].Allocations[0], "strict-set allocation increased");

    Phase("strict-set");
    }
    if (runProbe)
    {
    var badBaseline = CorpusBuild("CorpusUnsupported", "Baseline", "unsupported");
    var badSoft = CorpusBuild("CorpusUnsupported", "Soft", "unsupported");
    CorpusBuild("CorpusUnsupported", "Strict", "unsupported", expectSuccess: false);
    Assert(CorpusOutput(badBaseline).SequenceEqual(CorpusOutput(badSoft)), "unsupported corpus differential output changed");
    using var badReport = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(badSoft, "report.json")));
    var badQueries = badReport.RootElement.GetProperty("queries").EnumerateArray().ToArray();
    Assert(badQueries.Any(q => q.GetProperty("status").GetString() == "Fallback"), badReport.RootElement.ToString());
    Assert(badQueries.Any(q => q.GetProperty("status").GetString() == "Compiled"), badReport.RootElement.ToString());
    // The framework identity the planner compares (name and public key token) is read from the real assemblies of the pinned SDK, not remembered.
    {
        string Token(string path) => Convert.ToHexString(System.Reflection.AssemblyName.GetAssemblyName(path).GetPublicKeyToken() ?? []).ToLowerInvariant();
        var runtimeDirectory = System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory();
        var dotnetRoot = Path.GetFullPath(Path.Combine(runtimeDirectory, "..", "..", ".."));
        // The identity the host compares is its own constant (FrameworkLinq, shared by the source audit and the final audit); the pinned SDK must agree with it for every assembly it lists.
        var identityType = System.Reflection.Assembly.LoadFrom(host).GetType("FrameworkLinq", throwOnError: true)!;
        var hostToken = Convert.ToHexString((byte[])identityType.GetField("KeyToken", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.GetValue(null)!).ToLowerInvariant();
        var hostAssemblies = (string[])identityType.GetField("Assemblies", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.GetValue(null)!;
        foreach (var listed in hostAssemblies.Where(a => a != "System.Core"))
        {
            var listedPath = Directory.EnumerateFiles(Path.Combine(dotnetRoot, "packs"), listed + ".dll", SearchOption.AllDirectories).FirstOrDefault(p => p.Contains("Microsoft.NETCore.App.Ref", StringComparison.Ordinal));
            Assert(listedPath != null && Token(listedPath) == hostToken, $"framework LINQ assembly {listed}: key token {(listedPath == null ? "missing" : Token(listedPath))} differs from the host constant {hostToken}");
        }
        var implementation = Path.Combine(runtimeDirectory, "System.Linq.dll");
        var reference = Directory.EnumerateFiles(Path.Combine(dotnetRoot, "packs"), "System.Linq.dll", SearchOption.AllDirectories).FirstOrDefault(p => p.Contains("Microsoft.NETCore.App.Ref", StringComparison.Ordinal));
        var coreLib = Path.Combine(runtimeDirectory, "System.Private.CoreLib.dll");
        Console.WriteLine($"FRAMEWORK-KEY: System.Linq implementation={Token(implementation)} reference={(reference == null ? "missing" : Token(reference))} System.Private.CoreLib={Token(coreLib)}");
        Assert(reference != null && Token(implementation) == hostToken && Token(reference) == hostToken, "System.Linq public key token differs from the one the planner compares");
    }
    // A project-defined System.Linq.Enumerable is the project's own code: identical output, and no query site may be rewritten.
    var ownBaseline = CorpusBuild("CorpusSourceDefined", "Baseline", "supported");
    var ownSoft = CorpusBuild("CorpusSourceDefined", "Soft", "supported");
    Assert(CorpusOutput(ownBaseline).SequenceEqual(CorpusOutput(ownSoft)), "source-defined System.Linq.Enumerable output changed");
    Assert(CorpusOutput(ownSoft).Contains("minby:7") && CorpusOutput(ownSoft).Contains("explicit:7"), "source-defined System.Linq.Enumerable was not called: " + string.Join("|", CorpusOutput(ownSoft)));
    using var ownReport = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(ownSoft, "report.json")));
    Assert(!ownReport.RootElement.GetProperty("queries").EnumerateArray().Any(q => q.GetProperty("status").GetString() == "Compiled"), "a project-defined LINQ call was compiled: " + ownReport.RootElement);
    // Generators are sources for the planner but still LINQ for the Strict audit (FR-013): Soft runs them unchanged, Strict reports LL9002 for each use.
    foreach (var name in new[] { "CorpusStrictRange", "CorpusStrictRangeGroup" })
    {
        var generatorBaseline = CorpusBuild(name, "Baseline", "supported");
        var generatorSoft = CorpusBuild(name, "Soft", "supported");
        Assert(CorpusOutput(generatorBaseline).SequenceEqual(CorpusOutput(generatorSoft)), name + " Soft output changed");
        var generatorStrict = ProcessDotnetUnbounded(host, "Strict", Path.Combine(root, "tests/CompilerIntegration", name), Path.Combine(artifacts, name + "-Strict"), "supported");
        var audit = Lines(generatorStrict.Stderr).Where(line => line.Contains("LL9002", StringComparison.Ordinal)).ToArray();
        Assert(generatorStrict.ExitCode != 0 && audit.Length > 0, $"{name} Strict: exit {generatorStrict.ExitCode}, {audit.Length} LL9002 lines, expected at least one\n{generatorStrict.Stdout}\n{generatorStrict.Stderr}");
    }
    Phase("unsupported, source-defined and generator corpora");
    // Capture timing of the lambda inlining (batch 24): the fixture reads and writes variables of the enclosing method in ways the BCL observes at each call of a lambda. The real host must print what the BCL
    // prints; a host in which one exactness rule of LambdaInliner is removed must print something else (each planted mutant must be detected, or the rows prove nothing).
    var captureBaseline = CorpusBuild("CorpusCapture", "Baseline", "supported");
    var captureSoft = CorpusBuild("CorpusCapture", "Soft", "supported");
    var captureExpected = CorpusOutput(captureBaseline);
    Assert(captureExpected.Length > 0 && captureExpected.SequenceEqual(CorpusOutput(captureSoft)), "capture fixture: the rewritten program differs from the plain one: " + string.Join(" | ", CorpusOutput(captureSoft)));
    // What the report says about the lambdas of each row (a trailing marker comment of the form `// row:name` in the fixture names the row): the real host decides per row, a mutant that loses an exactness rule must decide otherwise.
    Dictionary<string, string> CaptureRows(string reportDirectory)
    {
        var source = File.ReadAllLines(Path.Combine(root, "tests/CompilerIntegration/CorpusCapture/Program.cs"));
        using var document = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(reportDirectory, "report.json")));
        var rows = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < source.Length; index++)
        {
            var marker = Regex.Match(source[index], @"// row:([\w-]+)\s*$");
            if (!marker.Success) continue;
            var values = document.RootElement.GetProperty("queries").EnumerateArray()
                .Where(q => q.GetProperty("location").GetString()!.EndsWith("Program.cs:" + (index + 1), StringComparison.Ordinal))
                .Select(q => q.TryGetProperty("lambdas", out var value) ? value.GetString()! : "<absent>").Distinct().ToArray();
            rows[marker.Groups[1].Value] = values.Length == 0 ? "<no site>" : string.Join("+", values);
        }
        return rows;
    }
    var captureLambdas = CaptureRows(captureSoft);
    // A variable that two sites of a member read is inlined at both, whichever site is planned first (the argument of a rewritten call is no write); a variable another site's lambda writes keeps the delegate at both.
    foreach (var (row, expected) in new[] { ("earlier-read-a", "inlined"), ("earlier-read-b", "inlined"), ("earlier-write-a", "delegate"), ("earlier-write-b", "delegate") })
        Assert(captureLambdas.GetValueOrDefault(row) == expected, $"capture row {row}: the lambdas are {captureLambdas.GetValueOrDefault(row)}, expected {expected}");
    // Each planted mutant removes one exactness rule of the inliner or the planner (an edit of one source file of the host). Its own witnesses must change: a line of the program output that starts with the witness name, or the `lambdas`
    // report of the row of that name. A mutant is not credited for what another mutant or another rule changes.
    var captureMutants = new (string Name, (string File, string From, string To)[] Edits, string[] Witnesses)[]
    {
        ("a variable another lambda writes is copied into the helper", [("LambdaInliner.cs", "if (nested ? IsWriteContext(id) : IsAddressTaken(id)) return true;", "if (nested ? false : IsAddressTaken(id)) return true;")], ["other-lambda"]),
        ("a mutable struct is copied into the helper", [("LambdaInliner.cs", "return type is INamedTypeSymbol { IsReadOnly: true, IsRefLikeType: false };", "return true;")], ["struct"]),
        ("a lambda that writes its own capture is inlined", [("LambdaInliner.cs", "if (nested ? IsWriteContext(id) : IsAddressTaken(id)) return true;", "if (nested ? false : IsAddressTaken(id)) return true;"), ("LambdaInliner.cs", "private bool LocalTarget(ExpressionSyntax target) =>", "private bool LocalTarget(ExpressionSyntax target) => true; private bool UnusedLocalTarget(ExpressionSyntax target) =>")], ["self", "running"]),
        ("a constant local is replaced by a bare literal", [("LambdaInliner.cs", "case ILocalSymbol { IsConst: true }: return Fail(node);", "case ILocalSymbol { IsConst: true } mutantConstant when mutantConstant.ConstantValue != null: return SyntaxFactory.ParseExpression(SymbolDisplay.FormatPrimitive(mutantConstant.ConstantValue, quoteStrings: true, useHexadecimalNumbers: false)!).WithTriviaFrom(node);")], ["const"]),
        ("captured values are passed before the other arguments", [("QueryPlanner.cs", "parameters.AddRange(captureParameters);", "parameters.InsertRange(1, captureParameters);"), ("QueryPlanner.cs", "arguments.AddRange(captureArguments);", "arguments.InsertRange(1, captureArguments);")], ["later"]),
        ("a call that omits a caller-info argument is moved", [("LambdaInliner.cs", "if (OmitsCallerInfo(method.Parameters, node.ArgumentList.Arguments.Count)) return Fail(node);", "")], ["caller"]),
        ("a parameter of a primary constructor is copied", [("LambdaInliner.cs", " || IsPrimaryConstructorParameter(symbol)) return Fail(node);", ") return Fail(node);")], ["primary"]),
        ("an in alias to a captured variable is not seen", [("LambdaInliner.cs", "or SyntaxKind.OutKeyword or SyntaxKind.InKeyword || PassedByReference(argument))", "or SyntaxKind.OutKeyword)")], ["in-alias"]),
        ("an implicit in argument is not seen", [("LambdaInliner.cs", " || PassedByReference(argument))", ")")], ["in-implicit"]),
        ("a ref extension receiver is not seen", [("LambdaInliner.cs", "reduced.Parameters[0].RefKind != RefKind.None) return true;", "reduced.Parameters[0].RefKind != RefKind.None && false) return true;")], ["ref-ext"]),
        ("every symbol counts as accessible", [("LambdaInliner.cs", "private bool Accessible(ISymbol symbol) =>", "private bool Accessible(ISymbol symbol) => true; private bool UnusedAccessible(ISymbol symbol) =>")], ["private"]),
        ("every symbol counts as declared inside the lambda", [("LambdaInliner.cs", "private bool Inside(ISymbol symbol) =>", "private bool Inside(ISymbol symbol) => true; private bool UnusedInside(ISymbol symbol) =>")], ["plain"]),
        ("a lambda under a warning suppression is moved", [("LambdaInliner.cs", "if (WarningsSuppressedAt(lambda) || InObsoleteContext(lambda)) return null;", "if (InObsoleteContext(lambda)) return null;")], ["pragma"]),
        ("a lambda in an obsolete member is moved", [("LambdaInliner.cs", "if (WarningsSuppressedAt(lambda) || InObsoleteContext(lambda)) return null;", "if (WarningsSuppressedAt(lambda)) return null;")], ["obsolete"]),
    };
    string OutputRow(string[] output, string name) => output.FirstOrDefault(line => line.StartsWith(name + ":", StringComparison.Ordinal)) ?? "<no line>";
    var captureRoot = Path.Combine(Path.GetTempPath(), "linqlite-capture-" + Guid.NewGuid().ToString("N"));
    try
    {
        // Each mutant is its own copy of the host: they build and run side by side (MutantHostBuilds at a time).
        var gate = new SemaphoreSlim(MutantHostBuilds);
        var mutantRuns = captureMutants.Select((mutant, index) => Task.Run(() =>
        {
            gate.Wait();
            try
            {
                var directory = Path.Combine(captureRoot, "host-" + index);
                Console.WriteLine($"CAPTURE-MUTANT start: {mutant.Name}");
                CopyHost(directory);
                foreach (var (file, from, to) in mutant.Edits)
                {
                    var path = HostFile(directory, file);
                    var text = File.ReadAllText(path);
                    if (text.Split(from).Length != 2) return $"capture mutant '{mutant.Name}': {file} must contain exactly one {from}";
                    File.WriteAllText(path, text.Replace(from, to, StringComparison.Ordinal));
                }
                var built = ProcessDotnet(MutantBuildArguments(HostProject(directory)));
                Interlocked.Increment(ref statuses);
                if (built.ExitCode != 0) return $"capture mutant '{mutant.Name}' did not build\n{built.Stdout}";
                var outputDirectory = Path.Combine(artifacts, "CorpusCapture-mutant-" + index);
                var rewritten = ProcessDotnet(HostDll(directory), "Soft", Path.Combine(root, "tests/CompilerIntegration/CorpusCapture"), outputDirectory, "supported");
                Interlocked.Increment(ref statuses);
                if (rewritten.ExitCode != 0) return $"capture mutant '{mutant.Name}': the host failed on the fixture (exit {rewritten.ExitCode})";
                var mutantOutput = CorpusOutput(outputDirectory);
                var mutantLambdas = CaptureRows(outputDirectory);
                var unchanged = mutant.Witnesses.Where(witness => OutputRow(mutantOutput, witness) == OutputRow(captureExpected, witness) && mutantLambdas.GetValueOrDefault(witness) == captureLambdas.GetValueOrDefault(witness)).ToArray();
                if (unchanged.Length != 0) return $"capture mutant '{mutant.Name}' was not detected: the witness row(s) {string.Join(", ", unchanged)} print what the BCL prints and report what the real host reports";
                Console.WriteLine($"CAPTURE-MUTANT detected: {mutant.Name} (witness {string.Join(", ", mutant.Witnesses)})");
                return null;
            }
            finally { gate.Release(); }
        })).ToArray();
        Task.WaitAll(mutantRuns);
        var mutantFailures = mutantRuns.Select(run => run.Result).Where(failure => failure != null).ToArray();
        Assert(mutantFailures.Length == 0, string.Join("\n", mutantFailures));
    }
    finally { if (Directory.Exists(captureRoot)) Directory.Delete(captureRoot, true); }
    Phase("capture timing and its planted mutants");
    }
    // Final audit of the emitted assembly (ARCHITECT decision f91c3aec on LINQ-13, Strict scope floor e81e9fc1 on LINQ-8). Each proof builds a fixture project through the real MSBuild targets.
    if (runAudit)
    {
        var auditRoot = Path.Combine(root, "tests/StrictAudit");
        string Obj(string project) => Path.Combine(auditRoot, project, "obj/Debug/net10.0");
        void CleanProject(string project) { foreach (var directory in new[] { "obj", "bin" }) if (Directory.Exists(Path.Combine(auditRoot, project, directory))) Directory.Delete(Path.Combine(auditRoot, project, directory), true); }
        string Bin(string project) => Path.Combine(auditRoot, project, "bin/Debug/net10.0");
        // A diagnostic is one output line carrying the code and every fragment (the member or class it names): the combined log is never searched as a whole.
        bool Diagnostic(string output, string code, params string[] fragments) => Lines(output).Any(line => line.Contains("error " + code, StringComparison.Ordinal) && fragments.All(f => line.Contains(f, StringComparison.Ordinal)));
        (int ExitCode, string Output) AuditBuild(string project, string mode, string buildDir = "", string hostDll = "", params string[] extra)
        {
            var arguments = new List<string> { "build", Path.Combine(auditRoot, project, project + ".csproj"), "-nologo", "-p:LinqLiteMode=" + mode, "-p:LinqLiteUseExistingHost=true", "-p:LinqLiteHostDll=" + (hostDll.Length == 0 ? host : hostDll) };
            if (buildDir.Length != 0) arguments.Add("-p:LinqLiteBuildDir=" + buildDir);
            arguments.AddRange(extra);
            var result = ProcessDotnet(arguments.ToArray());
            statuses++;
            return (result.ExitCode, result.Stdout + "\n" + result.Stderr);
        }
        (int ExitCode, string Output, long Milliseconds) AuditRun(string hostDll, params string[] arguments)
        {
            var watch = Stopwatch.StartNew();
            var result = ProcessDotnet([hostDll, "audit", .. arguments]);
            statuses++;
            return (result.ExitCode, result.Stdout + "\n" + result.Stderr, watch.ElapsedMilliseconds);
        }
        string ReportField(string project, string name)
        {
            var path = Path.Combine(Obj(project), "linqlite/report.json");
            if (!File.Exists(path)) return "<no report>";
            using var document = JsonDocument.Parse(File.ReadAllBytes(path));
            return document.RootElement.TryGetProperty(name, out var value) ? value.ToString() : "<absent>";
        }
        string MutantRoot(string name) => Path.Combine(Path.GetTempPath(), "linqlite-" + name + "-" + Guid.NewGuid().ToString("N"));
        string BuildMutantHost(string directory, string file, string from, string to)
        {
            CopyHost(directory);
            var path = HostFile(directory, file);
            var mutated = File.ReadAllText(path);
            if (!mutated.Contains(from, StringComparison.Ordinal)) throw new AssertionException($"mutant source {file} does not contain {from}");
            File.WriteAllText(path, mutated.Replace(from, to, StringComparison.Ordinal));
            var built = ProcessDotnet(MutantBuildArguments(HostProject(directory)));
            statuses++;
            if (built.ExitCode != 0) throw new AssertionException("mutant host did not build\n" + built.Stdout);
            return HostDll(directory);
        }
        var proofs = new List<(string Name, bool Passed, string Detail)>();
        void Prove(string name, bool passed, string detail) { proofs.Add((name, passed, passed ? "" : detail)); Console.WriteLine($"STRICT-AUDIT {name}: {(passed ? "PASS" : "FAIL")}"); }

        string[] auditProjects = ["GeneratorLinq", "GeneratorType", "Supported", "OwnType", "Families", "DirectCall",
            "InlineWarning", "LongRun"];
        foreach (var project in auditProjects) CleanProject(project);
        CleanProject("Generator");
        // A failed Strict build must leave nothing a later build could take for a successful result. Each Strict failure below is preceded by a Soft build of the same project into the same
        // bin and obj directories: that build is the prior successful output (assembly in bin and obj, PDBs, report with finalAudit complete) the failure has to invalidate.
        bool PriorResults(string project) => File.Exists(Path.Combine(Bin(project), project + ".dll")) && File.Exists(Path.Combine(Bin(project), project + ".pdb")) && File.Exists(Path.Combine(Obj(project), project + ".dll")) && File.Exists(Path.Combine(Obj(project), project + ".pdb")) && ReportField(project, "finalAudit") == "complete";
        bool NoResults(string project) => !File.Exists(Path.Combine(Bin(project), project + ".dll")) && !File.Exists(Path.Combine(Bin(project), project + ".pdb")) && !File.Exists(Path.Combine(Obj(project), project + ".dll")) && !File.Exists(Path.Combine(Obj(project), project + ".pdb")) && ReportField(project, "finalAudit") != "complete";
        // R1 and R2: LINQ that only the emitted assembly holds (written by a generator; on a type that exists only in generator output). Each names the member in an LL9002 line of its own.
        var r1Seed = AuditBuild("GeneratorLinq", "Soft");
        var r1Prior = PriorResults("GeneratorLinq");
        var r1 = AuditBuild("GeneratorLinq", "Strict");
        Prove("R1 generator-emitted LINQ fails Strict with LL9002 naming Enumerable.Where and Enumerable.ToArray", r1Seed.ExitCode == 0 && r1Prior && r1.ExitCode != 0 && Diagnostic(r1.Output, "LL9002", "System.Linq.Enumerable.Where") && Diagnostic(r1.Output, "LL9002", "System.Linq.Enumerable.ToArray"), $"seed {r1Seed.ExitCode} prior={r1Prior}\nexit {r1.ExitCode}\n{r1.Output}");
        var r2Seed = AuditBuild("GeneratorType", "Soft");
        var r2Prior = PriorResults("GeneratorType");
        var r2 = AuditBuild("GeneratorType", "Strict");
        Prove("R2 LINQ on a type that exists only in generator output fails Strict with LL9002 naming Enumerable.Where", r2Seed.ExitCode == 0 && r2Prior && r2.ExitCode != 0 && Diagnostic(r2.Output, "LL9002", "System.Linq.Enumerable.Where"), $"seed {r2Seed.ExitCode} prior={r2Prior}\nexit {r2.ExitCode}\n{r2.Output}");
        // R7: a failed Strict build (after compilation) leaves no assembly, PDB or complete report in obj or bin, and a second build cannot succeed from a stale one: it fails with the same diagnostic.
        var r7Second = AuditBuild("GeneratorLinq", "Strict");
        Prove("R7 Strict failure after compilation invalidates the earlier output, intermediate assembly, PDBs and report, and the second build fails with LL9002 again", NoResults("GeneratorLinq") && NoResults("GeneratorType") && r7Second.ExitCode != 0 && Diagnostic(r7Second.Output, "LL9002", "System.Linq.Enumerable.Where") && NoResults("GeneratorLinq"), $"{(NoResults("GeneratorLinq") ? "" : "GeneratorLinq results remain; ")}{(NoResults("GeneratorType") ? "" : "GeneratorType results remain; ")}second exit {r7Second.ExitCode}\n{r7Second.Output}");
        // R7 on the source-failure path: the rewrite itself fails under Strict (an unrewritten call in user code), before compilation. The earlier Soft output must not survive that either.
        var directSeed = AuditBuild("DirectCall", "Soft");
        var directPrior = PriorResults("DirectCall");
        var rDirect = AuditBuild("DirectCall", "Strict");
        var directSecond = AuditBuild("DirectCall", "Strict");
        Prove("a compiled ToDictionary passes Strict (its helper holds no LINQ), a direct TryGetNonEnumeratedCount in user code is still LL9002 and is the only error", rDirect.ExitCode != 0 && Diagnostic(rDirect.Output, "LL9002", "TryGetNonEnumeratedCount", "Program.cs:6") && Regex.Matches(rDirect.Output, "error LL9002").Count == 1 && !rDirect.Output.Contains("Program.cs:4", StringComparison.Ordinal) && !rDirect.Output.Contains("Program.cs:5", StringComparison.Ordinal), $"exit {rDirect.ExitCode}\n{rDirect.Output}");
        Prove("R7 a Strict source failure (before compilation) invalidates the earlier Soft output, intermediate assembly, PDBs and report, and the second build fails with the source diagnostic again", directSeed.ExitCode == 0 && directPrior && NoResults("DirectCall") && directSecond.ExitCode != 0 && Diagnostic(directSecond.Output, "LL9002", "TryGetNonEnumeratedCount", "Program.cs:6"), $"seed {directSeed.ExitCode} prior={directPrior} noResults={NoResults("DirectCall")}\nsecond exit {directSecond.ExitCode}\n{directSecond.Output}");
        // R3 and R6: nothing to find.
        var r3 = AuditBuild("Supported", "Strict");
        Prove("R3 a fully lowered project builds under Strict, finalAudit complete, zero references", r3.ExitCode == 0 && ReportField("Supported", "finalAudit") == "complete" && ReportField("Supported", "finalAuditReferences") == "0", $"exit {r3.ExitCode} finalAudit={ReportField("Supported", "finalAudit")} refs={ReportField("Supported", "finalAuditReferences")}\n{r3.Output}");
        // R9: a lambda that calls an obsolete member under a warning suppression, or inside an obsolete member, would warn (CS0618) once moved into the generated helper; this project treats warnings as errors.
        var r9 = AuditBuild("InlineWarning", "Soft");
        Prove("R9 a project that treats warnings as errors and calls an obsolete member under a warning suppression and from an obsolete member builds through the real targets", r9.ExitCode == 0, $"exit {r9.ExitCode}\n{r9.Output}");
        var warningSource = File.ReadAllText(Path.Combine(root, "src/Core/Plan/ChainWarning.cs"));
        int Threshold(string name) => int.Parse(Regex.Match(warningSource, name + @" = (\d+)").Groups[1].Value,
            System.Globalization.CultureInfo.InvariantCulture);
        const string ChainHead = "static int[] Make() => new[] { 3 };\nint[] a = { 1, 2 };\nint[] b = { 3 };\n";
        const string ChainOpening = "Console.WriteLine(";
        var chainPlace = $"Chain.cs({ChainHead.Count(c => c == '\n') + 1},{ChainOpening.Length + 1})";
        string Chain(int calls, string operand)
        {
            var text = string.Concat(Enumerable.Repeat("\n    .Concat(" + operand + ")", calls));
            return ChainHead + ChainOpening + "a" + text + "\n    .Count());\n";
        }
        (int ExitCode, string Output) BuildChain(string chain, params string[] extra)
        {
            CleanProject("LongRun");
            Directory.CreateDirectory(Path.Combine(auditRoot, "LongRun/obj"));
            File.WriteAllText(Path.Combine(auditRoot, "LongRun/obj/Chain.cs"), chain);
            return AuditBuild("LongRun", "Soft", extra: extra);
        }
        bool Warned((int ExitCode, string Output) build)
        {
            var warnings = Lines(build.Output)
                .Where(l => l.Contains("warning LL1011", StringComparison.Ordinal)).ToArray();
            return warnings.Length > 0
                && warnings.All(w => w.Contains(chainPlace + ": warning LL1011", StringComparison.Ordinal));
        }
        bool NoWarning((int ExitCode, string Output) build) =>
            !Lines(build.Output).Any(l => l.Contains("LL1011", StringComparison.Ordinal));
        bool Composed()
        {
            var path = Path.Combine(Obj("LongRun"), "linqlite/report.json");
            using var report = JsonDocument.Parse(File.ReadAllBytes(path));
            var sites = report.RootElement.GetProperty("queries").EnumerateArray()
                .Where(q => q.GetProperty("location").ToString().Contains("Chain.cs", StringComparison.Ordinal))
                .ToArray();
            return sites.Length == 1 && sites[0].GetProperty("emission").ToString() == "composed";
        }
        var (plainFrom, stagedFrom) = (Threshold("PlainFrom"), Threshold("StagedFrom"));
        var onPlain = BuildChain(Chain(plainFrom, "b"));
        var onPlainComposed = Composed();
        var belowPlain = BuildChain(Chain(plainFrom - 1, "b"));
        var silenced = BuildChain(Chain(plainFrom, "b"), "-p:NoWarn=LL1011");
        var onStaged = BuildChain(Chain(stagedFrom, "Make()"));
        var onStagedComposed = Composed();
        var belowStaged = BuildChain(Chain(stagedFrom - 1, "Make()"));
        var longest = BuildChain(Chain(3 * plainFrom, "b"));
        var watch = Stopwatch.StartNew();
        var stagedLong = BuildChain(Chain(2 * stagedFrom, "Make()"));
        var stagedLongComposed = Composed();
        watch.Stop();
        Prove("R10 a long plain run and a long staged chain warn with LL1011 at the start of the chain, from "
            + "their threshold on, not below it, and NoWarn silences it",
            onPlain.ExitCode == 0 && Warned(onPlain) && belowPlain.ExitCode == 0 && NoWarning(belowPlain)
            && onStaged.ExitCode == 0 && Warned(onStaged) && belowStaged.ExitCode == 0 && NoWarning(belowStaged)
            && silenced.ExitCode == 0 && !silenced.Output.Contains("LL1011", StringComparison.Ordinal),
            $"{onPlain.Output}\n{belowPlain.Output}\n{onStaged.Output}\n{belowStaged.Output}\n{silenced.Output}");
        Prove("R10 the plain run and the staged chain at their thresholds are composed by the real build",
            onPlainComposed && onStagedComposed, $"plain {onPlainComposed}, staged {onStagedComposed}");
        Prove("R10 a staged chain of twice its threshold builds composed, with the warning, in bounded time",
            stagedLong.ExitCode == 0 && Warned(stagedLong) && stagedLongComposed
            && watch.Elapsed < TimeSpan.FromSeconds(60), $"{watch.Elapsed.TotalSeconds:F1} s\n{stagedLong.Output}");
        Prove("R10 a chain of three times the plain threshold builds with the warning (the host's trial may leave "
            + "the member to the old planner)", longest.ExitCode == 0 && Warned(longest), longest.Output);
        var r6 = AuditBuild("OwnType", "Strict");
        Prove("R6 a project's own System.Linq.Enumerable is not flagged", r6.ExitCode == 0 && ReportField("OwnType", "finalAudit") == "complete" && ReportField("OwnType", "finalAuditReferences") == "0", $"exit {r6.ExitCode} finalAudit={ReportField("OwnType", "finalAudit")} refs={ReportField("OwnType", "finalAuditReferences")}\n{r6.Output}");
        // R5: Queryable, ParallelEnumerable and AsyncEnumerable. Source audit under Strict, report under Soft, and the metadata audit on the Soft assembly.
        var r5Strict = AuditBuild("Families", "Strict");
        Prove("R5 Strict source audit refuses Queryable, PLINQ and async LINQ with an LL1001 family-not-lowered line for each class", r5Strict.ExitCode != 0 && new[] { "Queryable.Where", "ParallelEnumerable.Select", "AsyncEnumerable.Where" }.All(member => Diagnostic(r5Strict.Output, "LL1001", member, "family-not-lowered")), $"exit {r5Strict.ExitCode}\n{r5Strict.Output}");
        // The host is stopped when it does not finish: one millisecond is shorter than any process start.
        var timeoutBuild = AuditBuild("OwnType", "Strict", extra: "-p:LinqLiteHostTimeoutMs=1");
        Prove("a rewrite or audit host that does not finish within LinqLiteHostTimeoutMs is stopped and fails the build", timeoutBuild.ExitCode != 0 && timeoutBuild.Output.Contains("did not finish within 1 ms", StringComparison.Ordinal), $"exit {timeoutBuild.ExitCode}\n{timeoutBuild.Output}");
        CleanProject("Families");
        var r5Soft = AuditBuild("Families", "Soft");
        var familiesReport = Path.Combine(Obj("Families"), "linqlite/report.json");
        var familiesAssembly = Path.Combine(Obj("Families"), "Families.dll");
        Prove("R5 Soft keeps the calls, records family-not-lowered and the metadata audit completes", r5Soft.ExitCode == 0 && ReportField("Families", "finalAudit") == "complete" && File.ReadAllText(familiesReport).Contains("family-not-lowered", StringComparison.Ordinal), $"exit {r5Soft.ExitCode} finalAudit={ReportField("Families", "finalAudit")}\n{r5Soft.Output}");
        var softAudit = AuditRun(host, "Soft", familiesAssembly, familiesReport, "net10.0");
        Console.WriteLine($"STRICT-AUDIT timing: Soft metadata audit of the {(File.Exists(familiesAssembly) ? new FileInfo(familiesAssembly).Length : 0)} byte assembly took {softAudit.Milliseconds} ms (process start included)");
        var strictAudit = AuditRun(host, "Strict", familiesAssembly, familiesReport, "net10.0");
        Prove("R5 metadata audit names Queryable, ParallelEnumerable and AsyncEnumerable under Strict", strictAudit.ExitCode != 0 && new[] { "System.Linq.Queryable", "System.Linq.ParallelEnumerable", "System.Linq.AsyncEnumerable" }.All(t => strictAudit.Output.Contains(t, StringComparison.Ordinal)) && strictAudit.Output.Contains("LL9002", StringComparison.Ordinal) && !File.Exists(familiesAssembly), $"exit {strictAudit.ExitCode}\n{strictAudit.Output}");
        // Fail closed and the TFM rule.
        var supportedAssembly = Path.Combine(Obj("Supported"), "Supported.dll");
        var supportedReport = Path.Combine(Obj("Supported"), "linqlite/report.json");
        var facade = AuditRun(host, "Strict", supportedAssembly, supportedReport, "net8.0");
        Prove("Strict on a target framework other than net10.0 is LL9003 and leaves no assembly", facade.ExitCode != 0 && facade.Output.Contains("LL9003", StringComparison.Ordinal) && !File.Exists(supportedAssembly), $"exit {facade.ExitCode}\n{facade.Output}");
        var missing = AuditRun(host, "Strict", Path.Combine(Obj("Supported"), "Missing.dll"), supportedReport, "net10.0");
        var unreadableReport = AuditRun(host, "Soft", Path.Combine(Obj("OwnType"), "OwnType.dll"), Path.Combine(Obj("OwnType"), "linqlite/missing.json"), "net10.0");
        var notAssembly = Path.Combine(Obj("OwnType"), "linqlite/inputs.txt");
        var garbage = AuditRun(host, "Soft", notAssembly, Path.Combine(Obj("OwnType"), "linqlite/report.json"), "net10.0");
        Prove("the audit fails closed: missing assembly, unreadable report, a file that is no assembly", missing.ExitCode != 0 && unreadableReport.ExitCode != 0 && garbage.ExitCode != 0 && missing.Output.Contains("LL9002", StringComparison.Ordinal) && garbage.Output.Contains("LL9002", StringComparison.Ordinal), $"{missing.ExitCode}/{unreadableReport.ExitCode}/{garbage.ExitCode}\n{missing.Output}\n{unreadableReport.Output}\n{garbage.Output}");
        // Direct assertions on Audit.cs and FrameworkLinq.cs with metadata-only assemblies built by System.Reflection.Metadata (tests/StrictAudit/AuditAssertions): the report schema, the member-reference
        // scan (full key and token, plain member references, namesakes), the Soft record, the Strict target-framework rule and cleanup, and the scan's allocation per member row.
        string AssertionsDll(string directory) => Path.Combine(directory, "bin/Debug/net10.0/AuditAssertions.dll");
        (int ExitCode, string Output) Assertions(string directory, string mode)
        {
            var result = ProcessDotnet(AssertionsDll(directory), mode);
            statuses++;
            return (result.ExitCode, result.Stdout + "\n" + result.Stderr);
        }
        var assertionsDirectory = Path.Combine(auditRoot, "AuditAssertions");
        CleanProject("AuditAssertions");
        var assertionsBuild = ProcessDotnet("build", Path.Combine(assertionsDirectory, "AuditAssertions.csproj"), "-nologo");
        statuses++;
        Prove("AuditAssertions builds", assertionsBuild.ExitCode == 0, assertionsBuild.Stdout + assertionsBuild.Stderr);
        foreach (var mode in new[] { "report", "controls", "allocation" })
        {
            var assertionsResult = assertionsBuild.ExitCode == 0 ? Assertions(assertionsDirectory, mode) : (ExitCode: 1, Output: "not built");
            Prove($"AuditAssertions {mode}", assertionsResult.ExitCode == 0 && assertionsResult.Output.Contains("PASS", StringComparison.Ordinal), assertionsResult.Output);
            if (mode == "allocation") Console.WriteLine("STRICT-AUDIT " + assertionsResult.Output.Trim().Split('\n')[0]);
        }
        // SupportProbe: the support types the rewrite emits compile clean in a nullable-enabled project with every warning an error (through the real targets), and the lookup's arithmetic
        // (table sizes, element arrays, hash mask, comparer order) is the BCL's.
        CleanProject("SupportProbe");
        var probeBuild = AuditBuild("SupportProbe", "Soft");
        (int ExitCode, string Output) ProbeRun()
        {
            var result = ProcessDotnet(Path.Combine(Bin("SupportProbe"), "SupportProbe.dll"));
            statuses++;
            return (result.ExitCode, result.Stdout + "\n" + result.Stderr);
        }
        Prove("SupportProbe builds with nullable annotations and warnings as errors", probeBuild.ExitCode == 0, probeBuild.Output);
        var probeRun = probeBuild.ExitCode == 0 ? ProbeRun() : (ExitCode: 1, Output: "not built");
        Prove("SupportProbe: lookup table sizes, element arrays, hash mask and comparer order are the BCL's", probeRun.ExitCode == 0 && probeRun.Output.Contains("PASS", StringComparison.Ordinal), probeRun.Output);
        // R4: mutants. Each must make a proof go green-wrong.
        var mutantDirectory = MutantRoot("auditmutant");
        try
        {
            Directory.CreateDirectory(mutantDirectory);
            foreach (var file in new[] { "Linq.Lite.props", "Linq.Lite.targets", "Linq.Lite.Tasks.targets" }) File.Copy(Path.Combine(root, "build", file), Path.Combine(mutantDirectory, file));
            var targets = File.ReadAllText(Path.Combine(mutantDirectory, "Linq.Lite.targets"));
            var mutated = Regex.Replace(targets, "<Target Name=\"LinqLiteFinalAudit\".*?</Target>", "", RegexOptions.Singleline);
            if (mutated == targets) throw new AssertionException("the audit target was not found in build/Linq.Lite.targets");
            File.WriteAllText(Path.Combine(mutantDirectory, "Linq.Lite.targets"), mutated);
            foreach (var project in new[] { "GeneratorLinq", "GeneratorType" }) CleanProject(project);
            var noTarget1 = AuditBuild("GeneratorLinq", "Strict", mutantDirectory + "/");
            var noTarget2 = AuditBuild("GeneratorType", "Strict", mutantDirectory + "/");
            Prove("R4 mutant without the audit target: R1 and R2 go green-wrong (and the report says the audit is pending)", noTarget1.ExitCode == 0 && noTarget2.ExitCode == 0 && ReportField("GeneratorLinq", "finalAudit") == "pending", $"{noTarget1.ExitCode}/{noTarget2.ExitCode} finalAudit={ReportField("GeneratorLinq", "finalAudit")}");
            var tokenHost = BuildMutantHost(Path.Combine(mutantDirectory, "token-host"), "FrameworkLinq.cs", "0xb0, 0x3f", "0xb1, 0x3f");
            foreach (var project in new[] { "GeneratorLinq", "GeneratorType" }) CleanProject(project);
            var token1 = AuditBuild("GeneratorLinq", "Strict", hostDll: tokenHost);
            var token2 = AuditBuild("GeneratorType", "Strict", hostDll: tokenHost);
            Prove("R4 mutant with a wrong framework key token: R1 and R2 go green-wrong", token1.ExitCode == 0 && token2.ExitCode == 0, $"{token1.ExitCode}/{token2.ExitCode}");
            var narrowHost = BuildMutantHost(Path.Combine(mutantDirectory, "narrow-host"), "FrameworkLinq.cs", "[\"Enumerable\", \"Queryable\", \"ParallelEnumerable\", \"AsyncEnumerable\"]", "[\"Enumerable\"]");
            CleanProject("Families");
            var narrowSoft = AuditBuild("Families", "Soft", hostDll: narrowHost);
            var narrowAudit = AuditRun(narrowHost, "Strict", familiesAssembly, familiesReport, "net10.0");
            Prove("R4 mutant that restricts the identity to Enumerable: the metadata audit of the PLINQ/async/Queryable assembly goes green-wrong", narrowSoft.ExitCode == 0 && narrowAudit.ExitCode == 0, $"{narrowSoft.ExitCode}/{narrowAudit.ExitCode}\n{narrowSoft.Output}\n{narrowAudit.Output}");
            // Mutants of the audit itself, run against AuditAssertions built from a mutated copy of Audit.cs or FrameworkLinq.cs: each must fail the mode that pins the rule it removes.
            var assertionMutants = new (string Name, string File, string From, string To, string Mode)[]
            {
                ("full-key SHA-1 normalisation removed", "Audit.cs", "token = SHA1.HashData(token).TakeLast(8).Reverse().ToArray();", "{ }", "controls"),
                ("only MethodSpec method references walked", "Audit.cs", "foreach (var handle in reader.MemberReferences)", "foreach (var handle in Enumerable.Range(1, System.Reflection.Metadata.Ecma335.MetadataReaderExtensions.GetTableRowCount(reader, System.Reflection.Metadata.Ecma335.TableIndex.MethodSpec)).Select(row => reader.GetMethodSpecification(System.Reflection.Metadata.Ecma335.MetadataTokens.MethodSpecificationHandle(row)).Method).Where(method => method.Kind == HandleKind.MemberReference).Select(method => (MemberReferenceHandle)method))", "controls"),
                ("Soft assembly-only fallback rows not recorded", "Audit.cs", "queries.Add(new JsonObject", "if (uses.Count < 0) queries.Add(new JsonObject", "controls"),
                ("previous-output deletion removed", "Audit.cs", "foreach (var previous in args.Skip(4).Select(Path.GetFullPath)) { stale.Add(previous); stale.Add(Path.ChangeExtension(previous, \".pdb\")); }", ";", "controls"),
                ("previous-output PDB deletion removed", "Audit.cs", "stale.Add(previous); stale.Add(Path.ChangeExtension(previous, \".pdb\"));", "stale.Add(previous);", "controls"),
                ("target framework compared ignoring case", "Audit.cs", "strict && args[3] != \"net10.0\"", "strict && !string.Equals(args[3], \"net10.0\", StringComparison.OrdinalIgnoreCase)", "controls"),
                ("target framework compared by prefix", "Audit.cs", "strict && args[3] != \"net10.0\"", "strict && !args[3].StartsWith(\"net10.0\", StringComparison.Ordinal)", "controls"),
                ("target framework rule applied to Soft", "Audit.cs", "strict && args[3] != \"net10.0\"", "args[3] != \"net10.0\"", "controls"),
                ("Strict cleanup applied to Soft failures", "Audit.cs", "return strict ? Fail(stale) : 1;", "return Fail(stale);", "controls"),
                ("failure returns success", "Audit.cs", "return strict ? Fail(stale) : 1;", "return 0;", "controls"),
                ("report schema not validated", "Audit.cs", "Validate(report);", "", "report"),
                ("parent classification not cached", "Audit.cs", "if (!framework.TryGetValue(parent, out var typeName)) framework[parent] = typeName = FrameworkType(reader, parent);", "var typeName = FrameworkType(reader, parent);", "allocation"),
                ("wrong framework key token", "FrameworkLinq.cs", "0xb0, 0x3f", "0xb1, 0x3f", "controls"),
                ("identity restricted to Enumerable", "FrameworkLinq.cs", "[\"Enumerable\", \"Queryable\", \"ParallelEnumerable\", \"AsyncEnumerable\"]", "[\"Enumerable\"]", "controls"),
            };
            for (var i = 0; i < assertionMutants.Length; i++)
            {
                var amutant = assertionMutants[i];
                var copy = Path.Combine(mutantDirectory, "assertions-" + i);
                Directory.CreateDirectory(copy);
                File.Copy(Path.Combine(root, "Directory.Build.props"), Path.Combine(copy, "Directory.Build.props"));
                foreach (var name in new[] { "AuditAssertions.csproj", "Program.cs", "MetadataFixture.cs", "ScanAllocation.cs" }) File.Copy(Path.Combine(assertionsDirectory, name), Path.Combine(copy, name));
                foreach (var name in new[] { "Audit.cs", "FrameworkLinq.cs" }) File.Copy(Path.Combine(root, "src/Linq.Lite.Build", name), Path.Combine(copy, name));
                var original = File.ReadAllText(Path.Combine(copy, amutant.File));
                if (!original.Contains(amutant.From, StringComparison.Ordinal)) throw new AssertionException($"assertion mutant '{amutant.Name}': {amutant.File} does not contain the text to replace");
                File.WriteAllText(Path.Combine(copy, amutant.File), original.Replace(amutant.From, amutant.To, StringComparison.Ordinal));
                var built = ProcessDotnet("build", Path.Combine(copy, "AuditAssertions.csproj"), "-nologo", "-p:AuditSourceDirectory=" + copy + "/");
                statuses++;
                if (built.ExitCode != 0) throw new AssertionException($"assertion mutant '{amutant.Name}' did not build\n{built.Stdout}");
                var killed = Assertions(copy, amutant.Mode);
                Prove($"AuditAssertions kills the mutant: {amutant.Name} ({amutant.Mode})", killed.ExitCode != 0 && killed.Output.Contains("FAIL", StringComparison.Ordinal), $"the mutant passed {amutant.Mode}: {killed.Output}");
            }
            // Mutants of the emitted support text: each is a host built from a copy of GeneratedSupport.cs, SupportProbe is rebuilt with it, and the probe must fail.
            var supportMutants = new (string Name, string From, string To)[]
            {
                ("initial table of eight slots", "groupings = new LinqLiteGrouping<K,V>?[7];", "groupings = new LinqLiteGrouping<K,V>?[8];"),
                ("table grows to 2n instead of 2n+1", "checked(count * 2 + 1)", "checked(count * 2)"),
                ("hash not masked", " & 0x7FFFFFFF", ""),
                ("element array starts at two", "internal V[] elements = new V[1];", "internal V[] elements = new V[2];"),
                ("element array triples", "global::System.Array.Resize(ref elements, checked(count * 2)); elements[count]", "global::System.Array.Resize(ref elements, checked(count * 3)); elements[count]"),
                ("new group at the tail of its chain", "created.hashNext = groupings[index]; groupings[index] = created;", "if (groupings[index] == null) groupings[index] = created; else { var tail = groupings[index]!; while (tail.hashNext != null) tail = tail.hashNext; tail.hashNext = created; }"),
                ("re-bucket appends to the chain", "g.hashNext = newGroupings[index]; newGroupings[index] = g;", "g.hashNext = null; if (newGroupings[index] == null) newGroupings[index] = g; else { var tail = newGroupings[index]!; while (tail.hashNext != null) tail = tail.hashNext; tail.hashNext = g; }"),
                ("equality called with the arguments swapped", "comparer.Equals(g.key, key)", "comparer.Equals(key, g.key)"),
            };
            for (var i = 0; i < supportMutants.Length; i++)
            {
                var smutant = supportMutants[i];
                var supportHost = BuildMutantHost(Path.Combine(mutantDirectory, "support-host-" + i), "GeneratedSupport.cs", smutant.From, smutant.To);
                CleanProject("SupportProbe");
                var mutantBuild = AuditBuild("SupportProbe", "Soft", hostDll: supportHost);
                var mutantRun = mutantBuild.ExitCode == 0 ? ProbeRun() : (ExitCode: 0, Output: "the probe did not build with the mutant host\n" + mutantBuild.Output);
                Prove($"SupportProbe kills the mutant: {smutant.Name}", mutantRun.ExitCode == 1 && mutantRun.Output.Contains("FAIL:", StringComparison.Ordinal), mutantRun.Output);
            }
            CleanProject("SupportProbe");
        }
        catch (AssertionException e) { Prove("R4 mutants could be built and run", false, e.Message); }
        finally { if (Directory.Exists(mutantDirectory)) Directory.Delete(mutantDirectory, true); }
        foreach (var project in auditProjects.Concat(["Generator", "AuditAssertions", "SupportProbe"]))
            CleanProject(project);
        Assert(proofs.All(p => p.Passed), "final audit proofs failed:\n" + string.Join("\n", proofs.Where(p => !p.Passed).Select(p => p.Name + "\n" + p.Detail)));
        Phase("final audit proofs and planted mutants");
    }
    if (runMeasure)
    {
    Run(0, "build", Path.Combine(root, "tests/ProviderContracts/ProviderContracts.csproj"));
    Run(0, "build", Path.Combine(root, "tests/ProviderContracts.Tree/ProviderContracts.Tree.csproj"));
    Run(0, "build", Path.Combine(root, "tests/ConsumerSample/ConsumerSample.csproj"));
    // Efficiency evidence: the same program built as plain LINQ and rewritten by the host (Release, exact allocation, indicative time).
    Run(0, "build", "-c", "Release", Path.Combine(root, "tests/Measure/Measure.csproj"));
    Run(0, "build", "-c", "Release", Path.Combine(root, "tests/MeasureBaseline/MeasureBaseline.csproj"));
    using (var measureReport = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root, "tests/Measure/obj/Release/net10.0/linqlite/report.json"))))
    {
        var sites = measureReport.RootElement.GetProperty("queries").EnumerateArray().Select(q => q.GetProperty("status").GetString()).ToArray();
        // Same declaration as the corpus: a measurement line whose site stays on the BCL (nothing to fuse, the BCL is not beaten) carries "// fallback"; every other line must compile.
        var measureSource = Lines(File.ReadAllText(Path.Combine(root, "tests/Measure/Program.cs")));
        var measureMismatch = measureReport.RootElement.GetProperty("queries").EnumerateArray().Select(q => (Location: q.GetProperty("location").GetString()!, Status: q.GetProperty("status").GetString()!))
            .Where(q => measureSource[int.Parse(q.Location[(q.Location.LastIndexOf(':') + 1)..], System.Globalization.CultureInfo.InvariantCulture) - 1].Contains("// fallback", StringComparison.Ordinal) != (q.Status == "Fallback") || q.Status is not ("Compiled" or "Fallback")).ToArray();
        Assert(sites.Length > 0 && measureMismatch.Length == 0, "measurement program: a site disagrees with its // fallback declaration or is neither Compiled nor Fallback: " + string.Join(",", measureMismatch.Select(q => q.Location + " " + q.Status)));
        // The other direction: a line that declares "// fallback" must have a reported Fallback site, or a row could keep its marker, vanish from the report and still run.
        var reportedFallback = measureReport.RootElement.GetProperty("queries").EnumerateArray().Where(q => q.GetProperty("status").GetString() == "Fallback").Select(q => int.Parse(q.GetProperty("location").GetString()![(q.GetProperty("location").GetString()!.LastIndexOf(':') + 1)..], System.Globalization.CultureInfo.InvariantCulture)).ToHashSet();
        var declaredWithoutSite = measureSource.Select((text, index) => (Text: text, Line: index + 1)).Where(x => x.Text.Contains("// fallback", StringComparison.Ordinal) && !reportedFallback.Contains(x.Line)).Select(x => x.Line).ToArray();
        Assert(declaredWithoutSite.Length == 0, $"measurement lines declare // fallback but the report has no Fallback site on them: {string.Join(",", declaredWithoutSite)}");
        // And a row that is declared without the marker must still have a reported site on its line: a row cannot silently lose its rewrite site (no query left to measure) and keep running.
        var reportedLines = measureReport.RootElement.GetProperty("queries").EnumerateArray().Select(q => int.Parse(q.GetProperty("location").GetString()![(q.GetProperty("location").GetString()!.LastIndexOf(':') + 1)..], System.Globalization.CultureInfo.InvariantCulture)).ToHashSet();
        var rowsWithoutSite = measureSource.Select((text, index) => (Text: text, Line: index + 1)).Where(x => x.Text.TrimStart().StartsWith("Report(\"", StringComparison.Ordinal) && !x.Text.Contains("// fallback", StringComparison.Ordinal) && !x.Text.Contains("// helper:", StringComparison.Ordinal) && !reportedLines.Contains(x.Line)).Select(x => x.Line).ToArray();
        Assert(rowsWithoutSite.Length == 0, $"measurement rows without a reported rewrite site and without // fallback: {string.Join(",", rowsWithoutSite)}");
    }
    // Exact bytes per operation with the fraction the fixture measured (the gate compares these, not a truncated integer).
    string Fraction(double bytes) => bytes.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
    Dictionary<string, (double Bytes, double Ns, string Check)> ParseMeasure(string text) => Lines(text).Where(l => l.StartsWith("MEASURE ", StringComparison.Ordinal))
        .Select(l => l.Split(' ')).ToDictionary(p => p[1], p => (double.Parse(p[2]["bytes/op=".Length..], System.Globalization.CultureInfo.InvariantCulture), double.Parse(p[3]["ns/op=".Length..], System.Globalization.CultureInfo.InvariantCulture), p[4]));
    // Each row is the minimum over several windows; "noise" is how much the worst window exceeded it (a stray allocation in one window). It is printed so a hosted run can be compared with a local one.
    var measureWatch = Stopwatch.StartNew();
    var plainMeasureText = Run(0, Path.Combine(root, "tests/MeasureBaseline/bin/Release/net10.0/MeasureBaseline.dll"));
    var rewrittenMeasureText = Run(0, Path.Combine(root, "tests/Measure/bin/Release/net10.0/Measure.dll"));
    Console.WriteLine($"MEASURE-TIME: both programs ran in {measureWatch.Elapsed.TotalSeconds:F1} s");
    foreach (var (label, text) in new[] { ("plain", plainMeasureText), ("generated", rewrittenMeasureText) })
        foreach (var line in Lines(text).Where(l => l.StartsWith("MEASURE ", StringComparison.Ordinal) && !l.EndsWith("noise=0.000", StringComparison.Ordinal)))
            Console.WriteLine($"MEASURE-NOISE {label}: {line["MEASURE ".Length..]}");
    var plainMeasure = ParseMeasure(plainMeasureText);
    var rewrittenMeasure = ParseMeasure(rewrittenMeasureText);
    Assert(plainMeasure.Count > 0 && plainMeasure.Keys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(rewrittenMeasure.Keys.OrderBy(k => k, StringComparer.Ordinal)), "measurement fixtures differ");
    Console.WriteLine("EFFICIENCY fixture | plain bytes/op | generated bytes/op | plain ns/op | generated ns/op | speedup");
    foreach (var name in plainMeasure.Keys.OrderBy(k => k, StringComparer.Ordinal))
    {
        var plain = plainMeasure[name];
        var generated = rewrittenMeasure[name];
        Console.WriteLine($"EFFICIENCY {name} | {Fraction(plain.Bytes)} | {Fraction(generated.Bytes)} | {plain.Ns:F0} | {generated.Ns:F0} | {plain.Ns / Math.Max(generated.Ns, 1):F2}x");
        Assert(plain.Check == generated.Check, $"measurement result differs for {name}: {plain.Check} vs {generated.Check}");
        Assert(generated.Bytes <= plain.Bytes, $"generated code allocates more than plain LINQ for {name}: {Fraction(generated.Bytes)} > {Fraction(plain.Bytes)}");
    }
    foreach (var name in new[] { "where-select-sum", "where-count", "count-predicate", "any-predicate", "first-predicate", "last-predicate", "min-max", "select-average", "takewhile-count", "skip-take-sum", "aggregate", "minby-array", "maxby-items", "sum-int-selector-array", "sum-double-selector-list", "average-decimal-selector", "min-long-selector-array", "sum-where-double-list", "average-where-int-list", "min-select-float" })
        Assert(rewrittenMeasure[name].Bytes == 0, $"scalar fixture {name} must be allocation-free in generated code, got {Fraction(rewrittenMeasure[name].Bytes)} bytes/op");
    var controlled = new (string Assembly, string Project)[]
    {
        ("Linq.Lite", "src/Linq.Lite/Linq.Lite.csproj"),
        ("Linq.Lite.Contracts", "src/Linq.Lite.Contracts/Linq.Lite.Contracts.csproj"),
        ("Linq.Lite.Providers.InMemory.Plans",
            "src/Linq.Lite.Providers.InMemory.Plans/Linq.Lite.Providers.InMemory.Plans.csproj"),
        ("Linq.Lite.Providers.InMemory", "src/Linq.Lite.Providers.InMemory/Linq.Lite.Providers.InMemory.csproj"),
        ("Neemle.LinqLite", "src/Runtime/Runtime.csproj"),
    };
    var runtimeNames = controlled.Select(c => c.Assembly).ToArray();
    const string treeName = "Linq.Lite.Providers.InMemory.Tree";
    const string treeProject = "src/Linq.Lite.Providers.InMemory.Tree/Linq.Lite.Providers.InMemory.Tree.csproj";
    string[] notControlled =
    [
        "src/Core/Core.csproj", "src/Roslyn/Roslyn.csproj", "src/Emit/Emit.csproj",
        "src/Linq.Lite.Build/Linq.Lite.Build.csproj", "src/Package/Package.csproj", treeProject,
    ];
    string[] compileTime = ["Neemle.LinqLite.Core", "Neemle.LinqLite.Roslyn", "Neemle.LinqLite.Emit"];
    string[] unscannedDependencies = ["Neemle.CSharpComposer"];
    var sourceProjects = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.csproj", SearchOption.AllDirectories)
        .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/')).Order(StringComparer.Ordinal).ToArray();
    var namedProjects = controlled.Select(c => c.Project).Concat(notControlled).Order(StringComparer.Ordinal).ToArray();
    var unnamedProjects = string.Join(", ", sourceProjects.Except(namedProjects));
    var goneProjects = string.Join(", ", namedProjects.Except(sourceProjects));
    Assert(sourceProjects.SequenceEqual(namedProjects),
        "reflection gate: a project under src is neither controlled nor excluded, or a named one is gone: "
        + $"[{unnamedProjects}] [{goneProjects}]");
    var analyzed = controlled.Select(c => Path.GetDirectoryName(c.Project)!).Append("tests/ConsumerSample").ToArray();
    foreach (var directory in analyzed)
    {
        var lockFile = Path.Combine(root, directory, "packages.lock.json");
        var pinned = File.Exists(lockFile)
            && File.ReadAllText(lockFile).Contains("\"Microsoft.NET.ILLink.Tasks\"", StringComparison.Ordinal);
        Assert(pinned, $"{directory}: no packages.lock.json that pins Microsoft.NET.ILLink.Tasks");
    }

    var gateDirectory = Path.Combine(Path.GetTempPath(), "linqlite-reflection-gate-" + Guid.NewGuid().ToString("N"));
    const string stageTool = "/tool/RunnerTools.cs";
    Assert(root == "/work" && Directory.Exists("/source") && File.Exists(stageTool),
        "the gate and the analyzer control run only in a stage container of the runner (/source, /work, /tool)");
    const string runtimeAsset = "lib/net10.0/Neemle.LinqLite.dll";
    const string memberProject = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <NuGetAudit>false</NuGetAudit>
          </PropertyGroup>
        </Project>
        """;
    const string memberSource = """
        using System;
        using System.Linq.Expressions;
        using System.Reflection;
        public class Mutant
        {
            public object[] M(string name, Type type) => new object[]
            {
                typeof(string).GetMethod("ToString"),
                Type.GetType(name),
                Expression.Lambda<Func<int>>(Expression.Constant(1)).Compile(),
                type.MakeArrayType(),
                Array.CreateInstance(type, 1),
                Array.CreateInstanceFromArrayType(type, 1),
                type.GetRuntimeMethods(),
                type.GetTypeInfo(),
            };
        }
        """;
    string StageOutput(string project, string assembly) =>
        Path.Combine(root, Path.GetDirectoryName(project)!, "bin/Release/net10.0", assembly + ".dll");
    (int ExitCode, string Stdout, string Stderr) RunStage(string stage)
    {
        var result = ProcessDotnet("run", stageTool, "--", "stage", stage);
        statuses++;
        return result;
    }
    string StageRuntimePath() => StageOutput("src/Runtime/Runtime.csproj", "Neemle.LinqLite");
    string HashOf(byte[] bytes) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
    List<string> ScanPackageFindings(string package) =>
        ReflectionGate.ScanPackage(package, runtimeNames, compileTime, unscannedDependencies, runtimeAsset);
    List<string> PackedFindings(string package, string stageRuntimeHash)
    {
        var findings = ScanPackageFindings(package);
        using var archive = ZipFile.OpenRead(package);
        if (ReflectionGate.NameFindings(archive).Count != 0) return findings;
        if (archive.GetEntry(runtimeAsset) is { } packed)
        {
            using var bytes = new MemoryStream();
            using (var stream = packed.Open()) stream.CopyTo(bytes);
            if (HashOf(bytes.ToArray()) != stageRuntimeHash)
                findings.Add($"package: {runtimeAsset} is not what the production stage built");
        }
        return findings;
    }
    (List<string> Findings, string Package) PackFindings(string name, string stageRuntimeHash)
    {
        var packages = Path.Combine(gateDirectory, name);
        Run(0, "pack", Path.Combine(root, "src/Package/Package.csproj"), "-c", "Release", "-nologo", "--no-restore",
            "--no-build", "-p:BuildProjectReferences=false", "-p:NuGetAudit=false", "-o", packages);
        var package = Directory.GetFiles(packages, "*.nupkg").Single();
        return (PackedFindings(package, stageRuntimeHash), package);
    }
    List<string> SwappedFindings()
    {
        var path = StageRuntimePath();
        var original = File.ReadAllBytes(path);
        File.WriteAllBytes(path, [.. original, 0]);
        try { return PackFindings("runtime-swapped", HashOf(original)).Findings; }
        finally { File.WriteAllBytes(path, original); }
    }
    void ClearReleaseOutputs()
    {
        var outputs = sourceProjects.SelectMany(project => new[] { "bin/Release", "obj/Release" }
            .Select(part => Path.Combine(root, Path.GetDirectoryName(project)!, part)));
        foreach (var directory in outputs.Where(Directory.Exists)) Directory.Delete(directory, true);
    }
    List<string> AssemblyFindings()
    {
        var findings = new List<string>();
        foreach (var (assembly, project) in controlled)
        {
            var path = StageOutput(project, assembly);
            if (!File.Exists(path) || ReflectionGate.AssemblyName(path) != assembly)
            {
                findings.Add($"{assembly}: the production stage did not produce {path}");
                continue;
            }
            if (ReflectionGate.ReferencesAssembly(path, treeName))
                findings.Add($"{assembly}: depends on the excluded {treeName}");
            findings.AddRange(ReflectionGate.ScanAssembly(path).Select(reference => $"{assembly}: {reference}"));
        }
        return findings;
    }
    (List<string> Findings, string Package) StageFindings(string name)
    {
        ClearReleaseOutputs();
        var stage = RunStage("production");
        Assert(stage.ExitCode == 0, $"the production stage failed ({name})\n{stage.Stdout}\n{stage.Stderr}");
        var stageRuntimeHash = HashOf(File.ReadAllBytes(StageRuntimePath()));
        var findings = AssemblyFindings();
        var packed = PackFindings(name, stageRuntimeHash);
        findings.AddRange(packed.Findings);
        return (findings, packed.Package);
    }
    string[] GeneratedSources()
    {
        var shardOutputs = Directory.Exists(artifacts)
            ? Directory.EnumerateFiles(artifacts, "*.rewritten.cs", SearchOption.AllDirectories) : [];
        var sampleOutputs = Directory.EnumerateFiles(
            Path.Combine(root, "tests/ConsumerSample/obj"), "*.rewritten.cs", SearchOption.AllDirectories);
        var files = shardOutputs.Concat(sampleOutputs).ToArray();
        Assert(files.Length > 0, "no rewritten sources found");
        return files;
    }
    void AssertReportsExactly(IEnumerable<string> reported, string[] expected, string situation) =>
        Assert(reported.SequenceEqual(expected), situation + ": the gate must report exactly\n"
            + string.Join("\n", expected) + "\nbut reported\n" + string.Join("\n", reported));
    string ScanStageOutput()
    {
        var (findings, package) = StageFindings("gate");
        var treePath = StageOutput(treeProject, treeName);
        Assert(File.Exists(treePath), "the production stage did not produce " + treePath);
        var treeBanned = ReflectionGate.ScanAssembly(treePath).Count;
        Console.WriteLine($"REFLECTION-GATE EXCLUDED: {treeName}: JIT-only IQueryable compatibility uses "
            + $"Expression/Queryable; banned-references={treeBanned}");
        Assert(treeBanned == 0, "tree assembly contains banned reflection member discovery");
        var banned = findings.Count + GeneratedSources().Sum(ReflectionGate.ScanSource);
        Console.WriteLine($"REFLECTION-GATE: scanned={controlled.Length} ({string.Join(", ", runtimeNames)}) "
            + $"package={Path.GetFileName(package)} banned-references={banned}");
        Assert(banned == 0, "reflection gate found banned references\n" + string.Join("\n", findings));
        return package;
    }
    void RuntimeAssetChangedControl()
    {
        var swapped = SwappedFindings();
        Console.WriteLine("REFLECTION-GATE NEGATIVE CONTROL (runtime asset changed after the stage): "
            + $"findings={swapped.Count}");
        AssertReportsExactly(swapped, [$"package: {runtimeAsset} is not what the production stage built"],
            "the runtime asset was changed between the stage and the package");
    }
    void RuntimePlantedControl()
    {
        var plantedFile = Path.Combine(root, "src/Runtime/LinqLiteReflectionPlanted.cs");
        File.WriteAllText(plantedFile, "public static class LinqLiteReflectionPlanted\n{\n"
            + "    public static object Find() => typeof(string).GetMethod(\"ToString\", System.Type.EmptyTypes)!;\n"
            + "    public static object Make() => System.Activator.CreateInstance<object>()!;\n}\n");
        List<string> caught;
        try { caught = StageFindings("runtime-planted").Findings; }
        finally { File.Delete(plantedFile); }
        var expected = new[] { "System.Type::GetMethod", "System.Activator::CreateInstance" }
            .SelectMany(reference => new[] { "Neemle.LinqLite: " + reference, $"package: {runtimeAsset}: {reference}" })
            .Order(StringComparer.Ordinal).ToArray();
        Console.WriteLine($"REFLECTION-GATE NEGATIVE CONTROL (Runtime): banned-references={caught.Count}");
        AssertReportsExactly(caught.Order(StringComparer.Ordinal), expected, "reflection planted in Runtime");
    }
    void MisplacedAssemblyControl(string package)
    {
        var widened = Path.Combine(gateDirectory, "widened.nupkg");
        File.Copy(package, widened);
        const string misplaced = "lib/net10.0/Neemle.LinqLite.Core.dll";
        using (var archive = ZipFile.Open(widened, ZipArchiveMode.Update))
            archive.CreateEntryFromFile(StageOutput("src/Core/Core.csproj", "Neemle.LinqLite.Core"), misplaced);
        var unmatched = ScanPackageFindings(widened);
        var outside = $"package: {misplaced} is a runtime assembly outside the controlled set";
        Assert(unmatched.Any(f => f.StartsWith(outside, StringComparison.Ordinal)),
            "package comparison accepted a compile-time assembly under lib/\n" + string.Join("\n", unmatched));
    }
    void CopyEntry(ZipArchive archive, ZipArchiveEntry entry, string name)
    {
        using var bytes = new MemoryStream();
        using (var stream = entry.Open()) stream.CopyTo(bytes);
        using var moved = archive.CreateEntry(name).Open();
        moved.Write(bytes.ToArray());
    }
    List<string> MovedAssetFindings(string package, string move, int index)
    {
        var variant = Path.Combine(gateDirectory, $"asset-{index}.nupkg");
        File.Copy(package, variant);
        using (var archive = ZipFile.Open(variant, ZipArchiveMode.Update))
        {
            var entry = archive.GetEntry(runtimeAsset);
            Assert(entry is not null, "the produced package has no " + runtimeAsset);
            if (move.Length > 0) CopyEntry(archive, entry!, move);
            entry!.Delete();
        }
        return ScanPackageFindings(variant);
    }
    void RuntimeAssetControl(string package)
    {
        string[] assetMoves = ["analyzers/dotnet/cs/Neemle.LinqLite.dll", "lib/net9.0/Neemle.LinqLite.dll", ""];
        for (var i = 0; i < assetMoves.Length; i++)
        {
            var label = assetMoves[i].Length > 0 ? "moved to " + assetMoves[i] : "removed";
            var refused = MovedAssetFindings(package, assetMoves[i], i);
            Console.WriteLine($"REFLECTION-GATE NEGATIVE CONTROL (runtime asset {label}): findings={refused.Count}");
            var expectedPrefix = $"package: no runtime asset {runtimeAsset}";
            Assert(refused.Any(f => f.StartsWith(expectedPrefix, StringComparison.Ordinal)),
                $"package comparison accepted the runtime asset {label}\n" + string.Join("\n", refused));
        }
    }
    void MemberControl()
    {
        var mutant = Path.Combine(gateDirectory, "members");
        Directory.CreateDirectory(mutant);
        File.WriteAllText(Path.Combine(mutant, "Mutant.csproj"), memberProject);
        File.WriteAllText(Path.Combine(mutant, "Mutant.cs"), memberSource);
        Run(0, "build", Path.Combine(mutant, "Mutant.csproj"));
        var reported = ReflectionGate.ScanAssembly(Path.Combine(mutant, "bin/Debug/net10.0/Mutant.dll"))
            .Distinct().Order(StringComparer.Ordinal).ToArray();
        var planned = new[]
        {
            "System.Type::GetMethod", "System.Type::GetType", "System.Linq.Expressions.Expression`1::Compile",
            "System.Type::MakeArrayType", "System.Array::CreateInstance", "System.Array::CreateInstanceFromArrayType",
            "System.Reflection.RuntimeReflectionExtensions::GetRuntimeMethods",
            "System.Reflection.IntrospectionExtensions::GetTypeInfo",
        }.Order(StringComparer.Ordinal).ToArray();
        Console.WriteLine($"REFLECTION-GATE NEGATIVE CONTROL: banned-references={reported.Length}");
        Assert(reported.SequenceEqual(planned),
            "reflection gate member control: reported [" + string.Join(", ", reported) + "]");
    }
    void DuplicateAssetControl(string package)
    {
        var duplicate = Path.Combine(gateDirectory, "duplicate-asset.nupkg");
        File.Copy(package, duplicate);

        using (var zip = ZipFile.Open(duplicate, ZipArchiveMode.Update))
        {
            var original = zip.GetEntry(runtimeAsset)!;
            using var bytes = new MemoryStream();
            using (var input = original.Open()) input.CopyTo(bytes);

            bytes.WriteByte(0);
            using var second = zip.CreateEntry(runtimeAsset).Open();
            second.Write(bytes.ToArray());
        }

        var duplicateFindings = ScanPackageFindings(duplicate);
        Assert(duplicateFindings.Count != 0, "duplicate runtime asset was accepted");
    }
    void RepeatedNameControl(string package)
    {
        string nuspec;
        using (var archive = ZipFile.OpenRead(package))
            nuspec = archive.Entries.Single(e => e.FullName.EndsWith(".nuspec", StringComparison.Ordinal)).FullName;
        string[] copies = [nuspec, nuspec.ToUpperInvariant()];
        for (var i = 0; i < copies.Length; i++)
        {
            var variant = Path.Combine(gateDirectory, $"repeated-{i}.nupkg");
            File.Copy(package, variant);
            using (var archive = ZipFile.Open(variant, ZipArchiveMode.Update))
                CopyEntry(archive, archive.GetEntry(nuspec)!, copies[i]);
            var reported = ScanPackageFindings(variant);
            Console.WriteLine($"REFLECTION-GATE NEGATIVE CONTROL (entry name repeated as {copies[i]}): "
                + $"findings={reported.Count}");
            AssertReportsExactly(reported, [$"package: {nuspec} is in the archive 2 times"],
                "an entry name repeated in the package");
        }
    }
    void EncodedAssetControl(string package)
    {
        var variant = Path.Combine(gateDirectory, "encoded-asset.nupkg");
        File.Copy(package, variant);
        using (var zip = ZipFile.Open(variant, ZipArchiveMode.Update))
        {
            using var bytes = new MemoryStream();
            using (var input = zip.GetEntry(runtimeAsset)!.Open())
                input.CopyTo(bytes);
            bytes.WriteByte(0);
            using var output = zip.CreateEntry(
                "lib/net10.0/Neemle.LinqLite%2Edll").Open();
            output.Write(bytes.ToArray());
        }

        Assert(ScanPackageFindings(variant).Count != 0,
            "package accepted an encoded alias of the runtime asset");
    }
    void EncodedNameControl(string package)
    {
        string[] names =
        [
            "lib/net10.0/Neemle.LinqLite%2Edll", "lib/net10.0/%4Eeemle.LinqLite.dll",
            "lib\\net10.0\\Neemle.LinqLite.dll", "lib/net10.0/../net10.0/Neemle.LinqLite.dll",
            "lib//net10.0/Neemle.LinqLite.dll",
        ];
        for (var i = 0; i < names.Length; i++)
        {
            var variant = Path.Combine(gateDirectory, $"noncanonical-{i}.nupkg");
            File.Copy(package, variant);
            using (var archive = ZipFile.Open(variant, ZipArchiveMode.Update))
                CopyEntry(archive, archive.GetEntry(runtimeAsset)!, names[i]);
            var reported = ScanPackageFindings(variant);
            Console.WriteLine($"REFLECTION-GATE NEGATIVE CONTROL (entry named {names[i]}): findings={reported.Count}");
            AssertReportsExactly(reported, [$"package: {names[i]} is not a canonical entry name"],
                "a non-canonical entry name in the package");
        }
    }
    void RepeatedAssetHashControl(string package)
    {
        var variant = Path.Combine(gateDirectory, "repeated-asset.nupkg");
        File.Copy(package, variant);
        using (var archive = ZipFile.Open(variant, ZipArchiveMode.Update))
            CopyEntry(archive, archive.GetEntry(runtimeAsset)!, runtimeAsset);
        var reported = PackedFindings(variant, HashOf([0]));
        Console.WriteLine($"REFLECTION-GATE NEGATIVE CONTROL (runtime asset repeated, hash wrong): "
            + $"findings={reported.Count}");
        AssertReportsExactly(reported, [$"package: {runtimeAsset} is in the archive 2 times"],
            "a package with a repeated runtime asset is refused before its bytes are hashed");
    }
    void RunReflectionGate()
    {
        try
        {
            var package = ScanStageOutput();
            DuplicateAssetControl(package);
            RepeatedNameControl(package);
            EncodedAssetControl(package);
            EncodedNameControl(package);
            RepeatedAssetHashControl(package);
            RuntimeAssetChangedControl();
            RuntimePlantedControl();
            MisplacedAssemblyControl(package);
            RuntimeAssetControl(package);
            MemberControl();
        }
        finally { if (Directory.Exists(gateDirectory)) Directory.Delete(gateDirectory, true); }
    }
    RunReflectionGate();
    Phase("provider builds, efficiency measurement and reflection gate");

    string[][] groups =
    [
        ["src/Linq.Lite", "src/Linq.Lite.Contracts", "src/Runtime"],
        ["src/Linq.Lite.Providers.InMemory.Plans", "tests/ConsumerSample"],
        ["src/Linq.Lite.Providers.InMemory"],
    ];
    var plantedDirectories = groups.SelectMany(g => g).Order(StringComparer.Ordinal);
    Assert(plantedDirectories.SequenceEqual(analyzed.Order(StringComparer.Ordinal)),
        "the analyzer control does not cover the controlled projects and the consumer sample");
    string PlantedAnnotated(string attribute) =>
        $"    [System.Diagnostics.CodeAnalysis.{attribute}(\"planted\")]\n"
        + "    internal static int Annotated() => 1;\n    internal static int Call() => Annotated();\n";
    const string dataFlowBody =
        "    internal static void Required([System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(\n"
        + "        System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicMethods)]\n"
        + "        System.Type type) { }\n    internal static void Call(System.Type type) => Required(type);\n";
    PlantedFamily[] families =
    [
        ("trim", "IL2026", "LinqLiteTrimPlanted", PlantedAnnotated("RequiresUnreferencedCode")),
        ("AOT", "IL3050", "LinqLiteAotPlanted", PlantedAnnotated("RequiresDynamicCode")),
        ("single-file", "IL3002", "LinqLiteSingleFilePlanted", PlantedAnnotated("RequiresAssemblyFiles")),
        ("trim data-flow", "IL2067", "LinqLiteDataFlowPlanted", dataFlowBody),
    ];
    string[] warningProperties =
    [
        "NoWarn", "WarningsNotAsErrors", "TreatWarningsAsErrors", "ILLinkTreatWarningsAsErrors", "CodeAnalysisRuleSet",
    ];
    string[] configItems = ["GlobalAnalyzerConfigFiles", "EditorConfigFiles"];
    var trimOrAotCode = new Regex(@"^IL[23]\d{3}$", RegexOptions.IgnoreCase);
    var severityLowered = new Regex(
        @"^\s*dotnet_(?:diagnostic\.IL\w*|analyzer_diagnostic(?:\.category-\w*(?:trim|aot|single)\w*)?)"
        + @"\.severity\s*=\s*(?:none|silent|suggestion)\b", RegexOptions.IgnoreCase | RegexOptions.Multiline);

    string[] ItemFiles(JsonElement items) => configItems.Where(name => items.TryGetProperty(name, out _))
        .SelectMany(name => items.GetProperty(name).EnumerateArray())
        .Select(item => item.GetProperty("FullPath").GetString()!).Distinct().ToArray();
    EvaluatedProject Evaluated(string project, string configuration, params string[] overrides)
    {
        var result = ProcessDotnet(["msbuild", project, "-nologo", $"-p:Configuration={configuration}", .. overrides,
            "-getProperty:" + string.Join(",", warningProperties), "-getItem:" + string.Join(",", configItems)]);
        Assert(result.ExitCode == 0, $"cannot evaluate {project} ({configuration})\n{result.Stdout}\n{result.Stderr}");
        using var json = JsonDocument.Parse(result.Stdout);
        var values = json.RootElement.GetProperty("Properties");
        var properties = warningProperties.ToDictionary(
            name => name, name => values.GetProperty(name).GetString() ?? "");
        var files = json.RootElement.TryGetProperty("Items", out var items) ? ItemFiles(items) : [];
        return (properties, files);
    }
    List<string> Suppressions(IReadOnlyDictionary<string, string> properties)
    {
        var problems = new List<string>();
        foreach (var name in new[] { "NoWarn", "WarningsNotAsErrors" })
        {
            var tokens = properties[name].Split(
                [';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            problems.AddRange(tokens.Where(token => trimOrAotCode.IsMatch(token))
                .Select(token => $"{name} holds {token}"));
        }
        foreach (var name in new[] { "TreatWarningsAsErrors", "ILLinkTreatWarningsAsErrors" })
            if (properties[name] != "true") problems.Add($"{name} is '{properties[name]}', not 'true'");
        if (properties["CodeAnalysisRuleSet"].Length != 0)
            problems.Add($"CodeAnalysisRuleSet is '{properties["CodeAnalysisRuleSet"]}', not empty");
        return problems;
    }
    bool IsConfigFile(string file) =>
        (Path.GetFileName(file) == ".editorconfig" || file.EndsWith(".globalconfig", StringComparison.Ordinal))
        && !file.Contains("/bin/", StringComparison.Ordinal) && !file.Contains("/obj/", StringComparison.Ordinal);
    List<string> ConfigFiles(string directory)
    {
        var folder = Path.GetFullPath(Path.Combine(root, directory));
        var files = new List<string>();
        for (string? above = folder; above is not null; above = Path.GetDirectoryName(above))
        {
            files.Add(Path.Combine(above, ".editorconfig"));
            files.AddRange(Directory.GetFiles(above, "*.globalconfig"));
        }
        files.AddRange(Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Where(IsConfigFile));
        return files.Where(File.Exists).Distinct().ToList();
    }
    List<string> LoweringFiles(IEnumerable<string> files) => files.Distinct()
        .Where(file => File.Exists(file) && severityLowered.IsMatch(File.ReadAllText(file)))
        .Select(file => $"{Path.GetRelativePath(root, file)}: lowers a trim or AOT diagnostic severity").ToList();
    List<string> ConfigurationFindings()
    {
        var findings = new List<string>();
        foreach (var directory in analyzed)
        {
            var project = $"{directory}/{Path.GetFileName(directory)}.csproj";
            var files = ConfigFiles(directory);
            foreach (var configuration in new[] { "Debug", "Release" })
            {
                var evaluated = Evaluated(project, configuration);
                findings.AddRange(Suppressions(evaluated.Properties)
                    .Select(problem => $"{project} ({configuration}): {problem}"));
                files.AddRange(evaluated.ConfigFiles);
            }
            findings.AddRange(LoweringFiles(files));
        }
        return findings;
    }
    List<string> SuppressionControls()
    {
        var clean = new Dictionary<string, string>
        {
            ["NoWarn"] = "1701;1702;NU5128", ["WarningsNotAsErrors"] = ";NU1900",
            ["TreatWarningsAsErrors"] = "true", ["ILLinkTreatWarningsAsErrors"] = "true", ["CodeAnalysisRuleSet"] = "",
        };
        var problems = new List<string>();
        if (Suppressions(clean).Count != 0) problems.Add("a clean configuration is refused");
        (string Name, string Value)[] bad =
        [
            ("NoWarn", "1701;IL2067"), ("NoWarn", "il3050"), ("WarningsNotAsErrors", "NU1900,IL2026"),
            ("TreatWarningsAsErrors", "false"), ("ILLinkTreatWarningsAsErrors", ""),
            ("CodeAnalysisRuleSet", "eng/quiet.ruleset"),
        ];
        foreach (var (name, value) in bad)
            if (Suppressions(new Dictionary<string, string>(clean) { [name] = value }).Count != 1)
                problems.Add($"{name}={value} is accepted");
        return problems;
    }
    List<string> SeverityControls()
    {
        string[] lowered =
        [
            "dotnet_diagnostic.IL2067.severity = none", "[*.cs]\ndotnet_diagnostic.IL3050.severity=suggestion",
            "dotnet_analyzer_diagnostic.severity = silent",
            "dotnet_analyzer_diagnostic.category-Trimming.severity = none",
        ];
        string[] kept =
        [
            "dotnet_diagnostic.IL2067.severity = error", "dotnet_diagnostic.CA1000.severity = none",
            "dotnet_analyzer_diagnostic.category-Style.severity = none", "generated_code = true",
        ];
        return [.. lowered.Where(text => !severityLowered.IsMatch(text)).Select(text => $"severity accepted: {text}"),
            .. kept.Where(text => severityLowered.IsMatch(text)).Select(text => $"severity refused: {text}")];
    }
    List<string> ListedConfigFindings()
    {
        var directory = Directory.CreateTempSubdirectory("linqlite-config-control-").FullName;
        try
        {
            var files = new[] { "quiet.globalconfig", "kept.globalconfig" }
                .Select(name => Path.Combine(directory, name)).ToArray();
            File.WriteAllText(files[0], "is_global = true\ndotnet_diagnostic.IL2077.severity = none\n");
            File.WriteAllText(files[1], "is_global = true\ndotnet_diagnostic.CA1000.severity = none\n");
            var items = string.Concat(files.Select(file => $"<GlobalAnalyzerConfigFiles Include=\"{file}\" />"));
            var injected = Path.Combine(directory, "inject.targets");
            File.WriteAllText(injected, $"<Project><ItemGroup>{items}</ItemGroup></Project>");
            var evaluated = Evaluated("src/Linq.Lite/Linq.Lite.csproj", "Release",
                $"-p:CustomAfterMicrosoftCommonTargets={injected}");
            return LoweringFiles(evaluated.ConfigFiles);
        }
        finally { Directory.Delete(directory, true); }
    }
    void RuleSetBypassControl()
    {
        var ruleDir = Directory.CreateTempSubdirectory("ruleset-bypass-").FullName;
        try
        {
            var ruleSet = Path.Combine(ruleDir, "suppress.ruleset");
            File.WriteAllText(ruleSet, """
                <?xml version="1.0" encoding="utf-8"?>
                <RuleSet Name="Suppress one IL diagnostic" ToolsVersion="15.0">
                  <Rules AnalyzerId="ILLink" RuleNamespace="ILLink">
                    <Rule Id="IL2077" Action="None" />
                  </Rules>
                </RuleSet>
                """);

            var evaluated = Evaluated("src/Linq.Lite/Linq.Lite.csproj", "Release",
                $"-p:CodeAnalysisRuleSet={ruleSet}");
            var findings = Suppressions(evaluated.Properties)
                .Concat(LoweringFiles(evaluated.ConfigFiles))
                .ToArray();

            Assert(findings.Length != 0, "rule-set suppression was accepted");
        }
        finally
        {
            Directory.Delete(ruleDir, true);
        }
    }
    void ParentEditorConfigControl()
    {
        Assert(root == "/work", "the parent editorconfig control writes above the working copy: stage container only");
        var parent = Directory.GetParent(root)!.FullName;
        var config = Path.Combine(parent, ".editorconfig");
        Assert(!File.Exists(config), "test requires an unused parent .editorconfig");
        try
        {
            File.WriteAllText(config,
                "[*.cs]\ndotnet_diagnostic.IL2077.severity = none\n");
            Assert(LoweringFiles(ConfigFiles("src/Linq.Lite")).Count != 0,
                "an ancestor editorconfig lowering IL2077 was missed");
        }
        finally { File.Delete(config); }
    }
    void ConfigurationControls()
    {
        var configurationFindings = ConfigurationFindings();
        Assert(configurationFindings.Count == 0,
            "trim and AOT diagnostics are suppressed or not errors\n" + string.Join("\n", configurationFindings));
        var controlProblems = SuppressionControls().Concat(SeverityControls()).ToList();
        Assert(controlProblems.Count == 0, "the suppression check is wrong\n" + string.Join("\n", controlProblems));
        var noWarned = Evaluated("src/Linq.Lite/Linq.Lite.csproj", "Release", "-p:NoWarn=IL2067");
        var hidden = Suppressions(noWarned.Properties);
        Console.WriteLine($"AOT-CONFIG-CONTROL: evaluated project with NoWarn=IL2067: findings={hidden.Count}");
        Assert(hidden.SequenceEqual(["NoWarn holds IL2067"]), "the evaluated configuration hides NoWarn=IL2067");
        var listed = ListedConfigFindings();
        Console.WriteLine($"AOT-CONFIG-CONTROL: config files added to the project by item: findings={listed.Count}");
        Assert(listed.Count == 1 && listed[0].Contains("/quiet.globalconfig: ", StringComparison.Ordinal),
            "the files listed by items must give exactly the one that lowers IL2077\n" + string.Join("\n", listed));
        RuleSetBypassControl();
        ParentEditorConfigControl();
    }
    string PlantedPath(string directory, PlantedFamily family) => Path.Combine(root, directory, family.Class + ".cs");
    string? PlantedMiss(string[] lines, string directory, PlantedFamily family)
    {
        var coded = lines.Where(line => line.Contains($"error {family.Code}:", StringComparison.Ordinal)).ToArray();
        if (coded.Length == 0) return $"{family.Family} analyzer: no error {family.Code} in the output ({directory})";
        var file = PlantedPath(directory, family);
        return coded.Any(line => line.Contains(file, StringComparison.Ordinal)) ? null
            : $"{family.Family} analyzer: {family.Code} is not reported in {file}";
    }
    List<string> PlantedRejections(string stage, string[] group)
    {
        var planted = group.SelectMany(directory => families.Select(family => (directory, family))).ToArray();
        try
        {
            foreach (var (directory, family) in planted)
                File.WriteAllText(PlantedPath(directory, family),
                    $"internal static class {family.Class}\n{{\n{family.Body}}}\n");
            var result = RunStage(stage);
            var lines = Lines(result.Stdout + "\n" + result.Stderr);
            var missed = planted.Select(item => PlantedMiss(lines, item.directory, item.family))
                .OfType<string>().ToList();
            if (result.ExitCode == 0) missed.Add("exit code 0: the stage built the planted violations");
            Console.WriteLine($"AOT-STAGE-CONTROL: {stage}: exit {result.ExitCode}, "
                + $"{string.Join(", ", families.Select(f => f.Code))} expected in {string.Join(", ", group)}: "
                + (missed.Count == 0 ? "all reported" : $"{missed.Count} missing"));
            if (missed.Count == 0) return [];
            var errors = lines.Where(line => line.Contains(": error ", StringComparison.Ordinal)).Distinct().Take(20);
            return [.. missed.Select(m => $"stage {stage}: {m}"), .. errors.Select(l => $"stage {stage} output: {l}")];
        }
        finally { foreach (var (directory, family) in planted) File.Delete(PlantedPath(directory, family)); }
    }
    void StageControls()
    {
        var rejections = new List<string>();
        foreach (var stage in new[] { "lint", "production" })
            foreach (var group in groups) rejections.AddRange(PlantedRejections(stage, group));
        Assert(rejections.Count == 0, "a stage did not reject every planted analyzer violation\n"
            + string.Join("\n", rejections));
    }

    ConfigurationControls();
    StageControls();
    Phase("analyzer control through the lint and production stages");
    }
    Console.WriteLine("PASS: slice " + slice + (whole ? " (fixtures, every corpus shard, gate, strict-set, probe, measure" + (runAudit ? ", audit" : "") + ")" : ""));
    Console.WriteLine($"verify: {assertions} assertions, {statuses} process-status checks");
    return 0;
}
catch (AssertionException e) { Console.Error.WriteLine("AssertionError: " + e.Message); return 1; }
catch (Exception e) { Console.Error.WriteLine("Error: " + e); return 1; }

sealed class AssertionException(string message) : Exception(message);

static class ReflectionGate
{
    // SDK-generated assembly identity attributes only; none perform member discovery.
    private static readonly HashSet<string> AssemblyAttributes = new(StringComparer.Ordinal)
    {
        "AssemblyCompanyAttribute", "AssemblyConfigurationAttribute", "AssemblyFileVersionAttribute",
        "AssemblyInformationalVersionAttribute", "AssemblyProductAttribute", "AssemblyTitleAttribute",
        "AssemblyVersionAttribute", "AssemblyMetadataAttribute"
    };
    private static readonly HashSet<string> TypeDiscovery = new(StringComparer.Ordinal)
    {
        "GetType", "MakeGenericType", "GetMethod", "GetMethods", "GetField", "GetFields", "GetProperty", "GetProperties",
        "InvokeMember", "GetInterfaces", "GetInterface", "GetGenericTypeDefinition", "GetGenericArguments",
        "GetMember", "GetMembers", "GetConstructor", "GetConstructors", "GetNestedType", "GetNestedTypes",
        "GetTypeHandle", "MakeArrayType"
    };
    private static readonly HashSet<(string Type, string Member)> BannedMembers = new()
    {
        ("System.Object", "GetType"), ("System.Array", "CreateInstance"),
        ("System.Array", "CreateInstanceFromArrayType"), ("System.Delegate", "DynamicInvoke"),
        ("System.MulticastDelegate", "DynamicInvoke"),
    };
    private static bool ReflectionMember(string type, string member) =>
        type.StartsWith("System.Reflection.", StringComparison.Ordinal)
        && !(member == ".ctor" && AssemblyAttributes.Contains(type["System.Reflection.".Length..]));
    private static bool Banned(string type, string member) =>
        ReflectionMember(type, member) || type == "System.Activator" || BannedMembers.Contains((type, member))
        || (type == "System.Type" && TypeDiscovery.Contains(member))
        || (type.StartsWith("System.Linq.Expressions.", StringComparison.Ordinal) && member == "Compile")
        || type.StartsWith("Microsoft.CSharp.RuntimeBinder.", StringComparison.Ordinal);

    public static bool ReferencesAssembly(string path, string name)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        return reader.AssemblyReferences.Any(handle => reader.GetString(reader.GetAssemblyReference(handle).Name) == name);
    }

    public static string AssemblyName(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        return reader.GetString(reader.GetAssemblyDefinition().Name);
    }

    public static List<string> ScanAssembly(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var found = new List<string>();
        foreach (var handle in reader.MemberReferences)
        {
            var reference = reader.GetMemberReference(handle);
            var type = TypeName(reader, reference.Parent);
            var member = reader.GetString(reference.Name);
            if (!Banned(type, member)) continue;
            Console.Error.WriteLine($"REFLECTION-GATE: {path}: {type}::{member}");
            found.Add($"{type}::{member}");
        }
        return found;
    }

    public static List<string> ScanPackage(string package, string[] controlled, string[] compileTime,
        string[] dependencies, string asset)
    {
        var findings = new List<string>();
        var assetName = Path.GetFileNameWithoutExtension(asset);
        var assetDirectory = asset[..(asset.LastIndexOf('/') + 1)];
        string? held = null;
        using var archive = ZipFile.OpenRead(package);
        var refused = NameFindings(archive);
        if (refused.Count != 0) return refused;
        foreach (var entry in archive.Entries.Where(IsAssembly))
        {
            var (name, scanned) = ScanEntry(entry, controlled, compileTime, assetDirectory);
            if (entry.FullName == asset) held = name;
            findings.AddRange(scanned);
        }
        if (held != assetName) findings.Add($"package: no runtime asset {asset} holding the assembly {assetName}");
        findings.AddRange(UnexpectedDependencies(archive, dependencies));
        return findings;
    }

    public static List<string> NameFindings(ZipArchive archive) =>
    [
        .. archive.Entries.Where(entry => !IsCanonical(entry.FullName))
            .Select(entry => $"package: {entry.FullName} is not a canonical entry name"),
        .. RepeatedEntries(archive),
    ];

    private static bool IsCanonical(string name) =>
        name == Uri.UnescapeDataString(name) && !name.Contains('\\')
        && !name.TrimEnd('/').Split('/').Any(segment => segment is "" or "." or "..");

    private static List<string> RepeatedEntries(ZipArchive archive) =>
        archive.Entries.GroupBy(entry => entry.FullName, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => $"package: {group.Key} is in the archive {group.Count()} times")
            .ToList();

    private static bool IsAssembly(ZipArchiveEntry entry) =>
        entry.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
        || entry.FullName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);

    private static (string Name, List<string> Findings) ScanEntry(
        ZipArchiveEntry entry, string[] controlled, string[] compileTime, string assetDirectory)
    {
        var extracted = Path.GetTempFileName();
        try
        {
            entry.ExtractToFile(extracted, true);
            var name = AssemblyName(extracted);
            var findings = new List<string>();
            if (entry.FullName.StartsWith("analyzers/dotnet/cs/", StringComparison.Ordinal)
                && compileTime.Contains(name)) return (name, findings);
            if (!controlled.Contains(name))
                findings.Add($"package: {entry.FullName} is a runtime assembly outside the controlled set");
            else
            {
                if (!entry.FullName.StartsWith(assetDirectory, StringComparison.Ordinal))
                    findings.Add($"package: {entry.FullName} is a controlled assembly outside {assetDirectory}");
                findings.AddRange(
                    ScanAssembly(extracted).Select(reference => $"package: {entry.FullName}: {reference}"));
            }
            return (name, findings);
        }
        finally { File.Delete(extracted); }
    }

    private static List<string> UnexpectedDependencies(ZipArchive archive, string[] allowed)
    {
        var nuspec = archive.Entries.Single(e => e.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));
        using var stream = nuspec.Open();
        var dependencies = XDocument.Load(stream).Descendants().Where(e => e.Name.LocalName == "dependency")
            .Select(e => (string?)e.Attribute("id") ?? "").Distinct();
        return dependencies.Where(id => !allowed.Contains(id)).Select(id => $"package: unexpected dependency {id}")
            .ToList();
    }

    private static string TypeName(MetadataReader reader, EntityHandle handle)
    {
        if (handle.Kind == HandleKind.TypeReference)
        {
            var type = reader.GetTypeReference((TypeReferenceHandle)handle);
            return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
        }
        if (handle.Kind == HandleKind.TypeSpecification)
            return reader.GetTypeSpecification((TypeSpecificationHandle)handle).DecodeSignature(new TypeNames(), (object?)null);
        return "";
    }

    private static readonly string[] SourceNames =
    [
        "GetType", "GetTypeHandle", "MakeGenericType", "MakeGenericMethod", "GetMethod", "GetMethods", "GetField",
        "GetFields", "GetProperty", "GetProperties", "InvokeMember", "GetInterfaces", "GetGenericTypeDefinition",
        "GetGenericArguments", "DynamicInvoke", "Compile", "GetConstructor", "GetConstructors", "GetMember",
        "GetMembers", "GetNestedType", "GetNestedTypes", "GetInterface", "GetRuntimeMethod", "GetRuntimeMethods",
        "GetRuntimeProperty", "GetRuntimeProperties", "GetRuntimeField", "GetRuntimeFields", "GetRuntimeEvent",
        "GetRuntimeEvents", "GetRuntimeInterfaceMap", "GetTypeInfo", "MakeArrayType",
    ];
    private static readonly string SourcePattern =
        @"\b(?:System\s*\.\s*Reflection|System\s*\.\s*Activator|Activator\s*\.|"
        + @"(?:Assembly|MethodInfo|PropertyInfo|FieldInfo|ConstructorInfo|BindingFlags)\s*\.|dynamic\b|"
        + $@"(?:{string.Join('|', SourceNames)})\s*\(|Array\s*\.\s*CreateInstance(?:FromArrayType)?\s*\()";
    private const string AssemblyAttributeStart = @"\[assembly:\s*(?:global::)?System\.Reflection\.Assembly";
    private const string IdentityAttribute = AssemblyAttributeStart
        + @"(?:Company|Configuration|FileVersion|InformationalVersion|Product|Title|Version|Metadata)"
        + @"Attribute\([^\r\n]*\)\]";
    private const string AotCompatibleAttribute = AssemblyAttributeStart
        + @"Metadata\(""(?:IsTrimmable|IsAotCompatible)"",\s*""True""\)\]";

    public static int ScanSource(string path)
    {
        var text = File.ReadAllText(path);
        text = Regex.Replace(text, @"(?m)^\s*(?:global\s+)?using\s+System\.Reflection\s*;\s*$", "");
        text = Regex.Replace(text, IdentityAttribute, "");
        text = Regex.Replace(text, AotCompatibleAttribute, "");
        var matches = Regex.Matches(text, SourcePattern);
        foreach (Match match in matches)
            Console.Error.WriteLine($"REFLECTION-GATE: {path}: {Snippet(text, match.Index)}");
        return matches.Count;
    }

    private static string Snippet(string text, int index)
    {
        var start = Math.Max(0, index - 50);
        return text.Substring(start, Math.Min(text.Length - start, 160));
    }

    private sealed class TypeNames : ISignatureTypeProvider<string, object?>
    {
        public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) => TypeName(reader, handle);
        public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => "";
        public string GetTypeFromSpecification(MetadataReader reader, object? context, TypeSpecificationHandle handle, byte rawTypeKind) => TypeName(reader, handle);
        public string GetGenericInstantiation(string genericType, System.Collections.Immutable.ImmutableArray<string> arguments) => genericType;
        public string GetArrayType(string elementType, ArrayShape shape) => elementType;
        public string GetByReferenceType(string elementType) => elementType;
        public string GetPointerType(string elementType) => elementType;
        public string GetSZArrayType(string elementType) => elementType;
        public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType;
        public string GetPinnedType(string elementType) => elementType;
        public string GetGenericMethodParameter(object? context, int index) => "";
        public string GetGenericTypeParameter(object? context, int index) => "";
        public string GetFunctionPointerType(MethodSignature<string> signature) => "";
        public string GetPrimitiveType(PrimitiveTypeCode typeCode) => "";
    }
}

// The spec conformance matrix (generated by the gate, published with the benchmark report): generated from the operator table of the specification (FR-020), the overloads of the System.Linq
// assemblies of the pinned SDK, and the report of the differential corpus (every site lists the framework overloads it used). The gate fails when a listed
// operator has no corpus row. The document is generated by every gate run and published by CI; no copy is committed.
static class SpecMatrix
{
    internal sealed record Site(string Location, string Status, string Reason, string[] Operators, string[] Clauses, string[] Context);
    private sealed record Overload(string Type, string Name, string Signature, System.Reflection.MethodInfo Method);

    // Reasons the planner gives when it has no designed explanation: the shape or overload simply is not handled.
    private static readonly string[] UnexplainedReasons =
        ["unsupported query shape or overload", "generated helper could not be compiled", "lowered query helper could not be compiled", "query-expression lowering is not supported", "query clause shape is not lowered"];

    private static string TypeText(Type type)
    {
        if (type.IsByRef) return TypeText(type.GetElementType()!);
        if (type.IsGenericParameter) return type.Name;
        if (type.IsArray) return TypeText(type.GetElementType()!) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
        if (Nullable.GetUnderlyingType(type) is { } underlying) return TypeText(underlying) + "?";
        var keyword = type == typeof(int) ? "int" : type == typeof(long) ? "long" : type == typeof(bool) ? "bool" : type == typeof(double) ? "double" : type == typeof(float) ? "float" :
            type == typeof(decimal) ? "decimal" : type == typeof(string) ? "string" : type == typeof(object) ? "object" : type == typeof(byte) ? "byte" : type == typeof(char) ? "char" : null;
        if (keyword != null) return keyword;
        var name = type.Name;
        var tick = name.IndexOf('`');
        if (tick >= 0) name = name[..tick];
        return type.IsGenericType ? name + "<" + string.Join(", ", type.GetGenericArguments().Select(TypeText)) + ">" : name;
    }

    private static IEnumerable<Overload> Overloads(Type? type) => type == null ? [] :
        type.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Select(m => new Overload(type.Name, m.Name, type.Name + "." + m.Name + "(" + string.Join(", ", m.GetParameters().Select(p => TypeText(p.ParameterType))) + ")", m))
            .DistinctBy(o => o.Signature).OrderBy(o => o.Signature, StringComparer.Ordinal);

    private static string Cell(string text) => text.Replace("|", "/").Replace("\n", " ");
    private static string OperatorOf(string signature) { var dot = signature.IndexOf('.'); return signature[(dot + 1)..signature.IndexOf('(')]; }

    internal static (string Document, List<string> Failures) Build(string specification, IReadOnlyList<Site> sites, string[] corpusLines)
    {
        var failures = new List<string>();
        var enumerable = Overloads(typeof(Enumerable)).ToList();
        var queryable = Overloads(typeof(Queryable)).ToList();
        var parallel = Overloads(typeof(ParallelEnumerable)).ToList();
        var asyncType = Type.GetType("System.Linq.AsyncEnumerable, System.Linq.AsyncEnumerable");
        var asyncOverloads = Overloads(asyncType).ToList();
        var known = enumerable.Concat(queryable).Concat(parallel).Concat(asyncOverloads).Select(o => o.Signature).ToHashSet(StringComparer.Ordinal);
        foreach (var site in sites)
            foreach (var signature in site.Operators.Where(s => !known.Contains(s)).Distinct())
                failures.Add($"{site.Location}: the report names {signature}, which is no overload of the pinned System.Linq (signature format drift)");

        // The operator table of FR-020: family and the names the cell lists.
        var lines = specification.Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        var start = Array.FindIndex(lines, l => l.StartsWith("### FR-020", StringComparison.Ordinal));
        var rows = lines.Skip(start + 1).TakeWhile(l => !l.StartsWith("### ", StringComparison.Ordinal)).Where(l => l.StartsWith("| ", StringComparison.Ordinal))
            .Select(l => l.Trim('|').Split('|').Select(c => c.Trim()).ToArray()).Where(c => c.Length == 2 && c[0] != "Сім'ї" && !c[0].StartsWith("---", StringComparison.Ordinal) && !c[0].StartsWith("Сім", StringComparison.Ordinal)).ToArray();
        if (rows.Length < 10) failures.Add("the operator table of FR-020 was not found in the specification");
        var enumerableNames = enumerable.Select(o => o.Name).Concat(queryable.Select(o => o.Name)).ToHashSet(StringComparer.Ordinal);
        var parallelNames = parallel.Select(o => o.Name).ToHashSet(StringComparer.Ordinal);
        var asyncNames = asyncOverloads.Select(o => o.Name).ToHashSet(StringComparer.Ordinal);

        var text = new System.Text.StringBuilder();
        var operatorRows = new List<string>();
        var overloadRows = new List<string>();
        var counts = new Dictionary<string, int>(StringComparer.Ordinal) { ["operators"] = 0, ["compiled"] = 0, ["mixed"] = 0, ["fallback"] = 0, ["unexplained"] = 0, ["missing"] = 0, ["absent"] = 0 };

        foreach (var row in rows)
        {
            var family = row[0];
            var tokens = Regex.Matches(row[1], @"[A-Z][A-Za-z]*").Select(m => m.Value).Distinct().ToList();
            if (family == "Partitioning") tokens.RemoveAll(t => t is "Index" or "Range");
            if (family == "Element") { tokens.Remove("OrDefault"); foreach (var element in tokens.ToArray()) tokens.Add(element + "OrDefault"); }
            if (family == "Async") continue;
            var inParallel = family == "Parallel";
            foreach (var name in tokens.Where(t => inParallel ? parallelNames.Contains(t) : enumerableNames.Contains(t) || t.EndsWith("OrDefault", StringComparison.Ordinal)))
            {
                counts["operators"]++;
                if (inParallel)
                {
                    var plinqSites = sites.Where(s => s.Operators.Any(o => o.StartsWith("ParallelEnumerable.", StringComparison.Ordinal) && OperatorOf(o) == name)).ToList();
                    if (plinqSites.Count == 0) { failures.Add($"spec operator {name} ({family}) has no corpus row"); counts["absent"]++; }
                    else counts["missing"]++;
                    var plinqCovered = parallel.Count(o => o.Name == name && plinqSites.Any(s => s.Operators.Contains(o.Signature)));
                    operatorRows.Add($"| {family} | {name} | ParallelEnumerable: {parallel.Count(o => o.Name == name)} | {plinqCovered} | {plinqSites.Count} | - | {plinqSites.Count(s => s.Status == "Fallback")} | - | {(plinqSites.Count == 0 ? "NO CORPUS ROW" : "Fallback-by-design (Strict: LL1001 family-not-lowered)")} | - | {(plinqSites.Count == 0 ? "-" : "family-not-lowered")} |");
                    continue;
                }
                var overloads = enumerable.Where(o => o.Name == name).ToList();
                var queryableOverloads = queryable.Count(o => o.Name == name);
                bool Sync(string o) => o.StartsWith("Enumerable.", StringComparison.Ordinal) || o.StartsWith("Queryable.", StringComparison.Ordinal);
                var mine = sites.Where(s => s.Operators.Any(o => Sync(o) && OperatorOf(o) == name)).ToList();
                var coveredCount = overloads.Count(o => mine.Any(s => s.Operators.Contains(o.Signature)));
                var compiledSites = mine.Where(s => s.Status == "Compiled").ToList();
                // A fallback site is attributed to every operator of its chain; the reason belongs to this operator only when it names it, has no designed text, or the chain is this operator alone.
                var allFallback = mine.Where(s => s.Status == "Fallback").ToList();
                var fallbackSites = allFallback.Where(s => UnexplainedReasons.Contains(s.Reason) || s.Reason.Contains(name, StringComparison.Ordinal) || s.Operators.Select(OperatorOf).Distinct().Count() == 1).ToList();
                var reasons = fallbackSites.GroupBy(s => s.Reason).OrderBy(g => g.Key, StringComparer.Ordinal).ToList();
                var explained = reasons.Where(g => !UnexplainedReasons.Contains(g.Key)).ToList();
                string status;
                if (!enumerableNames.Contains(name)) status = "Not in the target TFM";
                else if (mine.Count == 0) { status = "NO CORPUS ROW"; failures.Add($"spec operator {name} ({family}) has no corpus row"); counts["absent"]++; }
                else if (compiledSites.Count > 0 && allFallback.Count == 0) { status = "Compiled"; counts["compiled"]++; }
                else if (compiledSites.Count > 0) { status = "Compiled + fallback-by-design"; counts["mixed"]++; }
                else if (explained.Count == reasons.Count) { status = "Fallback-by-design"; counts["fallback"]++; }
                else { status = "Unsupported (no designed reason)"; counts["unexplained"]++; }
                var shapes = compiledSites.Select(s => string.Join(">", s.Operators.Select(OperatorOf))).Distinct(StringComparer.Ordinal).OrderBy(s => s.Length).ThenBy(s => s, StringComparer.Ordinal).ToList();
                var shapeText = shapes.Count == 0 ? "-" : string.Join("; ", shapes.Take(4)) + (shapes.Count > 4 ? $" (+{shapes.Count - 4} more)" : "");
                var reasonText = reasons.Count == 0 ? "-" : string.Join("; ", reasons.Select(g => $"{g.Count()}x {(g.Key.Length > 110 ? g.Key[..110] + "..." : g.Key)}"));
                operatorRows.Add($"| {family} | {name} | {overloads.Count} (+{queryableOverloads} Queryable) | {coveredCount} | {mine.Count} | {compiledSites.Count} | {fallbackSites.Count} | {allFallback.Count - fallbackSites.Count} | {status} | {Cell(shapeText)} | {Cell(reasonText)} |");
            }
            foreach (var token in Regex.Matches(row[1], @"[A-Z][A-Za-z]*").Select(m => m.Value).Distinct().Where(t => t is not ("OrDefault" or "PLINQ" or "API") && !(family == "Partitioning" && t is "Index" or "Range") && !(inParallel ? parallelNames : enumerableNames).Contains(t)))
                    operatorRows.Add($"| {family} | {token} | 0 | 0 | 0 | 0 | 0 | 0 | Not in the target TFM | - | - |");
        }

        // Every overload of the listed Enumerable operators and what the corpus did with it.
        var listed = operatorRows.Select(r => r.Split('|')[2].Trim()).ToHashSet(StringComparer.Ordinal);
        foreach (var overload in enumerable.Where(o => listed.Contains(o.Name)))
        {
            var used = sites.Where(s => s.Operators.Contains(overload.Signature)).ToList();
            var status = used.Count == 0 ? "no corpus row" : used.All(s => s.Status == "Compiled") ? "Compiled" : used.All(s => s.Status == "Fallback") ? "Fallback" : "Compiled + Fallback";
            overloadRows.Add($"| {overload.Signature} | {used.Count} | {used.Count(s => s.Status == "Compiled")} | {used.Count(s => s.Status == "Fallback")} | {status} |");
        }

        // Overload families FR-020 requires (comparers, indexed delegates, Index/Range, nullable values, explicit defaults), computed from the real signatures.
        var families = new (string Name, Func<Overload, bool> Test)[]
        {
            ("IEqualityComparer / IComparer argument", o => o.Method.GetParameters().Any(p => p.ParameterType.IsGenericType && p.ParameterType.Name is "IEqualityComparer`1" or "IComparer`1")),
            ("indexed predicate or selector (Func with an int index)", o => o.Method.GetParameters().Any(p => p.ParameterType.IsGenericType && p.ParameterType.Name.StartsWith("Func`", StringComparison.Ordinal) && p.ParameterType.GetGenericArguments().Length >= 3 && p.ParameterType.GetGenericArguments()[1] == typeof(int))),
            ("Index argument", o => o.Method.GetParameters().Any(p => p.ParameterType == typeof(Index))),
            ("Range argument", o => o.Method.GetParameters().Any(p => p.ParameterType == typeof(Range))),
            ("nullable value type (selector or element)", o => o.Method.GetParameters().Any(p => p.ParameterType.IsGenericType && p.ParameterType.GetGenericArguments().Any(a => Nullable.GetUnderlyingType(a) != null) || Nullable.GetUnderlyingType(p.ParameterType) != null) || (o.Method.GetParameters().Length > 0 && o.Method.GetParameters()[0].ParameterType.IsGenericType && o.Method.GetParameters()[0].ParameterType.GetGenericArguments().Any(a => Nullable.GetUnderlyingType(a) != null))),
            ("explicit default value argument", o => o.Method.GetParameters().Any(p => p.Name != null && p.Name.StartsWith("default", StringComparison.Ordinal))),
        };
        var familyRows = new List<string>();
        foreach (var (name, test) in families)
        {
            var members = enumerable.Where(test).ToList();
            var withRow = members.Count(o => sites.Any(s => s.Operators.Contains(o.Signature)));
            var compiledRows = members.Count(o => sites.Any(s => s.Status == "Compiled" && s.Operators.Contains(o.Signature)));
            var rowsOfFamily = members.Sum(o => sites.Count(s => s.Operators.Contains(o.Signature)));
            familyRows.Add($"| {name} | {members.Count} | {withRow} | {compiledRows} | {rowsOfFamily} |");
        }

        // Language constructs of FR-021 and FR-013, from the site records.
        var constructs = new (string Name, Func<Site, bool> Test)[]
        {
            ("extension-method call", s => s.Context.Contains("extension-call")), ("static call (Enumerable.X(source, ...))", s => s.Context.Contains("static-call")),
            ("query clause from", s => s.Clauses.Contains("from")), ("query clause where", s => s.Clauses.Contains("where")), ("query clause let", s => s.Clauses.Contains("let")),
            ("query clause join", s => s.Clauses.Contains("join")), ("query clause join ... into", s => s.Clauses.Contains("join-into")), ("query clause orderby", s => s.Clauses.Contains("orderby")),
            ("query clause group", s => s.Clauses.Contains("group")), ("query clause select", s => s.Clauses.Contains("select")), ("query continuation into", s => s.Clauses.Contains("into")),
            ("nested query (inside a LINQ lambda)", s => s.Context.Contains("nested-query")), ("generic method", s => s.Context.Contains("generic-method")),
            ("method group", s => s.Reason == "LINQ method group cannot be rewritten"), ("local function", s => s.Context.Contains("local-function")),
            ("lambda with a block body", s => s.Context.Contains("block-lambda")), ("expression-bodied member", s => s.Context.Contains("expression-bodied-member")),
            ("partial type", s => s.Context.Contains("partial-type")), ("top-level statements", s => s.Context.Contains("top-level-statement")),
        };
        var constructRows = constructs.Select(c =>
        {
            var mine = sites.Where(c.Test).ToList();
            var status = mine.Count == 0 ? "no corpus row" : mine.All(s => s.Status == "Compiled") ? "Compiled" : mine.All(s => s.Status == "Fallback") ? "Fallback-by-design" : "Compiled + fallback-by-design";
            return $"| {c.Name} | {mine.Count} | {mine.Count(s => s.Status == "Compiled")} | {mine.Count(s => s.Status == "Fallback")} | {status} |";
        }).ToList();

        // Terminal x first-stage coverage (batch 20): which terminal operator of a chain meets which chain head, from the sites of the corpus. A cell is empty when no corpus row
        // exists, and the status words are the same as above (a fallback with no designed reason is Unsupported).
        var terminalNames = new[] { "Count", "LongCount", "Any", "All", "First", "FirstOrDefault", "Last", "LastOrDefault", "Single", "SingleOrDefault", "ElementAt", "ElementAtOrDefault", "Contains", "Min", "Max", "MinBy", "MaxBy", "Sum", "Average", "Aggregate", "ToArray", "ToList", "ToDictionary", "ToHashSet", "ToLookup", "SequenceEqual" };
        var heads = new (string Name, Func<string, bool> Test)[]
        {
            ("Where", n => n == "Where"), ("Select", n => n == "Select"), ("Skip/Take", n => n is "Skip" or "Take" or "SkipWhile" or "TakeWhile" or "SkipLast" or "TakeLast"),
            ("OrderBy", n => n is "OrderBy" or "OrderByDescending" or "Order" or "OrderDescending" or "ThenBy" or "ThenByDescending" or "Reverse"), ("Distinct", n => n is "Distinct" or "DistinctBy"),
            ("Join", n => n is "Join" or "LeftJoin" or "RightJoin"), ("GroupJoin", n => n == "GroupJoin"), ("GroupBy", n => n == "GroupBy"),
            ("set", n => n is "Union" or "UnionBy" or "Intersect" or "IntersectBy" or "Except" or "ExceptBy"), ("Concat/Zip", n => n is "Concat" or "Zip"),
            ("Append/Prepend/DefaultIfEmpty/Chunk", n => n is "Append" or "Prepend" or "DefaultIfEmpty" or "Chunk"),
        };
        var headNames = new[] { "array", "List<T>", "IEnumerable<T>", "other source" }.Concat(heads.Select(h => h.Name)).Append("other stage").ToArray();
        string Label(string signature)
        {
            var open = signature.IndexOf('(');
            var inner = signature[(open + 1)..^1];
            var parts = new List<string>(); var depth = 0; var startAt = 0;
            for (var k = 0; k < inner.Length; k++)
            {
                if (inner[k] is '<' or '(') depth++; else if (inner[k] is '>' or ')') depth--;
                else if (inner[k] == ',' && depth == 0) { parts.Add(inner[startAt..k].Trim()); startAt = k + 1; }
            }
            parts.Add(inner[startAt..].Trim());
            var name = OperatorOf(signature);
            var tags = new List<string>();
            foreach (var p in parts.Skip(1))
            {
                string? tag = null;
                if (p == "TSource") tag = "default";
                else if (p == "TAccumulate") tag = "seed";
                else if (p.StartsWith("Func<", StringComparison.Ordinal)) tag = p.EndsWith(", bool>", StringComparison.Ordinal) && !p.Contains("int,", StringComparison.Ordinal) ? "predicate" : name == "Aggregate" ? (p.StartsWith("Func<TAccumulate, TResult>", StringComparison.Ordinal) ? "result" : "function") : "selector";
                else if (p.StartsWith("IEqualityComparer<", StringComparison.Ordinal) || p.StartsWith("IComparer<", StringComparison.Ordinal)) tag = "comparer";
                else if (p == "Index") tag = "index";
                if (tag != null && !tags.Contains(tag)) tags.Add(tag);
            }
            return tags.Count == 0 ? name : name + "(" + string.Join(", ", tags) + ")";
        }
        var labelOrder = terminalNames.SelectMany(t => enumerable.Where(o => o.Name == t).Select(o => Label(o.Signature))).Distinct(StringComparer.Ordinal).ToList();
        var terminalCells = new Dictionary<(string Label, string Head), List<Site>>();
        foreach (var site in sites.Where(x => x.Operators.Length != 0 && x.Operators.All(o => o.StartsWith("Enumerable.", StringComparison.Ordinal))))
        {
            var last = site.Operators[^1];
            var label = terminalNames.Contains(OperatorOf(last)) ? Label(last) : "(foreach or deferred)";
            var head = site.Operators.Length == 1
                ? (site.Context.Contains("source-array") ? "array" : site.Context.Contains("source-list") ? "List<T>" : site.Context.Contains("source-enumerable") ? "IEnumerable<T>" : "other source")
                : heads.FirstOrDefault(h => h.Test(OperatorOf(site.Operators[0]))).Name ?? "other stage";
            if (!terminalCells.TryGetValue((label, head), out var cell)) terminalCells[(label, head)] = cell = [];
            cell.Add(site);
        }
        string CellText(List<Site>? cell)
        {
            if (cell == null || cell.Count == 0) return "-";
            var compiled = cell.Count(x => x.Status == "Compiled"); var fallback = cell.Count(x => x.Status == "Fallback"); var unexplained = cell.Count(x => x.Status == "Fallback" && UnexplainedReasons.Contains(x.Reason));
            if (fallback == 0) return "C" + compiled;
            if (compiled == 0) return unexplained == 0 ? "F" + fallback : "U" + fallback;
            return $"M{compiled}C{fallback}F";
        }
        var terminalRows = new List<string>(); var terminalReasons = new List<string>();
        var cellTotals = new Dictionary<string, int>(StringComparer.Ordinal) { ["C"] = 0, ["F"] = 0, ["U"] = 0, ["M"] = 0, ["empty"] = 0 };
        foreach (var label in labelOrder.Append("(foreach or deferred)"))
        {
            var cells = headNames.Select(h => CellText(terminalCells.GetValueOrDefault((label, h)))).ToArray();
            foreach (var c in cells) cellTotals[c == "-" ? "empty" : c[..1]]++;
            terminalRows.Add($"| {label} | " + string.Join(" | ", cells) + " |");
            foreach (var h in headNames)
                foreach (var group in (terminalCells.GetValueOrDefault((label, h)) ?? []).Where(x => x.Status == "Fallback").GroupBy(x => x.Reason).OrderBy(g => g.Key, StringComparer.Ordinal))
                    terminalReasons.Add($"- {label} x {h}: {group.Count()}x {(group.Key.Length > 150 ? group.Key[..150] + "..." : group.Key)}");
        }

        text.AppendLine("# Spec conformance matrix");
        text.AppendLine();
        text.AppendLine("GENERATED by `eng/scripts/Verify.cs` (integration gate) on every CI run and published beside the benchmark report (artifact `spec-conformance` of the run; `spec-conformance.md` next to `latest.md` on the `benchmarks` branch). No copy is committed.");
        text.AppendLine();
        text.AppendLine("Sources: the operator table of `Linq.Lite-Specification.md` FR-020 (family and operator names), the public overloads of `System.Linq.Enumerable`, `Queryable`, `ParallelEnumerable` and `AsyncEnumerable` of the pinned SDK (`" + System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription + "`), and the Soft report of the differential corpus (`tests/CompilerIntegration/Corpus`), in which every query site lists the framework overloads it used, its language context and its status.");
        text.AppendLine();
        text.AppendLine("Gate: the integration stage fails when a listed operator has no corpus row, when the report names an overload the pinned System.Linq does not have, (the corpus rows state their own claims: a line without a `// fallback` marker must compile, a line with it must stay on the BCL, a `lambdas:` marker pins what became of the lambdas).");
        text.AppendLine();
        text.AppendLine($"Corpus sites: {sites.Count} ({sites.Count(s => s.Status == "Compiled")} Compiled, {sites.Count(s => s.Status == "Fallback")} Fallback). Operators of FR-020 checked: {counts["operators"]}: {counts["compiled"]} Compiled, {counts["mixed"]} Compiled with fallback-by-design shapes, {counts["fallback"]} Fallback-by-design only, {counts["unexplained"]} Unsupported without a designed reason, {counts["missing"]} PLINQ operators not lowered (Strict LL1001), {counts["absent"]} without a corpus row.");
        text.AppendLine();
        text.AppendLine("Fallback counts are site counts, per operator: a site is counted for each operator of its chain, so the columns do not add up to the total of Fallback sites above. A fallback site is attributed to every operator in its chain: the own-reason column counts the sites whose reason names the operator (or has no designed text, or whose chain is the operator alone), the other column counts the sites declined for a neighbour's reason.");
        text.AppendLine();
        text.AppendLine("Status words: **Compiled** every corpus row of the operator is compiled (no fallback site in any chain that contains it); **Compiled + fallback-by-design** some shapes compile and others stay on the BCL for a stated reason; **Fallback-by-design** every row stays on the BCL for a stated reason; **Unsupported (no designed reason)** the planner has no reason text for the rows it declines, so the shape is simply not handled; **Fallback-by-design (Strict: LL1001 family-not-lowered)** the operator belongs to a family without a lowering (PLINQ, async, Queryable): Soft keeps the call, Strict refuses it; **NO CORPUS ROW** fails the gate.");
        text.AppendLine();
        text.AppendLine("## Operators (FR-020)");
        text.AppendLine();
        text.AppendLine("| Family | Operator | Overloads in the TFM | Overloads with a corpus row | Corpus rows | Compiled | Fallback (own reason) | Fallback (another operator's reason) | Status | Compiled shapes (chain, source first) | Fallback reasons of this operator |");
        text.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var row in operatorRows) text.AppendLine(row);
        text.AppendLine();
        text.AppendLine("## Async family (FR-020)");
        text.AppendLine();
        var asyncMentioned = sites.SelectMany(s => s.Operators).Where(o => o.StartsWith("AsyncEnumerable.", StringComparison.Ordinal)).Select(OperatorOf).Distinct().Count();
        if (asyncType == null) text.AppendLine("`System.Linq.AsyncEnumerable` is not part of the pinned SDK.");
        else
        {
            text.AppendLine($"`System.Linq.AsyncEnumerable` has {asyncOverloads.Count} public overloads of {asyncNames.Count} operators in the pinned SDK; {asyncMentioned} of the operators have a corpus site. No Async operator is lowered: Soft keeps the call, Strict refuses it (LL1001, `family-not-lowered`), and the metadata audit of the emitted assembly sees it as well.");
            if (asyncMentioned == 0) failures.Add("the Async family of FR-020 has no corpus row");
        }
        text.AppendLine();
        text.AppendLine($"Other PLINQ operators beyond the eight the specification names: {parallelNames.Count} operators in `ParallelEnumerable`, {sites.SelectMany(s => s.Operators).Where(o => o.StartsWith("ParallelEnumerable.", StringComparison.Ordinal)).Select(OperatorOf).Distinct().Count()} have a corpus site.");
        text.AppendLine();
        text.AppendLine("## Overload families required by FR-020");
        text.AppendLine();
        text.AppendLine("Counted over the `Enumerable` overloads of the pinned SDK. 'Compiled rows' counts overloads that have at least one Compiled corpus site.");
        text.AppendLine();
        text.AppendLine("| Family | Overloads in the TFM | With a corpus row | With a Compiled row | Corpus rows |");
        text.AppendLine("|---|---|---|---|---|");
        foreach (var row in familyRows) text.AppendLine(row);
        text.AppendLine();
        text.AppendLine("`null` arguments and generic constraints are required by FR-020 as well; they are not visible in a signature, so this generator does not classify them (read the corpus cases named `*-null-*`).");
        text.AppendLine();
        text.AppendLine("## Language constructs (FR-021, FR-013)");
        text.AppendLine();
        text.AppendLine("| Construct | Corpus rows | Compiled | Fallback | Status |");
        text.AppendLine("|---|---|---|---|---|");
        foreach (var row in constructRows) text.AppendLine(row);
        text.AppendLine();
        text.AppendLine("## Terminal x first stage");
        text.AppendLine();
        text.AppendLine("Each corpus site of the synchronous operators is placed by its terminal operator (rows: the overload shape, from the pinned `Enumerable`) and by what the chain starts with (columns: the source type when the chain is the terminal alone, otherwise the first stage). Cells: `-` no corpus row; `Cn` n sites, all Compiled; `Fn` n sites, all Fallback by design; `Un` n sites, Fallback with no designed reason (Unsupported); `MaCbF` a Compiled and b Fallback sites. Chains that end without a terminal (a deferred iterator, a foreach) are in the last row.");
        text.AppendLine();
        text.AppendLine($"Cells: {cellTotals["C"]} Compiled, {cellTotals["M"]} mixed, {cellTotals["F"]} Fallback by design, {cellTotals["U"]} Unsupported, {cellTotals["empty"]} without a corpus row, of {labelOrder.Count * headNames.Length + headNames.Length}.");
        text.AppendLine();
        text.AppendLine("| Terminal | " + string.Join(" | ", headNames) + " |");
        text.AppendLine("|---|" + string.Concat(headNames.Select(_ => "---|")));
        foreach (var row in terminalRows) text.AppendLine(row);
        text.AppendLine();
        text.AppendLine("Fallback reasons by cell:");
        text.AppendLine();
        foreach (var reason in terminalReasons) text.AppendLine(reason);
        text.AppendLine();
        text.AppendLine("## Every overload of the listed operators");
        text.AppendLine();
        text.AppendLine("| Overload | Corpus rows | Compiled | Fallback | Status |");
        text.AppendLine("|---|---|---|---|---|");
        foreach (var row in overloadRows) text.AppendLine(row);
        return (text.ToString(), failures);
    }
}
