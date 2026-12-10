#:property PublishAot=false
#:property NuGetAudit=false
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

#if !LINQ_RUNNER_LIBRARY
[DllImport("libc")] static extern uint umask(uint mask);

static string Clip(string value) => value.Length <= 32 ? value : value[..32] + "...";

static int RunProcess(string workdir, string file, params string[] arguments)
{
    var start = new ProcessStartInfo(file) { UseShellExecute = false, WorkingDirectory = workdir };
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    using var process = Process.Start(start)!;
    process.WaitForExit();
    return process.ExitCode;
}

static void CopyTree(string source, string destination, bool top = true)
{
    // Same exclusions as the tar copy this replaces: ./.git, ./.claude, ./artifacts at the root and any path component named bin or obj.
    Directory.CreateDirectory(destination);
    foreach (var entry in new DirectoryInfo(source).EnumerateFileSystemInfos())
    {
        if (entry.Name is "bin" or "obj") continue;
        if (top && (entry.Name is ".git" or ".claude" or "artifacts")) continue;
        var target = Path.Combine(destination, entry.Name);
        if (entry.LinkTarget is { } link) File.CreateSymbolicLink(target, link);
        else if (entry is DirectoryInfo directory) CopyTree(directory.FullName, target, false);
        else { File.Copy(entry.FullName, target, true); File.SetUnixFileMode(target, File.GetUnixFileMode(entry.FullName)); }
    }
}

// Packages (LINQ-16). When the runner mounted /feed, the packages of the committed lock files are there as .nupkg files; this container restores from it, in locked mode, with no other source. Locked mode alone is not
// trusted (a file of the repository can switch it off), so the lock files of the working copy are compared with the ones in /source afterwards: one created, changed or removed by the restore fails the stage.
static IEnumerable<string> FilesNamed(string root, Func<string, bool> match)
{
    var pending = new Stack<string>();
    pending.Push(root);
    while (pending.Count > 0)
    {
        var directory = pending.Pop();
        foreach (var file in Directory.EnumerateFiles(directory)) if (match(Path.GetFileName(file))) yield return Path.GetRelativePath(root, file).Replace('\\', '/');
        foreach (var child in Directory.EnumerateDirectories(directory)) if (Path.GetFileName(child) is not ("bin" or "obj")) pending.Push(child);
    }
}

static bool HasPackageReference(string path)
{
    using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
    return XDocument.Load(reader).Descendants().Any(e => e.Name.LocalName is "PackageReference" or "PackageVersion" or "GlobalPackageReference");
}

static int Prologue()
{
    foreach (var line in File.ReadLines("/proc/self/mountinfo"))
    {
        var fields = line.Split(' ');
        if (fields.Length >= 6 && (fields[4] == "/feed" || fields[4].StartsWith("/feed/", StringComparison.Ordinal)) && !fields[5].Split(',').Contains("ro")) { Console.Error.WriteLine("runner: writable mount under /feed: " + fields[4]); return 1; }
    }
    var bad = false;
    // A package reference belongs in a project file that has its lock file next to it; a props or targets file that lists packages would give every project packages without a lock file of its own.
    foreach (var relative in FilesNamed("/work", n => n.EndsWith(".csproj", StringComparison.Ordinal) || n.EndsWith(".props", StringComparison.Ordinal) || n.EndsWith(".targets", StringComparison.Ordinal)))
    {
        try
        {
            if (!HasPackageReference(Path.Combine("/work", relative))) continue;
            if (!relative.EndsWith(".csproj", StringComparison.Ordinal)) { Console.Error.WriteLine($"runner: {relative} lists packages; package references belong in a project file with a packages.lock.json"); bad = true; }
            else if (!File.Exists(Path.Combine("/source", Path.GetDirectoryName(relative) ?? string.Empty, "packages.lock.json"))) { Console.Error.WriteLine($"runner: {relative} references a package and has no packages.lock.json next to it"); bad = true; }
        }
        catch (XmlException) { Console.Error.WriteLine($"runner: {relative} is not readable as XML"); bad = true; }
    }
    if (bad) return 1;
    var code = RunProcess("/work", "dotnet", "restore", "Linq.Lite.slnx", "--source", "/feed", "--locked-mode", "-p:NuGetAudit=false");
    if (code != 0) return code;
    var before = FilesNamed("/source", n => n == "packages.lock.json").OrderBy(p => p, StringComparer.Ordinal).ToList();
    var after = FilesNamed("/work", n => n == "packages.lock.json").OrderBy(p => p, StringComparer.Ordinal).ToList();
    if (!before.SequenceEqual(after)) { Console.Error.WriteLine($"runner: the restore created or removed a packages.lock.json: [{string.Join(", ", before)}] became [{string.Join(", ", after)}]"); return 1; }
    foreach (var relative in before)
        if (!File.ReadAllBytes(Path.Combine("/source", relative)).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine("/work", relative)))) { Console.Error.WriteLine($"runner: the restore changed {relative}"); return 1; }
    Console.WriteLine($"RESTORE: locked-mode restore from /feed passed; {before.Count} lock files unchanged");
    return 0;
}

const string UnknownSlice = "runner: eng/scripts/verify.slice is not one of the slices of eng/scripts/Verify.cs";

static (string Checked, string Missing)? IntegrationScope(string slice)
{
    var named = $"the {slice} slice of eng/scripts/Verify.cs, selected by eng/scripts/verify.slice";
    return slice switch
    {
        "core" => ("the core slice of eng/scripts/Verify.cs in one process (fixtures, every corpus shard, gate, "
            + "strict-set, probe, efficiency, reflection gate)",
            "unit tests, advisory audit, the final-audit slice (stage audit)"),
        "all" => ("the whole of eng/scripts/Verify.cs (the core slice and the final-audit slice), selected by "
            + "eng/scripts/verify.slice", "unit tests, advisory audit"),
        "audit" => (named, "the corpus differential, efficiency, unit tests"),
        "fixtures" => (named, "the corpus, efficiency, unit tests"),
        "strict-set" or "probe" => (named, "the rest of the corpus, efficiency, unit tests"),
        "measure" => (named, "the corpus, unit tests"),
        "gate" => (named, "that the shards ran their differential, strict-set builds, probes, efficiency, unit tests"),
        _ when Regex.IsMatch(slice, @"^shard:[1-4]\z") => (named, "the conformance matrix rules, the other shards, "
            + "strict-set, probes, efficiency, unit tests"),
        _ => null,
    };
}

static int Stage(string[] a)
{
    var stage = a[1];
    Console.WriteLine("RUNNER-STAGE-START");
    var bad = false;
    foreach (var line in File.ReadLines("/proc/self/mountinfo"))
    {
        var fields = line.Split(' ');
        if (fields.Length < 6) continue;
        if ((fields[4] == "/source" || fields[4].StartsWith("/source/", StringComparison.Ordinal)) && !fields[5].Split(',').Contains("ro"))
        { Console.Error.WriteLine("runner: writable mount under /source: " + fields[4]); bad = true; }
    }
    if (bad) return 1;
    Directory.CreateDirectory("/work");
    try { CopyTree("/source", "/work"); }
    catch (Exception) { Console.Error.WriteLine("runner: source copy failed"); return 1; }
    string expected;
    try
    {
        using var json = JsonDocument.Parse(File.ReadAllBytes("/work/global.json"));
        expected = json.RootElement.GetProperty("sdk").GetProperty("version").GetString() ?? "";
        if (expected.Length == 0) throw new FormatException();
    }
    catch (Exception) { Console.Error.WriteLine("runner: global.json missing, malformed or lacks sdk.version"); return 1; }
    string actual;
    try
    {
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, WorkingDirectory = "/work", RedirectStandardOutput = true };
        start.ArgumentList.Add("--version");
        using var process = Process.Start(start)!;
        actual = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new InvalidOperationException();
    }
    catch (Exception) { Console.Error.WriteLine("runner: unable to determine SDK version"); return 1; }
    if (actual != expected) { Console.Error.WriteLine($"runner: SDK mismatch: expected {expected}, got {actual}"); return 1; }
    int code;
    // With /feed the restore has been done above and the commands that follow do not restore again (a second restore would use other sources).
    var hasFeed = Directory.Exists("/feed");
    if (hasFeed && (code = Prologue()) != 0) return code;
    var noRestore = hasFeed ? new[] { "--no-restore" } : Array.Empty<string>();
    switch (stage)
    {
        case "lint":
            Console.WriteLine("CHECKED: warning-as-error build and format. NOT CHECKED: tests, dependency advisories.");
            if ((code = RunProcess("/work", "dotnet", ["build", "Linq.Lite.slnx", "-warnaserror", .. noRestore])) != 0) return code;
            return RunProcess("/work", "dotnet", "format", "Linq.Lite.slnx", "--verify-no-changes", "--no-restore");
        case "unit":
            Console.WriteLine("CHECKED: unit tests and executed count. NOT CHECKED: integration, advisory audit.");
            // Everything this container writes into the results directory must stay removable by the invoking user, who is not root.
            umask(0);
            if ((code = RunProcess("/work", "dotnet", ["test", "Linq.Lite.slnx", "--logger", "trx", "--results-directory", a[2], .. noRestore])) != 0) return code;
            File.WriteAllLines(Path.Combine(a[2], "assemblies.txt"), Directory.EnumerateFiles("/work", "*.dll", SearchOption.AllDirectories)
                .Where(p => p.Replace('\\', '/').Contains("/bin/")).Select(p => Path.GetFileName(p)!));
            return TestExpectation.WriteList("/work", a[2]);
        case "integration":
            var sliceFile = "/work/eng/scripts/verify.slice";
            var integrationSlice = File.Exists(sliceFile) ? File.ReadAllText(sliceFile).Trim() : "core";
            if (IntegrationScope(integrationSlice) is not { } scope)
            {
                Console.Error.WriteLine(UnknownSlice);
                return 1;
            }
            Console.WriteLine($"CHECKED: compiler host build and {scope.Checked}. NOT CHECKED: {scope.Missing}.");
            if ((code = RunProcess("/work", "dotnet", "build", "src/Linq.Lite.Build/Linq.Lite.Build.csproj")) != 0) return code;
            return RunProcess("/work", "dotnet", "run", "eng/scripts/Verify.cs", "--", "/work", integrationSlice);
        case "integration-1": case "integration-2": case "integration-3": case "integration-4":
            Console.WriteLine($"CHECKED: compiler host build and corpus shard {stage[^1]} of eng/scripts/Verify.cs (differential Baseline against Soft over a fixed set of case files; writes the shard file). NOT CHECKED: the conformance matrix rules (stage integration-gate), the other shards, strict-set, probes, efficiency, unit tests.");
            if ((code = RunProcess("/work", "dotnet", "build", "src/Linq.Lite.Build/Linq.Lite.Build.csproj")) != 0) return code;
            umask(0);
            return RunProcess("/work", "dotnet", "run", "eng/scripts/Verify.cs", "--", "/work", "shard:" + stage[^1], a[2]);
        case "integration-gate":
            Console.WriteLine("CHECKED: the shard files of all corpus shards (present, of this tree, owning exactly the corpus files), the conformance matrix rules (an operator of the specification without a corpus row, an overload the SDK does not have), the Strict-set sites; it also generates the matrix and the corpus status report for publication. NOT CHECKED: that the shards ran their differential (their own jobs), strict-set builds, probes, efficiency, unit tests.");
            if ((code = RunProcess("/work", "dotnet", "build", "src/Linq.Lite.Build/Linq.Lite.Build.csproj")) != 0) return code;
            return RunProcess("/work", "dotnet", "run", "eng/scripts/Verify.cs", "--", "/work", "gate", "/shards");
        case "fixtures": case "strict-set": case "probe": case "measure":
            Console.WriteLine(stage switch
            {
                "fixtures" => "CHECKED: compiler host build and the fixture slice of eng/scripts/Verify.cs (Baseline, Soft and Strict builds of the fixture, differential output, PDB documents, report determinism, provider modes, fail-closed Strict). NOT CHECKED: corpus, efficiency, unit tests.",
                "strict-set" => "CHECKED: compiler host build and the Strict-set slice of eng/scripts/Verify.cs (Strict and Baseline builds of the Strict-set corpus, equal output, allocation). NOT CHECKED: the rest of the corpus, efficiency, unit tests.",
                "probe" => "CHECKED: compiler host build and the probe slice of eng/scripts/Verify.cs (unsupported, source-defined and generator corpora, the framework identity of the pinned SDK). NOT CHECKED: the rest of the corpus, efficiency, unit tests.",
                _ => "CHECKED: compiler host build and the measure slice of eng/scripts/Verify.cs (provider builds, the efficiency gate generated <= plain, the reflection gate). NOT CHECKED: the corpus, unit tests.",
            });
            if ((code = RunProcess("/work", "dotnet", "build", "src/Linq.Lite.Build/Linq.Lite.Build.csproj")) != 0) return code;
            return RunProcess("/work", "dotnet", "run", "eng/scripts/Verify.cs", "--", "/work", stage);
        case "audit":
            Console.WriteLine("CHECKED: compiler host build and the final-audit slice of eng/scripts/Verify.cs (Strict audit proofs, planted mutants of the audit and of the support code). NOT CHECKED: corpus differential, efficiency, unit tests.");
            if ((code = RunProcess("/work", "dotnet", "build", "src/Linq.Lite.Build/Linq.Lite.Build.csproj")) != 0) return code;
            return RunProcess("/work", "dotnet", "run", "eng/scripts/Verify.cs", "--", "/work", "audit");
        case "production":
            Console.WriteLine("CHECKED: Release build. NOT CHECKED: deployment, tests, advisory audit.");
            return RunProcess("/work", "dotnet", ["build", "Linq.Lite.slnx", "-c", "Release", .. noRestore]);
        case "security":
            Console.WriteLine("CHECKED: offline dependency resolution consistency.");
            Console.WriteLine("NOT CHECKED: vulnerability advisories, license inventory, SAST, secret scan (host-side in ci.sh), memory-leak audit.");
            Console.WriteLine("A successful exit is not a security audit pass.");
            umask(0);
            Directory.CreateDirectory("/tmp/local-nuget-source");
            // Without /feed the restore is against an empty local feed (a tree without a package); with it the restore of the prologue (locked mode, /feed only) is the one whose result is counted.
            if (!hasFeed && (code = RunProcess("/work", "dotnet", "restore", "Linq.Lite.slnx", "--source", "/tmp/local-nuget-source", "-p:NuGetAudit=false", "--no-cache")) != 0) return code;
            foreach (var file in Directory.EnumerateFiles("/work", "project.assets.json", SearchOption.AllDirectories).Where(p => Path.GetFileName(Path.GetDirectoryName(p)) == "obj"))
            {
                var target = Path.Combine(a[2], Path.GetRelativePath("/work", file));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target, true);
            }
            return 0;
        default:
            Console.Error.WriteLine("Unknown stage: " + stage);
            return 2;
    }
}


try
{
    if (args.Length is 2 or 3 && args[0] == "stage") return Stage(args);
    var verdictContainer = false;
    if (args.Length == 2 && args[0] == "verdict")
    {
        verdictContainer = true;
        // Verdict container: results and this tool are mounted read-only; the console text of the first container arrives on stdin.
        static bool Writable(string[] lines, string prefix) => lines.Select(l => l.Split(' ')).Any(f => f.Length >= 6 && (f[4] == prefix || f[4].StartsWith(prefix + "/", StringComparison.Ordinal)) && !f[5].Split(',').Contains("ro"));
        var mountLines = File.ReadAllLines("/proc/self/mountinfo");
        if (Writable(mountLines, "/results")) { Console.Error.WriteLine("runner: writable results mount"); return 1; }
        if (Writable(mountLines, "/tool")) { Console.Error.WriteLine("runner: checker tool is writable"); return 1; }
        try { using var probe = new FileStream("/tool/RunnerTools.cs", FileMode.Append, FileAccess.Write); Console.Error.WriteLine("runner: checker tool is writable"); return 1; }
        catch (Exception) { }
        var console = Path.Combine(Path.GetTempPath(), "console-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(console, Console.In.ReadToEnd());
        args = new[] { args[1], "/results", console };
    }
    if (args.Length == 1 && args[0] == "trx")
    {
        Console.Error.WriteLine("NO-TESTS-EXECUTED or invalid/failing TRX: missing directory");
        return 1;
    }
    if (!((args.Length == 2 && (args[0] == "sdk-version" || args[0] == "trx" || args[0] == "packages")) ||
          (args.Length == 3 && (args[0] == "trx-verified" || args[0] == "packages"))))
    {
        Console.Error.WriteLine("usage: runner-tools <sdk-version|trx|packages> <path>");
        return 2;
    }
    if (args[0] == "sdk-version")
    {
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllBytes(args[1]));
            var version = json.RootElement.GetProperty("sdk").GetProperty("version").GetString();
            if (string.IsNullOrEmpty(version)) throw new FormatException();
            Console.WriteLine(version);
        }
        catch (Exception) { Console.Error.WriteLine("runner: global.json missing, malformed or lacks sdk.version"); return 1; }
    }
    else if (args[0] == "trx" || args[0] == "trx-verified")
    {
        try
        {
            var files = Directory.GetFileSystemEntries(args[1]).Where(p => p.EndsWith(".trx", StringComparison.Ordinal)).ToArray();
            if (files.Length == 0) throw new FormatException("no TRX results");
            BigInteger executed = 0, failed = 0, passed = 0;
            var verified = args[0] == "trx-verified";
            var assemblies = verified ? File.ReadAllLines(Path.Combine(args[1], "assemblies.txt")).ToHashSet(StringComparer.OrdinalIgnoreCase) : new HashSet<string>();
            var assemblyFound = false;
            foreach (var file in files)
            {
                if ((File.GetAttributes(file) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                    throw new FormatException("TRX entry is a directory or symlink");
                using (var depthReader = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
                    while (depthReader.Read())
                        if (depthReader.Depth > 64) throw new FormatException("TRX nesting exceeds 64 levels");
                using var reader = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
                var doc = XDocument.Load(reader);
                var counters = doc.Descendants().Where(e => e.Name.LocalName == "ResultSummary")
                    .SelectMany(e => e.Elements().Where(c => c.Name.LocalName == "Counters")).FirstOrDefault()
                    ?? throw new FormatException("missing counters");
                static BigInteger Count(XElement e, string name)
                {
                    var value = (string?)e.Attribute(name) ?? throw new FormatException("missing " + name);
                    if (value.Length > 4300) throw new FormatException("counter too long");
                    return BigInteger.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture);
                }
                var summary = counters.Parent!;
                var summaryOutcome = (string?)summary.Attribute("outcome");
                if (summaryOutcome == null ? verified : !(summaryOutcome.Equals("Completed", StringComparison.OrdinalIgnoreCase) || summaryOutcome.Equals("Passed", StringComparison.OrdinalIgnoreCase)))
                    throw new FormatException("summary outcome " + (summaryOutcome == null ? "missing" : "'" + Clip(summaryOutcome) + "'"));
                var passedRows = BigInteger.Zero;
                foreach (var row in doc.Descendants().Where(e => e.Name.LocalName == "UnitTestResult"))
                {
                    var rowOutcome = (string?)row.Attribute("outcome");
                    if (rowOutcome == null) { if (verified) throw new FormatException("result without an outcome"); continue; }
                    if (!rowOutcome.Equals("Passed", StringComparison.OrdinalIgnoreCase)) throw new FormatException("result outcome '" + Clip(rowOutcome) + "'");
                    passedRows++;
                }
                var count = Count(counters, "executed"); var failures = Count(counters, "failed");
                var passes = verified ? Count(counters, "passed") : count - failures;
                if (count < 0 || failures < 0 || failures > count) throw new FormatException("invalid counters");
                if (passes < 0 || passes + failures != count) throw new FormatException("invalid passed counter");
                if (verified && passedRows != passes) throw new FormatException($"passed result rows ({passedRows}) differ from the passed counter ({passes})");
                if (verified)
                    foreach (var attribute in doc.Descendants().Where(e => e.Name.LocalName is "UnitTest" or "UnitTestResult" or "TestMethod")
                                 .Attributes().Where(a => a.Name.LocalName is "storage" or "codeBase"))
                        if (assemblies.Contains(Path.GetFileName(attribute.Value.Replace('\\', '/')))) assemblyFound = true;
                foreach (var name in new[] { "error", "timeout", "aborted", "notExecuted" })
                    if (counters.Attribute(name) is not null && Count(counters, name) != 0)
                        throw new FormatException(name + " counter is nonzero");
                checked { executed += count; failed += failures; passed += passes; }
            }
            if (executed == 0 || failed != 0) throw new FormatException($"executed={executed}, failed={failed}");
            if (verified)
            {
                if (!assemblyFound) throw new FormatException("no TRX test assembly exists in built output");
                var console = File.ReadAllText(args[2]);
                var summaries = Regex.Matches(console, @"(?m)^\s*(?:Passed|Failed)!\s*-\s*Failed:\s*(\d+)\s*,\s*Passed:\s*(\d+)\s*,\s*Skipped:\s*(\d+)\s*,\s*Total:\s*(\d+)");
                BigInteger consolePassed = 0, consoleFailed = 0;
                foreach (Match summary in summaries)
                {
                    var f = BigInteger.Parse(summary.Groups[1].Value, CultureInfo.InvariantCulture);
                    var p = BigInteger.Parse(summary.Groups[2].Value, CultureInfo.InvariantCulture);
                    var skipped = BigInteger.Parse(summary.Groups[3].Value, CultureInfo.InvariantCulture);
                    var total = BigInteger.Parse(summary.Groups[4].Value, CultureInfo.InvariantCulture);
                    if (total != f + p + skipped) throw new FormatException("console totals mismatch");
                    consoleFailed += f;
                    consolePassed += p;
                }
                if (summaries.Count == 0) throw new FormatException("missing console test summary");
                if (consolePassed != passed || consoleFailed != failed || consolePassed + consoleFailed != executed)
                    throw new FormatException("console/TRX mismatch");
                if (verdictContainer && TestExpectation.VerdictFails(args[1])) return 1;
            }
            Console.WriteLine($"Executed {executed} tests; failed {failed}.");
        }
        catch (Exception e) { Console.Error.WriteLine($"runner: NO-TESTS-EXECUTED or invalid/failing TRX: {e.Message}"); return 1; }
    }
    else
    {
        var files = Directory.EnumerateFiles(args[1], "project.assets.json", SearchOption.AllDirectories)
            .Where(p => Path.GetFileName(Path.GetDirectoryName(p)) == "obj").ToArray();
        if (files.Length == 0) throw new InvalidOperationException("No assets files found after restore");
        var packages = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            using var json = JsonDocument.Parse(File.ReadAllBytes(file));
            // A restore writes a version 3 assets file with at least one target graph; a bare libraries object is not evidence of a restore.
            if (!json.RootElement.TryGetProperty("version", out var assetsVersion) || assetsVersion.ValueKind != JsonValueKind.Number || assetsVersion.GetInt32() != 3
                || !json.RootElement.TryGetProperty("targets", out var targets) || targets.ValueKind != JsonValueKind.Object || !targets.EnumerateObject().Any())
                throw new InvalidOperationException("Assets file is not a version 3 restore result with a target graph: " + file);
            foreach (var item in json.RootElement.GetProperty("libraries").EnumerateObject())
                if (item.Value.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String && type.GetString() == "package") packages.Add(item.Name);
        }
        Console.WriteLine($"resolved packages: {packages.Count}");
    }
    return 0;
}
catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
#endif

internal static class TestExpectation
{
    internal const string ListFile = "test-assemblies.txt";
    internal const long MaxScanLength = 1 << 20;
    private const string NoFacts = "runner: unit: cannot read the test-project facts of ";

    internal static int WriteList(string treeRoot, string resultsDirectory)
    {
        var (assemblies, errors) = Discover(treeRoot, "Linq.Lite.slnx");
        if (Report(errors)) return 1;
        File.WriteAllLines(Path.Combine(resultsDirectory, ListFile), assemblies);
        Console.WriteLine("TEST-ASSEMBLIES: " + string.Join(", ", assemblies));
        return 0;
    }

    internal static bool VerdictFails(string resultsDirectory) => Report(Unexecuted(resultsDirectory));

    private static bool Report(List<string> lines)
    {
        foreach (var line in lines) Console.Error.WriteLine(line);
        return lines.Count > 0;
    }

    internal static (List<string> Assemblies, List<string> Errors) Discover(string treeRoot, string solutionFile)
    {
        var assemblies = new List<string>();
        var errors = new List<string>();
        List<string> projects;
        try { projects = ProjectPaths(Path.Combine(treeRoot, solutionFile)); }
        catch (Exception) { return ([], ["runner: unit: cannot read " + solutionFile]); }
        foreach (var relative in projects)
        {
            try { AddTestProject(treeRoot, relative, assemblies, errors); }
            catch (Exception) { errors.Add(NoFacts + relative); }
        }
        assemblies.Sort(StringComparer.Ordinal);
        return (assemblies, [.. errors, .. TargetsOutsideProjectFiles(treeRoot)]);
    }

    private static List<string> ProjectPaths(string solution) => Load(solution).Descendants()
        .Where(e => e.Name.LocalName == "Project")
        .Select(e => ((string)e.Attribute("Path")!).Replace('\\', '/')).ToList();

    private static void AddTestProject(string treeRoot, string relative, List<string> assemblies, List<string> errors)
    {
        var path = Path.Combine(treeRoot, relative);
        var project = Load(path);
        if (!DeclaresVsTest(project))
        {
            var assets = Path.Combine(Path.GetDirectoryName(path)!, "obj", "project.assets.json");
            if (!File.Exists(assets)) { errors.Add("runner: unit: no restore result for " + relative); return; }
            if (!ListsTestSdk(assets)) return;
        }
        var name = AssemblyNameOf(project, path);
        if (name.Length == 0) errors.Add("runner: unit: cannot tell the assembly name of test project " + relative);
        else if (assemblies.Contains(name + ".dll", StringComparer.OrdinalIgnoreCase))
            errors.Add($"runner: unit: two test projects build {name}.dll");
        else assemblies.Add(name + ".dll");
    }

    private static bool ListsTestSdk(string assets)
    {
        using var json = JsonDocument.Parse(File.ReadAllBytes(assets));
        return json.RootElement.GetProperty("libraries").EnumerateObject().Any(l =>
            l.Name.StartsWith("Microsoft.NET.Test.Sdk/", StringComparison.OrdinalIgnoreCase)
            && l.Value.GetProperty("type").GetString() == "package");
    }

    private static string AssemblyNameOf(XContainer project, string path)
    {
        var names = project.Descendants()
            .Where(e => e.Name.LocalName == "AssemblyName" && e.Parent?.Name.LocalName == "PropertyGroup").ToList();
        if (names.Count == 0) return Path.GetFileNameWithoutExtension(path);
        return names.Count == 1 && !names[0].Value.Contains("$(", StringComparison.Ordinal)
            && !names[0].AncestorsAndSelf().Any(e => e.Attribute("Condition") != null) ? names[0].Value.Trim() : "";
    }

    private static bool DeclaresVsTest(XContainer xml) =>
        xml.Descendants().Any(e => e.Name.LocalName == "Target" && IsVsTestName((string?)e.Attribute("Name")));

    private static bool IsVsTestName(string? name) =>
        string.Equals(Uri.UnescapeDataString(name ?? ""), "VSTest", StringComparison.OrdinalIgnoreCase);

    private static string Relative(string treeRoot, string path) =>
        Path.GetRelativePath(treeRoot, path).Replace('\\', '/');

    private static List<string> TargetsOutsideProjectFiles(string treeRoot)
    {
        var errors = new List<string>();
        var pending = new Stack<string>([treeRoot]);
        while (pending.TryPop(out var directory))
        {
            try
            {
                foreach (var child in Directory.EnumerateDirectories(directory))
                    if (Path.GetFileName(child) is not ("bin" or "obj") && new DirectoryInfo(child).LinkTarget == null)
                        pending.Push(child);
                errors.AddRange(Directory.EnumerateFiles(directory)
                    .Select(file => TargetOutsideProjectFile(treeRoot, file)).OfType<string>());
            }
            catch (Exception) { errors.Add(NoFacts + Relative(treeRoot, directory)); }
        }
        errors.Sort(StringComparer.Ordinal);
        return errors;
    }

    private static string? TargetOutsideProjectFile(string treeRoot, string file)
    {
        if (file.EndsWith(".csproj", StringComparison.Ordinal)) return null;
        var relative = Relative(treeRoot, file);
        try
        {
            var bytes = ReadScannable(file);
            if (bytes == null) return IsMsBuildFile(file) ? NoFacts + relative : null;
            var xml = ReadLikeMsBuild(bytes);
            if (xml.Root!.Name.LocalName != "Project" || !DeclaresVsTest(xml)) return null;
            return $"runner: unit: {relative} declares a VSTest target outside a project file: " +
                "declare it in the test project's file";
        }
        catch (XmlException) when (!IsMsBuildFile(file)) { return null; }
        catch (Exception) { return NoFacts + relative; }
    }

    private static byte[]? ReadScannable(string file)
    {
        using var stream = OpenWithoutBlocking(file);
        if (!stream.CanSeek) return null;
        var bytes = ReadAtMost(stream, MaxScanLength);
        return bytes.Length is > 0 and <= (int)MaxScanLength ? bytes : null;
    }

    [DllImport("libc", EntryPoint = "open", SetLastError = true)]
    private static extern int PosixOpen(string path, int flags);

    private static int NonBlockingFlag() => OperatingSystem.IsLinux() ? 0x800
        : OperatingSystem.IsMacOS() || OperatingSystem.IsFreeBSD() ? 0x4
        : throw new PlatformNotSupportedException("no O_NONBLOCK value is known for this platform");

    private static FileStream OpenWithoutBlocking(string path)
    {
        var descriptor = PosixOpen(path, NonBlockingFlag());
        if (descriptor < 0) throw new IOException($"cannot open {path}: error {Marshal.GetLastPInvokeError()}");
        var handle = new SafeFileHandle(descriptor, ownsHandle: true);
        try { return new FileStream(handle, FileAccess.Read, 1); }
        catch (Exception) { handle.Dispose(); throw; }
    }

    internal static byte[] ReadAtMost(Stream stream, long limit)
    {
        using var memory = new MemoryStream();
        var chunk = new byte[8192];
        while (memory.Length <= limit)
        {
            var read = stream.Read(chunk, 0, (int)Math.Min(chunk.Length, limit + 1 - memory.Length));
            if (read == 0) break;
            memory.Write(chunk, 0, read);
        }
        return memory.ToArray();
    }

    private static bool IsMsBuildFile(string file) =>
        file.EndsWith(".props", StringComparison.Ordinal) || file.EndsWith(".targets", StringComparison.Ordinal);

    internal static List<string> Unexecuted(string resultsDirectory)
    {
        var list = Path.Combine(resultsDirectory, ListFile);
        var expected = File.Exists(list)
            ? File.ReadAllLines(list).Where(l => !string.IsNullOrWhiteSpace(l)).ToList() : [];
        if (expected.Count == 0) return ["runner: unit: test assembly list is missing or empty"];
        var failures = new List<string>();
        var credited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.GetFileSystemEntries(resultsDirectory)
            .Where(p => p.EndsWith(".trx", StringComparison.Ordinal)).OrderBy(p => p, StringComparer.Ordinal))
        {
            var document = Load(file);
            if (Executed(document) <= 0) continue;
            var named = NamedAssemblies(document);
            var listed = expected.Where(named.Contains).ToList();
            if (listed.Count > 1) failures.Add(Shared(file, listed));
            else if (named.Count == 1) credited.UnionWith(listed);
        }
        failures.AddRange(expected.Where(n => !credited.Contains(n))
            .Select(n => $"runner: unit: test assembly {n} has no executed test result"));
        return failures;
    }

    private static BigInteger Executed(XContainer trx)
    {
        var counters = trx.Descendants().Where(e => e.Name.LocalName == "ResultSummary")
            .SelectMany(e => e.Elements().Where(c => c.Name.LocalName == "Counters")).First();
        return BigInteger.Parse((string)counters.Attribute("executed")!, NumberStyles.Integer,
            CultureInfo.InvariantCulture);
    }

    private static HashSet<string> NamedAssemblies(XContainer trx) => trx.Descendants()
        .Where(e => e.Name.LocalName is "UnitTest" or "UnitTestResult" or "TestMethod")
        .Attributes().Where(a => a.Name.LocalName is "storage" or "codeBase")
        .Select(a => Path.GetFileName(a.Value.Replace('\\', '/'))).ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static string Shared(string file, List<string> listed) =>
        $"runner: unit: {Path.GetFileName(file)} names more than one test assembly ({string.Join(", ", listed)}): " +
        "its results cannot be attributed";

    private static XDocument Load(string path)
    {
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        using var reader = XmlReader.Create(path, settings);
        return XDocument.Load(reader);
    }

    private static XDocument ReadLikeMsBuild(byte[] bytes)
    {
        using var text = new StreamReader(new MemoryStream(bytes), new UTF8Encoding(false),
            detectEncodingFromByteOrderMarks: true);
        using var reader = new XmlTextReader(text) { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
        return XDocument.Load(reader);
    }
}
