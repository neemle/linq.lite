using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace LinqRunner;

// The self-check (Architecture Decision v5 R4.7): a C# port of the 40-assertion shell self-check of 72efb3c, no shell, no test-framework package.
// self-check-core needs no engine: argument validation, stale-binary, pull and invocation policy through a docker stand-in on PATH, static scans,
// the tripwire with positive controls. self-check adds the engine-dependent assertions (stage verdicts, fixtures, mutants, isolation probes).
internal static partial class SelfCheck
{
    private sealed class Failure(string message) : Exception(message);

    private const string PinnedDigest = "c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71";
    private const string PinnedSdk = "10.0.100";

    private static int assertions, skipped;
    private static string root = string.Empty, tmp = string.Empty;
    private static readonly string[] Owed =
    [
        "non-root results exchange emulation on a Docker volume (shell assertion 'results exchange works for a non-root invoker'): needs a volume-subpath mount shim in the stand-in; owed, first hosted Linux run (LINQ-25) is its real test",
        "'tools copy failure stops stage' and 'tool compiler failure lacks runner marker': obsolete by design (the tool is delivered embedded and read-only; there is no copy step); the compiler-error visibility case is ported",
        "'unit zero tests' baseline case: obsolete (the library now has a test project); zero-test rejection is covered by the forged and zero fixtures",
    ];

    private static void Pass(string text) { assertions++; Console.WriteLine("PASS: " + text); }
    private static void Skip(string text) { skipped++; Console.WriteLine("SKIP: " + text); }
    private static void Require(bool condition, string message) { if (!condition) throw new Failure(message); }

    [DllImport("libc")] private static extern int kill(int pid, int signal);

    internal enum Slice { Core, Verdict, Full }

    internal static int Run(string rootPath, Slice slice)
    {
        root = rootPath;
        tmp = Path.Combine(Cli.TempBase(), "linq12-selfcheck." + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tmp);
        var full = slice == Slice.Full;
        var before = full ? Snapshot() : string.Empty;
        try
        {
            if (slice != Slice.Verdict) Core_();
            if (slice == Slice.Verdict) EngineVerdict();
            if (full)
            {
                Engine();
                RestoreEngine();
                Require(Snapshot() == before, "host tree changed");
                Pass("host tree unchanged");
            }
            foreach (var item in Owed) Console.WriteLine("OWED: " + item);
            Console.WriteLine($"SELF-CHECK: exit 0, {assertions} assertions, {skipped} skipped, {Owed.Length} owed ({(full ? "full" : slice == Slice.Verdict ? "verdict slice, engine" : "core slice, no engine")})");
            return 0;
        }
        catch (Failure failure) { Console.Error.WriteLine("FAIL: " + failure.Message); return 1; }
        finally { try { Directory.Delete(tmp, true); } catch (Exception) { } }
    }

    // ---- helpers -------------------------------------------------------------------------------------------------------------------------

    private static (int Code, string Output) Exec(string file, IEnumerable<string> argv, string? cwd = null, IDictionary<string, string>? env = null, string? stdin = null)
    {
        var start = new ProcessStartInfo(file) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = stdin != null };
        if (cwd != null) start.WorkingDirectory = cwd;
        foreach (var arg in argv) start.ArgumentList.Add(arg);
        if (env != null) foreach (var pair in env) start.Environment[pair.Key] = pair.Value;
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        if (stdin != null) { process.StandardInput.Write(stdin); process.StandardInput.Close(); }
        process.WaitForExit();
        return (process.ExitCode, stdout.Result + stderr.Result);
    }

    private static string RealDocker => DockerClient.Find() ?? throw new Failure("docker client not found on PATH");

    private static string Snapshot()
    {
        var (_, status) = Exec("git", ["status", "--porcelain", "--ignored"], root);
        var hashes = new StringBuilder(status);
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Where(f => !f.Contains("/.git/") && !f.Contains("/artifacts/")).OrderBy(f => f, StringComparer.Ordinal))
            hashes.Append(file).Append(' ').Append(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(file)))).Append('\n');
        return hashes.ToString();
    }

    // A copy of the working tree as the runner copies it (tracked plus non-ignored untracked files) with its own copy of the binary, so a
    // mutant never touches the checkout and the binary's root resolution finds the copy.
    // The project that uses the first package (tests/ComposerRestore, LINQ-16) is left out of the copies the stub arms run through the real runner: its lock file would make every one of those runs fetch the package from the
    // network. RestoreChecks and RestoreEngine (SelfCheck.Restore.cs) ask for it with withRestoreProject.
    private const string RestoreProject = "tests/ComposerRestore/";

    // Every directory of the checkout that holds a lock file, as a relative prefix with '/': the projects that use a package (LINQ-16 and the emit layer of LINQ-100). The copies of the stub arms leave all of them out, with their entries of the solution.
    private static List<string> LockDirectories(IEnumerable<string> tracked) =>
        tracked.Where(f => f.EndsWith("/packages.lock.json", StringComparison.Ordinal)).Select(f => f[..(f.Length - "packages.lock.json".Length)]).Distinct(StringComparer.Ordinal).ToList();

    // The copies of the stub arms leave out every project that needs the package feed: one with a lock file, and one that reaches such a project by a project reference or by the build props and targets (which reference the rewrite host, since
    // LINQ-100 PR 1d-3 a project with a lock file because it reaches the Composer package through the emitter). The arms that need the host itself use a full copy (MakeTree with full).
    private static string WithoutLockProjects(string solution, List<string> lockDirectories) =>
        System.Text.RegularExpressions.Regex.Replace(solution, "<Project Path=\"([^\"]+)\" />", match => NeedsFeed(match.Groups[1].Value, lockDirectories, []) ? string.Empty : match.Value);

    private static bool NeedsFeed(string project, List<string> lockDirectories, HashSet<string> seen)
    {
        if (lockDirectories.Any(d => project.StartsWith(d, StringComparison.Ordinal))) return true;
        if (!seen.Add(project) || !File.Exists(Path.Combine(root, project))) return false;
        var text = File.ReadAllText(Path.Combine(root, project));
        if (text.Contains("Linq.Lite.props", StringComparison.Ordinal) || text.Contains("Linq.Lite.targets", StringComparison.Ordinal))
            if (lockDirectories.Any(d => d == "src/Linq.Lite.Build/")) return true;
        foreach (System.Text.RegularExpressions.Match reference in System.Text.RegularExpressions.Regex.Matches(text, "<ProjectReference Include=\"([^\"]+)\""))
        {
            var target = Path.GetRelativePath(root, Path.GetFullPath(Path.Combine(root, Path.GetDirectoryName(project) ?? "", reference.Groups[1].Value.Replace('\\', '/')))).Replace('\\', '/');
            if (NeedsFeed(target, lockDirectories, seen)) return true;
        }
        return false;
    }

    private static string MakeTree(string name, bool withRestoreProject = false, bool full = false)
    {
        var tree = Path.Combine(tmp, name);
        var (code, list) = Exec("git", ["ls-files", "-co", "--exclude-standard", "-z"], root);
        Require(code == 0, "git ls-files failed");
        var trackedFiles = list.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        var lockDirectories = LockDirectories(trackedFiles);
        foreach (var relative in trackedFiles)
        {
            // The restore arms (withRestoreProject) keep the one project they were written for: a second lock file with the same package is a different tree (a tampered hash in one of them is the runner's own conflict refusal, not NuGet's NU1403).
            if (!full && lockDirectories.Any(d => (!withRestoreProject || d != RestoreProject) && relative.StartsWith(d, StringComparison.Ordinal))) continue;
            var source = Path.Combine(root, relative);
            if (!File.Exists(source)) continue;
            var target = Path.Combine(tree, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(source, target, true);
        }
        // A project that stays in the copy may link a source file out of a project that does not (src/Roslyn compiles FrameworkLinq.cs of the rewrite host): the file goes with it, so the project builds as it does in the checkout.
        if (!full)
            foreach (var project in trackedFiles.Where(f => f.EndsWith(".csproj", StringComparison.Ordinal) && !lockDirectories.Any(d => f.StartsWith(d, StringComparison.Ordinal)) && File.Exists(Path.Combine(root, f))))
                foreach (System.Text.RegularExpressions.Match link in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Path.Combine(root, project)), "<Compile Include=\"([^\"$]+)\""))
                {
                    var linked = Path.GetRelativePath(root, Path.GetFullPath(Path.Combine(root, Path.GetDirectoryName(project) ?? "", link.Groups[1].Value.Replace('\\', '/')))).Replace('\\', '/');
                    var target = Path.Combine(tree, linked);
                    if (File.Exists(Path.Combine(root, linked)) && !File.Exists(target) && lockDirectories.Any(d => linked.StartsWith(d, StringComparison.Ordinal)))
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                        File.Copy(Path.Combine(root, linked), target, true);
                    }
                }
        if (!withRestoreProject && !full)
        {
            var solution = Path.Combine(tree, "Linq.Lite.slnx");
            var entry = $"<Project Path=\"{RestoreProject}ComposerRestore.csproj\" />";
            var text = File.ReadAllText(solution);
            Require(text.Contains(entry, StringComparison.Ordinal), "Linq.Lite.slnx does not list the restore project");
            File.WriteAllText(solution, WithoutLockProjects(text, lockDirectories));
        }
        var binary = Path.Combine(tree, "artifacts", "runner", "linq-runner");
        Directory.CreateDirectory(Path.GetDirectoryName(binary)!);
        File.Copy(Environment.ProcessPath!, binary, true);
        File.SetUnixFileMode(binary, (UnixFileMode)0b111_101_101);
        return tree;
    }

    private static string MakeStub(string name, params string[] scenario)
    {
        var directory = Path.Combine(tmp, name);
        Directory.CreateDirectory(directory);
        foreach (var tool in new[] { "docker", "dotnet", "python", "python3", "pip" })
            if (tool == "docker" || name.StartsWith("shims", StringComparison.Ordinal))
            {
                var path = Path.Combine(directory, tool);
                File.Copy(Environment.ProcessPath!, path, true);
                File.SetUnixFileMode(path, (UnixFileMode)0b111_101_101);
            }
        File.WriteAllLines(Path.Combine(directory, "scenario"), scenario.Append("real=" + RealDocker));
        return directory;
    }

    private static List<List<string>> Calls(string stub) =>
        File.Exists(Path.Combine(stub, "calls.log")) ? Core.DecodeCalls(File.ReadAllBytes(Path.Combine(stub, "calls.log"))) : [];

    private static (int Code, string Output) RunRunner(string tree, string[] args, string? stub = null, IDictionary<string, string>? env = null, string? cwd = null)
    {
        var merged = new Dictionary<string, string>(env ?? new Dictionary<string, string>());
        if (stub != null) merged["PATH"] = stub + ":" + Environment.GetEnvironmentVariable("PATH");
        return Exec(Path.Combine(tree, "artifacts", "runner", "linq-runner"), args, cwd ?? tree, merged);
    }

    // ---- assertions that need no engine --------------------------------------------------------------------------------------------------

    private static void Core_()
    {
        var tree = MakeTree("core-tree");
        var stub = MakeStub("stub-args", "info=99");
        foreach (var arg in new[] { "unknown", "", "integration; x", "../x", "Integration", "--help", "curl", "ui" })
        {
            var (code, output) = RunRunner(tree, [arg], stub);
            Require(code != 0 && output.Contains("Usage:"), $"argument [{arg}] accepted or without usage");
        }
        Require(RunRunner(tree, [], stub).Output.Contains("Usage:"), "missing argument accepted");
        Require(RunRunner(tree, ["lint", "unit"], stub).Output.Contains("Usage:"), "extra argument accepted");
        Require(Calls(stub).Count == 0, "invalid arguments called Docker");
        Pass("argument validation precedes Docker (closed vocabulary, exactly one argument)");

        var unavailable = RunRunner(tree, ["lint"], null, new Dictionary<string, string> { ["DOCKER_HOST"] = "unix:///nonexistent" });
        Require(unavailable.Code != 0 && unavailable.Output.Contains("runner: Docker daemon unavailable"), "unavailable daemon accepted or without runner marker");
        Pass("unavailable daemon");

        foreach (var code in new[] { 125, 126, 127 })
        {
            var notStarted = MakeStub($"stub-fail-{code}", $"run={code}");
            var (actual, output) = RunRunner(tree, ["production"], notStarted);
            Require(actual == code && output.Split('\n').Contains($"runner: docker run failed (exit {code})"), $"Docker run failure {code} marker");
            var started = MakeStub($"stub-started-{code}", $"run={code}", "started=1");
            (actual, output) = RunRunner(tree, ["production"], started);
            Require(actual == code && !output.Contains("runner: docker run failed"), $"stage exit {code} propagation or misreport");
        }
        Pass("Docker run failures and stage exit codes");

        var absent = MakeStub("stub-absent", "absent=1", "run=0");
        var absentOutput = RunRunner(tree, ["production"], absent);
        var absentCalls = Calls(absent);
        Require(absentOutput.Code == 0 && absentCalls.Count(c => c[0] == "pull") == 1 && absentCalls.Any(c => c.SequenceEqual(["pull", "-q", Pin.ImageRef])) && absentCalls.Any(c => c[0] == "run"), "absent image was not pulled once before run");
        var failedPull = MakeStub("stub-pull-fail", "absent=1", "pull=1", "run=0");
        var failedOutput = RunRunner(tree, ["production"], failedPull);
        Require(failedOutput.Code != 0 && failedOutput.Output.Contains("runner: image pull failed") && !Calls(failedPull).Any(c => c[0] == "run"), "pull failure still ran a container");
        var present = MakeStub("stub-present", "run=0");
        RunRunner(tree, ["production"], present);
        Require(!Calls(present).Any(c => c[0] == "pull"), "present image was pulled");
        Pass("image pull policy: only the pinned digest, only when absent, failure stops the run");

        var policy = MakeStub("stub-policy", "run=0");
        var policyOutput = RunRunner(tree, ["security"], policy);
        var runs = Calls(policy).Where(c => c[0] == "run").ToList();
        Require(policyOutput.Code == 0 && runs.Count == 2, $"security uses two containers (got {runs.Count})");
        foreach (var run in runs)
        {
            var line = string.Join(' ', run);
            Require(line.Contains("--network none --pull never --cap-drop ALL --security-opt no-new-privileges") && run.Contains(Pin.ImageRef), "run line misses a constant flag or the pinned reference");
            for (var i = 0; i < run.Count - 1; i++)
                if (run[i] == "-e") Require(Regex.IsMatch(run[i + 1], "^DOTNET_[A-Z_]+=."), "environment allowlist");
        }
        Require(runs[1].Contains("-i") && string.Join(' ', runs[1]).Contains("dst=/results,readonly") && string.Join(' ', runs[1]).Contains("dst=/tool,readonly") && !string.Join(' ', runs[1]).Contains("dst=/source"), "checker mount isolation");
        Require(string.Join(' ', runs[0]).Contains("dst=/source,readonly") && string.Join(' ', runs[0]).Contains("dst=/tool,readonly"), "stage container mounts");
        Require(!Calls(policy).Any(c => c[0] is "build" or "buildx" or "commit" or "load" or "import" or "tag"), "forbidden docker verb");
        Require(policyOutput.Output.Split('\n').Count(l => l.StartsWith("IMAGE: ref=", StringComparison.Ordinal)) == 1, "IMAGE line count");
        Pass("docker invocation policy through the PATH stand-in (flags, pin, env allowlist, second container isolation)");

        var args = new[] { "run", "--x y", "line\nbreak", "-leading", "" };
        Require(Core.DecodeCalls(Encoding.UTF8.GetBytes(Core.EncodeCall(args) + Core.EncodeCall(["info"])))[0].SequenceEqual(args), "stub record lossy");
        Pass("stand-in call records are length-safe (spaces, newlines, leading dashes, empty arguments)");

        var shims = MakeStub("shims", "run=0");
        RunRunner(tree, ["production"], shims);
        Require(!File.Exists(Path.Combine(shims, "host-tool-called")), "host tool was invoked");
        Exec(Path.Combine(shims, "python3"), ["-c", "x"]);
        Require(File.Exists(Path.Combine(shims, "host-tool-called")), "host-tool detector positive control");
        Pass("no host SDK or interpreter invocation (with positive control)");

        var stale = MakeTree("stale-tree");
        File.AppendAllText(Path.Combine(stale, "docker", "test", "runner", "Pin.cs"), "// one byte of drift\n");
        var staleStub = MakeStub("stub-stale", "run=0");
        var staleResult = RunRunner(stale, ["production"], staleStub);
        Require(staleResult.Code != 0 && staleResult.Output.Contains("runner: runner binary is stale; rebuild with the bootstrap in docker/test/README.md") && Calls(staleStub).Count == 0, "stale binary accepted");
        File.Copy(Path.Combine(root, "docker", "test", "runner", "Pin.cs"), Path.Combine(stale, "docker", "test", "runner", "Pin.cs"), true);
        File.WriteAllText(Path.Combine(stale, "docker", "test", "runner", "Extra.cs"), "// a file the binary does not embed\n");
        Require(RunRunner(stale, ["production"], staleStub).Output.Contains("stale"), "extra source file not detected");
        Pass("stale-binary check fails closed before any container starts (changed file, extra file)");

        AotChecks();
        SignalChecks();
        StaticScans();
        TripwireChecks();
        WorkflowChecks();
        RestoreChecks();
        InstrChecks();
    }

    // A synthetic little-endian ELF64 file: the headers, optionally a PT_INTERP, a PT_DYNAMIC with the given number of DT_NEEDED entries, and a DT_NULL.
    private static byte[] FakeElf(bool interpreter, int needed)
    {
        var headers = 1 + (interpreter ? 1 : 0);
        var dynamicAt = 64 + 56 * headers;
        var image = new byte[dynamicAt + 16 * (needed + 1)];
        new byte[] { 0x7f, (byte)'E', (byte)'L', (byte)'F', 2, 1, 1 }.CopyTo(image, 0);
        BitConverter.TryWriteBytes(image.AsSpan(16), (ushort)3); BitConverter.TryWriteBytes(image.AsSpan(18), (ushort)0x3e);
        BitConverter.TryWriteBytes(image.AsSpan(0x20), 64UL); BitConverter.TryWriteBytes(image.AsSpan(0x36), (ushort)56); BitConverter.TryWriteBytes(image.AsSpan(0x38), (ushort)headers);
        var at = 64;
        if (interpreter) { BitConverter.TryWriteBytes(image.AsSpan(at), 3U); at += 56; }
        BitConverter.TryWriteBytes(image.AsSpan(at), 2U); BitConverter.TryWriteBytes(image.AsSpan(at + 8), (ulong)dynamicAt); BitConverter.TryWriteBytes(image.AsSpan(at + 32), (ulong)(16 * (needed + 1)));
        for (var i = 0; i < needed; i++) BitConverter.TryWriteBytes(image.AsSpan(dynamicAt + 16 * i), 1L);
        return image;
    }

    private static string BenchLines(string perf, params (string Name, double Bytes, string Check)[] rows) =>
        "BENCH-ENV|arch=X64|cpus=2|windows=9|targetMs=75.000|perf=" + perf + "\n" + string.Concat(rows.Select(r => $"BENCH|{r.Name}|family|1000|10.000|12.000|{r.Bytes.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}|75.000|-|-|{r.Check}\n"));

    // LINQ-97: the pure parts of aot-demo and bench with planted inputs, and the two commands against a docker stand-in whose build step lies.
    private static void AotChecks()
    {
        Require(Elf.Check(FakeElf(false, 0)).Static, "a static ELF file was rejected");
        Require(!Elf.Check(FakeElf(true, 0)).Static, "an ELF file with a program interpreter was accepted");
        Require(!Elf.Check(FakeElf(false, 2)).Static, "an ELF file with shared library dependencies was accepted");
        Require(!Elf.Check("#!/bin/sh\n"u8.ToArray()).Static && !Elf.Check(FakeElf(false, 0)[..40]).Static, "a non-ELF or truncated file was accepted");
        Pass("ELF check: a static file passes; a program interpreter, a DT_NEEDED entry, a script and a truncated file are refused (planted files)");

        var libText = BenchLines("unavailable(instructions errno 13, cycles errno 13)", ("a", 0, "5"), ("b", 120.5, "7"));
        var plainText = BenchLines("unavailable(instructions errno 13, cycles errno 13)", ("a", 24, "5"), ("b", 120.5, "7"));
        var library = Bench.Parse(libText, out _); var plain = Bench.Parse(plainText, out _);
        Require(library != null && plain != null && library.Rows.Count == 2 && library.Environment["perf"].StartsWith("unavailable"), "BENCH lines were not parsed");
        Require(Bench.Gate(library!, plain!).Count == 0, "the allocation gate failed on a library build that allocates less or equal");
        Require(Bench.Gate(Bench.Parse(BenchLines("x", ("a", 24.5, "5"), ("b", 120.5, "7")), out _)!, plain!).Count == 1, "the allocation gate accepted a library build that allocates more");
        Require(Bench.Gate(Bench.Parse(BenchLines("x", ("a", 0, "6"), ("b", 120.5, "7")), out _)!, plain!).Count == 1, "the gate accepted a different result");
        Require(Bench.Parse("BENCH|a|b", out var parseError) == null && parseError.Length != 0 && Bench.Parse("nothing", out _) == null, "malformed benchmark output was accepted");
        var noCounts = new Bench.Counts("unavailable: planted", new Dictionary<string, double>(), new Dictionary<string, double>());
        var noStatic = new Bench.StaticCounts("unavailable: planted", 0, 0, 0, 0, []);
        var report = Bench.Report(library!, plain!, noCounts, noStatic, new Dictionary<string, string> { ["commit"] = "abc" }, ["planted failure"]);
        Require(report.Contains("Gate (exact allocation, library <= plain, equal results): FAIL") && report.Contains("unavailable: planted") && report.Contains("errno 13") && report.Contains("dynamic") && report.Contains("Static count"), "the report hides a failed gate or an unavailable measurement: " + report);
        Require(Bench.Report(library!, plain!, noCounts, noStatic, new Dictionary<string, string>(), []).Contains(": PASS"), "the report of a passing gate does not say PASS");
        Pass("benchmark: parsing, the allocation gate (failing on more bytes or a different result) and a report that states unavailable counters and labels dynamic against static");

        // The build report decides which rows are compiled and which stay on the BCL; a compiled row that runs more instructions than plain LINQ fails the deterministic gate.
        var demoSource = "x\n            new(\"a\", \"f\", () => 1),\n            new(\"b\", \"f\", () => 2),\n            new(\"c\", \"f\", () => 3),\n";
        var reportJson = "{\"queries\":[{\"location\":\"Program.cs:2\",\"status\":\"Compiled\",\"reason\":\"fused\"},{\"location\":\"/src/samples/LinqLiteDemo/Program.cs:3\",\"status\":\"Fallback\",\"reason\":\"designed\"},{\"location\":\"/src/Other.cs:4\",\"status\":\"Compiled\",\"reason\":\"x\"}]}";
        var statuses = Bench.Statuses(demoSource, reportJson);
        Require(statuses["a"].Status == "Compiled" && statuses["b"].Status == "Fallback" && statuses["b"].Reason == "designed" && statuses["c"].Status == "not reported", "the build report was attributed to the wrong workloads");
        var ir = new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 1060, ["b"] = 5000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 });
        var irFailures = Bench.InstructionGate(library!, ir, statuses);
        Require(irFailures.Count == 1 && irFailures[0].StartsWith("a:", StringComparison.Ordinal), "the instruction gate must fail a compiled row above the tolerance and ignore a row kept on the BCL");
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 1040 }, new Dictionary<string, double> { ["a"] = 1000 }), statuses).Count == 0, "the instruction gate failed within the tolerance");
        // The instruction gate fails closed: a compiled row without a count, with a plain count of zero, or without a status is a failure, not a pass.
        var okStatuses = new Dictionary<string, Bench.SiteStatus> { ["a"] = new("Compiled", "fused"), ["b"] = new("Compiled", "fused") };
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 }), okStatuses).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "a compiled row without a library instruction count passed the gate");
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 900, ["b"] = 1000 }, new Dictionary<string, double> { ["b"] = 1000 }), okStatuses).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "a compiled row without a plain instruction count passed the gate");
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 900, ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 0, ["b"] = 1000 }), okStatuses).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "a plain instruction count of zero passed the gate");
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = double.NaN, ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 }), okStatuses).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "a non-finite instruction count passed the gate");
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 900, ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 }), new Dictionary<string, Bench.SiteStatus> { ["a"] = new("Compiled", "fused") }).Any(f => f.StartsWith("b:", StringComparison.Ordinal)), "a row without a build status passed the gate");
        Require(Bench.InstructionGate(library!, new Bench.Counts("incomplete", new Dictionary<string, double> { ["b"] = 1000 }, new Dictionary<string, double> { ["b"] = 1000 }, ["a: callgrind failed on /measure/lib with 2 iterations (exit 1): planted"]), okStatuses).Any(f => f.StartsWith("a: callgrind failed", StringComparison.Ordinal)), "a failed callgrind run of one workload was dropped instead of failing the gate");
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 1049, ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 }), okStatuses).Count == 0 && Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 1060, ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 }), okStatuses).Count == 1, "the 5% tolerance is not exact on both sides");
        // Evidence as a whole: each way a piece goes missing fails, and the complete set passes.
        var goodCounts = new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 900, ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 });
        var designed = new Bench.StatusMap { ["a"] = new("Compiled", "fused"), ["b"] = new("Fallback", "designed", true) };
        Require(Bench.StatusGate(library!, designed).Count == 0 && Bench.Evidence(library!, designed, null, true, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 900 }, new Dictionary<string, double> { ["a"] = 1000 })).Count == 0, "complete evidence was refused");
        Require(Bench.Evidence(library!, designed, null, false, null).Any(f => f.Contains("measurement image")), "an instrumented image that did not build passed (the counts are required evidence)");
        Require(Bench.Evidence(library!, null, "the report image did not build", true, goodCounts).Count >= 2, "a missing build report passed");
        Require(Bench.StatusGate(library!, new Bench.StatusMap { ["a"] = new("Compiled", "fused"), ["b"] = new("Fallback", "x") }).Any(f => f.StartsWith("b:", StringComparison.Ordinal) && f.Contains("by design")), "a fallback whose declaration does not mark it passed");
        Require(Bench.StatusGate(library!, new Bench.StatusMap { ["a"] = new("Compiled", "fused"), ["b"] = new("Compiled", "x", true) }).Count == 0, "a workload that is marked but compiles was refused (the marker allows a fallback, it does not require one)");
        Require(Bench.StatusGate(library!, new Bench.StatusMap { ["a"] = new("not reported", "no site"), ["b"] = new("Fallback", "x", true) }).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "an expected-compiled row that is not reported passed");
        Require(Bench.StatusGate(library!, new Bench.StatusMap { ["a"] = new("ambiguous", "2 sites"), ["b"] = new("Fallback", "x", true) }).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "an ambiguous attribution passed");
        Require(Bench.StatusGate(library!, new Bench.StatusMap { ["b"] = new("Fallback", "x", true) }).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "a measured workload with no marker line in the source passed");
        Require(Bench.StatusGate(library!, null).Count == 1, "a missing build report passed the status gate");
        Require(Bench.StatusGate(library!, new Bench.StatusMap { ["a"] = new("Compiled", "fused"), ["b"] = new("Fallback", "x", true), ["c"] = new("Compiled", "fused") }).Any(f => f.StartsWith("c:", StringComparison.Ordinal) && f.Contains("not measured")), "a workload declared in the demo source that neither build measured passed");
        var marked = Bench.Statuses("x\n  new(\"a\", \"f\", () => 1), // kept on the BCL by design\n  new(\"b\", \"f\", () => 2),\n", "{\"queries\":[{\"location\":\"/src/Program.cs:2\",\"status\":\"Fallback\",\"reason\":\"r\"},{\"location\":\"/src/Program.cs:3\",\"status\":\"Fallback\",\"reason\":\"s\"}]}");
        Require(marked["a"].Intentional && !marked["b"].Intentional && Bench.StatusGate(library!, marked).Any(f => f.StartsWith("b:", StringComparison.Ordinal)) && !Bench.StatusGate(library!, marked).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "the marker of a workload declaration was not read, or it does not allow exactly the marked fallback");
        var twoSites = Bench.Statuses("x\n  new(\"a\", \"f\", () => 1),\n  new(\"b\", \"f\", () => 2),\n", "{\"queries\":[{\"location\":\"/src/Program.cs:2\",\"status\":\"Compiled\",\"reason\":\"r\"},{\"location\":\"/src/Program.cs:2\",\"status\":\"Fallback\",\"reason\":\"r\"},{\"location\":\"/src/Program.cs:3\",\"status\":\"Fallback\",\"reason\":\"s\"}]}");
        Require(twoSites["a"].Status == "ambiguous" && twoSites["b"].Status == "Fallback", "a line with two sites was not reported as ambiguous");
        // A hand-written consumer shape has no query on its line and needs no instruction comparison; a query on its line is an ambiguity.
        var shapes = Bench.Statuses("x\n  new(\"a\", \"f\", () => 1), // hand-written consumer shape\n  new(\"b\", \"f\", () => 2), // hand-written consumer shape\n  new(\"c\", \"f\", () => 3),\n", "{\"queries\":[{\"location\":\"/src/Program.cs:3\",\"status\":\"Compiled\",\"reason\":\"r\"},{\"location\":\"/src/Program.cs:4\",\"status\":\"Compiled\",\"reason\":\"s\"}]}");
        Require(shapes["a"].Status == "Hand-written" && shapes["b"].Status == "ambiguous" && shapes["c"].Status == "Compiled", "the marker of a hand-written consumer shape was not read, or a query on its line was not refused");
        var written = new Bench.StatusMap { ["a"] = new("Hand-written", "x", true), ["b"] = new("Hand-written", "x", true) };
        Require(Bench.StatusGate(library!, written).Count == 0 && Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double>(), new Dictionary<string, double>()), written).Count == 0, "a hand-written consumer shape was refused by the status gate or the instruction gate");
        // A compiled row that tracks a hand-written shape is held to that row's instruction count; a missing count is a
        // failure.
        var followed = Bench.Statuses(
            "x\n  new(\"a\", \"f\", () => 1), // tracks b\n"
                + "  new(\"b\", \"f\", () => 2), // hand-written consumer shape\n",
            "{\"queries\":[{\"location\":\"/src/Program.cs:2\",\"status\":\"Compiled\",\"reason\":\"r\"}]}");
        Require(followed["a"].Tracks == "b" && followed["b"].Status == "Hand-written",
            "the tracking marker of a compiled workload was not read");
        var plainCounts = new Dictionary<string, double> { ["a"] = 2000, ["b"] = 1000 };
        List<string> Held(double compiled) => Bench.InstructionGate(library!, new Bench.Counts("measured",
            new Dictionary<string, double> { ["a"] = compiled, ["b"] = 1000 }, plainCounts), followed);
        Require(Held(1040).Count == 0, "a tracking row within the tolerance of its hand-written shape failed");
        Require(Held(1060).Any(f => f.StartsWith("a:", StringComparison.Ordinal)
                && f.Contains("the hand-written shape it tracks")),
            "a tracking row above the tolerance of its hand-written shape passed");
        var untracked = new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 1000 },
            new Dictionary<string, double> { ["a"] = 2000 });
        Require(Bench.InstructionGate(library!, untracked, followed)
                .Any(f => f.StartsWith("a: tracks b", StringComparison.Ordinal)),
            "a tracking row whose hand-written shape has no instruction count passed");
        // The tracked row is a hand-written shape: a compiled row, the tracking row itself or a name that no workload
        // has is refused, whatever the counts say.
        var measured = new Bench.Counts("measured",
            new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000, ["c"] = 1000 },
            new Dictionary<string, double> { ["a"] = 2000, ["b"] = 2000, ["c"] = 2000 });
        foreach (var target in new[] { "c", "a", "nothing" })
        {
            var aimed = new Bench.StatusMap
            {
                ["a"] = new("Compiled", "r", false, target),
                ["b"] = new("Hand-written", "x", true),
                ["c"] = new("Compiled", "r"),
            };
            var refusal = $"a: tracks {target}, which is no hand-written consumer shape";
            Require(Bench.InstructionGate(library!, measured, aimed)
                    .Any(f => f.StartsWith(refusal, StringComparison.Ordinal)), $"a row that tracks {target} passed");
        }
        // The change since the previous report: parsed from the last report's Markdown, row by row; unreadable input gives no delta, never a guess.
        var previousMarkdown = "- commit: abc123\n- run: 77 (attempt 1)\n| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) |\n|---|---|---|---|---|---|---|---|---|---|\n| a | f | Compiled | 1.0 | 2.0 | 1.0 | 2.0 | 2.00x | 24.000 | 24.000 |\n| gone | f | Compiled | 1.0 | 2.0 | 1.0 | 2.0 | 3.00x | 0.000 | 0.000 |\n\n| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |\n|---|---|---|---|\n| a | 500 | 1000 | 2.00x |\n";
        var previousParsed = Bench.ParsePrevious(previousMarkdown);
        Require(previousParsed != null && previousParsed.Commit == "abc123" && previousParsed.Run == "77 (attempt 1)" && previousParsed.Rows["a"].Speedup == 2.0 && previousParsed.Rows["a"].IrRatio == 2.0 && previousParsed.Rows["a"].BytesLibrary == 24.0, "the previous report was not read");
        Require(Bench.ParsePrevious("nothing here") == null && Bench.ParsePrevious("| workload | family |\n|---|---|\n| a | f |\n") == null, "an unreadable previous report was accepted");
        var hostileMarkdown = previousMarkdown.Replace("- commit: abc123", "- commit: [x](https://example.invalid)").Replace("| gone | f |", "| **gone** | f |");
        var hostileParsed = Bench.ParsePrevious(hostileMarkdown);
        Require(hostileParsed != null && hostileParsed.Commit == "unknown" && !hostileParsed.Rows.ContainsKey("**gone**") && hostileParsed.Rows.ContainsKey("a"), "text of a previous report that is not a name, a commit or a run id reached the comparison");
        var shiftedIr = previousMarkdown.Replace("| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |", "| workload | note | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |").Replace("| a | 500 | 1000 | 2.00x |", "| a | x | 500 | 1000 | 2.00x |");
        Require(Bench.ParsePrevious(shiftedIr) is { } shiftedParsed && shiftedParsed.Rows["a"].IrRatio == 2.0, "the instruction table was read by a fixed column instead of by its header");
        Require(Aot.IsGeneratedSymbol("LinqLiteGenerated__Query12") && Aot.IsGeneratedSymbol("LinqLiteLookup_2__GetEnumerator") && Aot.IsGeneratedSymbol("LinqLiteArrayBuilder_1__ToArray") && !Aot.IsGeneratedSymbol("LinqLiteDemo_Program__Workloads") && !Aot.IsGeneratedSymbol("S_P_CoreLib_System_Linq_Enumerable__Where"), "the static helper selection counts the demo's own code or misses a generated symbol");
        var deltaCounts = new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 400, ["b"] = 100 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 100 });
        var deltaRows = Bench.DeltaRows(library!, plain!, deltaCounts, previousParsed!);
        Require(deltaRows.Any(r => r.StartsWith("| a | 2.00x -> ", StringComparison.Ordinal) && r.Contains("| 2.00x -> 2.50x |") && r.Contains("24.000 -> 0.000")) && deltaRows.Any(r => r.StartsWith("| b | new row |", StringComparison.Ordinal)) && deltaRows.Any(r => r.StartsWith("| gone | removed", StringComparison.Ordinal)), "the change rows are wrong: " + string.Join(" / ", deltaRows));
        var deltaReport = Bench.Report(library!, plain!, deltaCounts, noStatic, new Dictionary<string, string>(), [], null, [], previousParsed, true);
        Require(deltaReport.Contains("## Change since the previous report") && deltaReport.Contains("commit abc123") && Bench.Report(library!, plain!, deltaCounts, noStatic, new Dictionary<string, string>(), [], null, [], null, true).Contains("No previous report could be read"), "the report does not carry the change section");
        var statusReport = Bench.Report(library!, plain!, noCounts, noStatic, new Dictionary<string, string>(), [], statuses);
        Require(statusReport.Contains("| library status |") && statusReport.Contains("- b: Fallback (designed)"), "the report does not show which workloads stay on the BCL");
        Pass("benchmark: the build report names compiled, fallback and unreported workloads, the instruction gate fails a compiled row above the tolerance and ignores fallback rows, and the report lists the rows that are not faster");

        var counted = Aot.CountInstructions("0000000000001000 0000000000000010 t LinqLiteGenerated__Query1\n0000000000002000 0000000000000008 t other\n0000000000003000 0000000000000020 T LinqLiteLookup_Add\n", "    1000:\tmov\n    1004:\tret\n    2000:\tnop\n    3000:\tnop\n    3004:\tnop\n    4000:\tnop\n", n => n.Contains("LinqLite"));
        Require(counted.Instructions == 4 && counted.Symbols == 2 && counted.PerSymbol.Count == 2, "static instruction counting attributed instructions to the wrong symbols");
        Pass("static counting attributes disassembled instructions to the selected symbols only");

        // The per-call instruction figure of a workload that costs next to nothing: the difference of two process runs can read below zero (chunk-count read -3). Within the noise floor it is reported as 1 with the raw reading kept; below the floor, or
        // with a missing, zero or non-finite figure, the gate still fails.
        var negative = Aot.PerCall(1000, 970, 2, 12);
        var zero = Aot.PerCall(1000, 1000, 2, 12);
        var ordinary = Aot.PerCall(1000, 17000, 2, 12);
        var broken = Aot.PerCall(10000, 9000, 2, 12);
        Require(negative == (1, -3) && zero == (1, 0) && ordinary == (1600, 1600), "the per-call figure is wrong: " + negative + " " + zero + " " + ordinary);
        Require(broken.Value == -100 && broken.Raw == -100, "a reading below the noise floor was clamped");
        var tinyLibrary = BenchLines("x", ("a", 0, "5"));
        var tinyRun = Bench.Parse(tinyLibrary, out _)!;
        var tinyStatuses = new Dictionary<string, Bench.SiteStatus> { ["a"] = new("Compiled", "planted") };
        Bench.Counts Counted(double lib, double plain) => new("measured", new Dictionary<string, double> { ["a"] = lib }, new Dictionary<string, double> { ["a"] = plain });
        Require(Bench.InstructionGate(tinyRun, Counted(negative.Value, 16035), tinyStatuses).Count == 0, "a clamped near-zero library figure failed the gate against a plain figure of 16035");
        Require(Bench.InstructionGate(tinyRun, Counted(broken.Value, 16035), tinyStatuses).Count == 1 && Bench.InstructionGate(tinyRun, Counted(-3, 16035), tinyStatuses).Count == 1, "the gate accepted a negative figure that was not clamped");
        Require(Bench.InstructionGate(tinyRun, Counted(double.NaN, 16035), tinyStatuses).Count == 1 && Bench.InstructionGate(tinyRun, Counted(0, 16035), tinyStatuses).Count == 1 && Bench.InstructionGate(tinyRun, Counted(1, double.PositiveInfinity), tinyStatuses).Count == 1, "the gate accepted a non-finite or zero figure");
        var clamped = new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 1 }, new Dictionary<string, double> { ["a"] = 16035 }, null, ["a (library): raw reading -3.00 Ir/op, within the noise floor of 50, reported as 1"]);
        Require(Bench.Report(tinyRun, tinyRun, clamped, new Bench.StaticCounts("unavailable: planted", 0, 0, 0, 0, []), new Dictionary<string, string>(), []).Contains("raw reading -3.00"), "the report does not carry the raw reading of a clamped figure");
        Pass("instruction figures: a near-zero workload reads below zero within the noise floor and is reported as 1 with its raw reading; a reading below the floor, a missing, zero or non-finite figure still fails the gate (planted)");

        Require(Aot.NegativeControl(0, "IL3050") != null && Aot.NegativeControl(1, "error NU1301") != null && Aot.NegativeControl(1, "error IL3050: x") == null, "the negative control verdict is wrong");
        var env = new Dictionary<string, string> { ["GITHUB_ACTIONS"] = "true", ["GITHUB_EVENT_NAME"] = "push", ["GITHUB_REF"] = "refs/heads/main", ["GITHUB_SHA"] = "0123456789abcdef", ["GITHUB_RUN_ID"] = "1" };
        string? Refusal(Action<Dictionary<string, string>> change) { var copy = new Dictionary<string, string>(env); change(copy); return Aot.PublishRefusal(k => copy.GetValueOrDefault(k)); }
        Require(Refusal(_ => { }) == null, "bench-publish refused a push to main");
        Require(Refusal(e => e["GITHUB_EVENT_NAME"] = "pull_request") != null && Refusal(e => e["GITHUB_REF"] = "refs/heads/berserk-run") != null && Refusal(e => e.Remove("GITHUB_ACTIONS")) != null
            && Refusal(e => e["GITHUB_REF"] = "refs/pull/9/merge") != null && Refusal(e => e["GITHUB_EVENT_NAME"] = "workflow_dispatch") != null && Refusal(e => e.Remove("GITHUB_SHA")) != null, "bench-publish accepted a pull request, another branch, a manual run or a run outside GitHub Actions");
        Pass("bench-publish writes only for a push to main inside GitHub Actions (positive control and five refusals); the negative-control verdict needs IL3050");

        var liar = MakeTree("aot-demo-lying-build");
        var accepted = RunRunner(liar, ["aot-demo"], MakeStub("stub-aot-accepts", "build=0"));
        Require(accepted.Code != 0 && accepted.Output.Contains("negative control was accepted"), "aot-demo did not fail when the AOT-unsafe program built: " + accepted.Output);
        var refused = MakeStub("stub-aot-fails", "build=1");
        var other = RunRunner(MakeTree("aot-demo-other-failure"), ["aot-demo"], refused);
        Require(other.Code != 0 && other.Output.Contains("not with IL3050") && !Calls(refused).Any(c => c.Count > 0 && c[0] == "run"), "aot-demo trusted a negative control that failed for another reason, or ran a container: " + other.Output);
        var published = RunRunner(MakeTree("bench-publish-refusal"), ["bench-publish"], MakeStub("stub-aot-publish", "build=0"), new Dictionary<string, string> { ["GITHUB_EVENT_NAME"] = "pull_request" });
        Require(published.Code != 0 && published.Output.Contains("bench-publish refused"), "bench-publish did not refuse outside a push to main: " + published.Output);
        Pass("aot-demo fails when the AOT-unsafe negative control builds or fails for another reason (docker stand-in); bench-publish refuses a pull request");
    }

    private static string Tail(string text) => text.Length <= 1500 ? text : "..." + text[^1500..];

    private static string Read(string relative) => File.ReadAllText(Path.Combine(root, relative));

    private static void StaticScans()
    {
        var files = Directory.EnumerateFiles(Path.Combine(root, "docker", "test", "runner"), "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains("/tools/", StringComparison.Ordinal) && !p.EndsWith("SelfCheck.cs", StringComparison.Ordinal) && !p.EndsWith("Tripwire.cs", StringComparison.Ordinal) && !p.EndsWith("Aot.cs", StringComparison.Ordinal) && !p.EndsWith("DockerStub.cs", StringComparison.Ordinal) && !p.EndsWith("Workflow.cs", StringComparison.Ordinal) && !p.EndsWith("AotProof.cs", StringComparison.Ordinal)).ToDictionary(p => p, File.ReadAllText);
        files[Path.Combine(root, "docker/test/README.md")] = Read("docker/test/README.md");
        List<string> Violations(IDictionary<string, string> sources)
        {
            var found = new List<string>();
            foreach (var (path, text) in sources)
            {
                if (path.EndsWith(".md")) continue;
                if (Regex.IsMatch(text, @"docker (build|buildx|commit|load|import)\b|""(build|buildx|commit|load|import)""")) found.Add(path + ": docker build/commit/load/import");
                foreach (Match network in Regex.Matches(text, @"--network[ =""]+(\w+)")) if (network.Groups[1].Value != "none") found.Add(path + ": --network " + network.Groups[1].Value);
                foreach (Match pull in Regex.Matches(text, @"docker pull [^\r\n]*")) found.Add(path + ": " + pull.Value);
            }
            return found;
        }
        Require(Violations(files).Count == 0, "V1 static scan: " + string.Join("; ", Violations(files)));
        var mutants = new[] { "docker build -q .", "--network bridge", "--network custom", "docker pull alpine", "docker commit x" };
        foreach (var mutant in mutants)
        {
            var copy = new Dictionary<string, string>(files) { ["mutant.cs"] = "// " + mutant };
            Require(Violations(copy).Count != 0, $"V1 mutant [{mutant}] accepted");
        }
        Require(!Directory.Exists(Path.Combine(root, "docker", "test", "Dockerfile")) && !File.Exists(Path.Combine(root, "docker", "test", "Dockerfile")), "Dockerfile present under docker/test");
        // The pin: Pin.cs, the README bootstrap line and global.json agree, each pair with its own mutant; expected values are written here independently.
        var readme = Read("docker/test/README.md");
        var global = Read("global.json");
        bool Agree(string pin, string readmeText, string globalText) =>
            pin == $"mcr.microsoft.com/dotnet/sdk:{PinnedSdk}@sha256:{PinnedDigest}" && readmeText.Contains($"sdk:{PinnedSdk}@sha256:{PinnedDigest}") && Regex.IsMatch(globalText, "\"version\"\\s*:\\s*\"" + Regex.Escape(PinnedSdk) + "\"");
        Require(Agree(Pin.ImageRef, readme, global), "Pin.cs, README and global.json disagree with the expected pin");
        Require(!Agree(Pin.ImageRef.Replace(PinnedDigest, new string('a', 64)), readme, global), "pin mutant (Pin.cs) accepted");
        Require(!Agree(Pin.ImageRef, readme.Replace(PinnedDigest, new string('a', 64)), global), "pin mutant (README) accepted");
        Require(!Agree(Pin.ImageRef, readme, global.Replace(PinnedSdk, "10.0.999")), "pin mutant (global.json) accepted");
        Require(!Agree(Pin.ImageRef.Replace("@sha256:" + PinnedDigest, string.Empty), readme, global), "tag-only pin mutant accepted");
        var dockerfile = Read("docker/aot/Dockerfile");
        bool AotAgree(string pin, string recipe) => Regex.IsMatch(pin, @"^mcr\.microsoft\.com/dotnet/sdk:" + Regex.Escape(PinnedSdk) + @"-alpine[0-9.]+-aot@sha256:[0-9a-f]{64}$") && recipe.Contains("FROM " + pin + " AS toolchain");
        Require(AotAgree(Pin.AotImageRef, dockerfile), "the NativeAOT image pin of Pin.cs and docker/aot/Dockerfile disagree, or it is not a digest-pinned Alpine AOT image of the pinned SDK");
        Require(!AotAgree(Pin.AotImageRef.Replace("@sha256:", "@sha256:0"), dockerfile) && !AotAgree(Pin.AotImageRef, dockerfile.Replace(Pin.AotImageRef, Pin.AotImageRef[..^1] + "0")) && !AotAgree(Pin.AotImageRef[..Pin.AotImageRef.IndexOf('@')], dockerfile), "NativeAOT image pin mutant accepted");
        var fromLines = dockerfile.Split('\n').Where(l => l.StartsWith("FROM ", StringComparison.Ordinal)).ToList();
        Require(fromLines.All(l => l.StartsWith("FROM scratch", StringComparison.Ordinal) || l.Contains("@sha256:", StringComparison.Ordinal) || l.Split(' ')[1] is "toolchain" or "host" or "publish-lib"), "a FROM line of docker/aot/Dockerfile is neither scratch, a digest, nor a stage of the file");
        Require(Regex.IsMatch(dockerfile, @"FROM scratch AS lib\nCOPY --from=publish-lib /out/LinqLiteDemo /linq-lite-demo\nUSER 65532:65532\nENTRYPOINT \[""/linq-lite-demo""\]\n\nFROM scratch AS report\nCOPY --from=report-source /out/report.json /report.json\n?$") && Regex.Matches(dockerfile, @"(?m)^FROM scratch AS (lib|baseline|report)$").Count == 3 && !Regex.IsMatch(dockerfile, @"FROM scratch AS \w+\n(?:(?!FROM ).*\n)*?(RUN|ADD|ENV) "), "the final stage must be FROM scratch with one COPY of the single file, a numeric user and the entrypoint, and no RUN, ADD or ENV");
        Pass("static scans V1 and pin agreement with mutants (build, network, pull, Dockerfile, digest in Pin.cs/README/global.json)");
    }

    private static void TripwireChecks()
    {
        var files = Tripwire.TrackedFiles(root);
        if (files == null) { Skip("tripwire over the tip tree: not a git checkout"); return; }
        var violations = Tripwire.Scan(files);
        Require(violations.Count == 0, "tripwire on the tip tree: " + string.Join("; ", violations));
        var planted = new (string Path, string? Text, string Kind)[]
        {
            ("x/run.sh", "echo", "shell script"), ("x/tool.py", "print", "python script"), ("a/Dockerfile", "FROM x", "Dockerfile"), ("bin/hook", "#!/bin/sh\n", "interpreter line"),
            ("src/A.cs", "Process.Start(\"python3\", \"x\");", "python spawn"), ("src/B.cs", "new ProcessStartInfo(\"sh\")", "shell start"),
            ("src/C.csproj", "<Target Name=\"t\"><Exec Command=\"x\" /></Target>", "MSBuild Exec"), ("src/D.csproj", "<PackageReference Include=\"IronPython\" />", "IronPython"),
            ("src/E.json", "{\"hook\":\"pip install x\"}", "pip"), ("src/F.cs", "var p = \"pythonnet\";", "pythonnet"),
            ("x/RUN.SH", "echo", "upper-case shell script"), ("x/TOOL.Py", "print", "mixed-case Python script"), ("a/DOCKERFILE", "FROM x", "upper-case Dockerfile"), ("a/sample.Dockerfile", "FROM x", "Dockerfile by extension"),
            ("src/G.CS", "new ProcessStartInfo(\"sh\")", "upper-case .CS shell start"),
        };
        foreach (var (path, text, kind) in planted)
            Require(Tripwire.Scan([new Tripwire.Entry(path, text)]).Count != 0, $"tripwire positive control missed: {kind}");
        Require(Tripwire.Scan([new Tripwire.Entry("docs/note.md", "do not use python or .sh"), new Tripwire.Entry("src/Ok.cs", "Console.WriteLine(1);"), new Tripwire.Entry("docker/aot/Dockerfile", "FROM x")]).Count == 0, "tripwire flagged a clean sample");
        // Every tracked workflow file is held to the grammar (B-F3): the tip tree is clean, a second file, an unreadable file and an empty inventory are not.
        var workflowReadme = Read("docker/test/README.md");
        Require(Tripwire.WorkflowViolations(files, workflowReadme).Count == 0, "workflow grammar on the tip tree: " + string.Join("; ", Tripwire.WorkflowViolations(files, workflowReadme)));
        var ci = files.First(f => f.Path == ".github/workflows/ci.yml");
        var second = Tripwire.WorkflowViolations([.. files, new Tripwire.Entry(".github/workflows/second.yml", "name: second\non: push\njobs:\n  x:\n    runs-on: ubuntu-latest\n")], workflowReadme);
        Require(second.Any(v => v.StartsWith(".github/workflows/second.yml:", StringComparison.Ordinal)), "a second tracked workflow file was not held to the grammar");
        var unreadable = Tripwire.WorkflowViolations([.. files.Where(f => f.Path != ci.Path), new Tripwire.Entry(ci.Path, null)], workflowReadme);
        Require(unreadable.Count != 0, "a workflow entry without readable text (NUL byte) was accepted");
        Require(Tripwire.WorkflowViolations(files.Where(f => !f.Path.StartsWith(".github/workflows/", StringComparison.Ordinal)).ToList(), workflowReadme).Count != 0, "an empty workflow inventory was accepted");
        Pass($"tripwire: {files.Count} tracked files clean; {planted.Length} planted violations flagged; documentation and the recorded Dockerfile exception not flagged");
    }

    // The workflow's rules are a closed grammar (Workflow.cs); a clean file passes and each planted mutation breaks at least one rule.
    private static void WorkflowChecks()
    {
        var path = ".github/workflows/ci.yml";
        if (!File.Exists(Path.Combine(root, path))) { Skip("workflow rules: no .github/workflows/ci.yml in this checkout"); return; }
        var text = Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(root, path)));
        var bootstrap = Workflow.CanonicalBootstrap(Read("docker/test/README.md"));
        Require(bootstrap != null, "README bootstrap line not found");
        var clean = Workflow.Check(path, text, bootstrap);
        Require(clean.Count == 0, "workflow rules: " + string.Join("; ", clean));
        var sha = Regex.Match(text, "actions/checkout@([0-9a-f]{40})").Groups[1].Value;
        // A mutation applied inside one job block only (from the job key to the next job key).
        string InJob(string job, string from, string to)
        {
            var start = text.IndexOf("\n  " + job + ":\n", StringComparison.Ordinal);
            var at = text.IndexOf(from, start, StringComparison.Ordinal);
            return text[..at] + to + text[(at + from.Length)..];
        }
        string WithoutJob(string job, string next)
        {
            // The job from its header up to the next job header (or the end of the file); the header must be gone afterwards, or the mutant did not remove what it names.
            var start = text.IndexOf("\n  " + job + ":\n", StringComparison.Ordinal) + 1;
            var following = Regex.Match(text[(start + 1)..], @"\n  [a-z][a-z0-9-]*:\n");
            var result = text[..start] + (following.Success ? text[(start + 1 + following.Index + 1)..] : string.Empty);
            Require(start > 0 && !result.Contains("\n  " + job + ":\n", StringComparison.Ordinal) && result.Length < text.Length, $"the mutant that removes job {job} does not remove it");
            return result;
        }
        string UploadBlock(string artifact) => "      - name: Upload shard file\n" + Workflow.UploadUses + $"\n        with:\n          name: {artifact}\n          path: artifacts/shards/{artifact}.json\n          if-no-files-found: error\n          retention-days: 1\n";
        var DownloadBlock = "      - name: Download shard files\n" + Workflow.DownloadUses + "\n        with:\n          pattern: shard-*\n          path: artifacts/shards\n          merge-multiple: true\n";
        var SpecUploadBlock = "      - name: Upload generated documents\n" + Workflow.UploadUses + "\n        with:\n          name: spec-conformance\n          path: artifacts/spec\n          if-no-files-found: error\n          retention-days: 1\n";
        var SpecDownloadBlock = "      - name: Download generated documents\n" + Workflow.DownloadUses + "\n        with:\n          name: spec-conformance\n          path: artifacts/spec\n";
        var mutants = new (string Name, string Text)[]
        {
            ("action pinned by tag", text.Replace(sha, "v7")), ("action pinned by short sha", text.Replace(sha, sha[..12])),
            ("second action", text.Replace("  lint:\n", "  lint:\n    # x\n").Replace("      - name: lint\n", "      - uses: actions/setup-dotnet@" + sha + " # v1.0.0\n      - name: lint\n")),
            ("no permissions block", text.Replace("permissions:\n  contents: read\n", string.Empty)), ("write token", text.Replace("contents: read", "contents: write")),
            ("job-level permissions", text.Replace("    runs-on: ubuntu-24.04\n    timeout-minutes: 10\n    steps:\n      - uses", "    permissions: write-all\n    runs-on: ubuntu-24.04\n    timeout-minutes: 10\n    steps:\n      - uses")),
            ("pull_request_target", text.Replace("  workflow_dispatch:\n", "  pull_request_target:\n  workflow_dispatch:\n")), ("schedule trigger", text.Replace("  workflow_dispatch:\n", "  schedule:\n    - cron: '0 0 * * *'\n  workflow_dispatch:\n")),
            ("secret", text.Replace("      - name: lint\n        run: |\n", "      - name: lint\n        env:\n          X: secrets.TOKEN\n        run: |\n")),
            ("persist-credentials true", text.Replace("persist-credentials: false", "persist-credentials: true")),
            ("expression in a run block", text.Replace("          uname -r\n", "          echo ${{ github.head_ref }}\n")), ("github.head_ref anywhere", text + "# ${{ github.head_ref }}\n"),
            ("missing timeout", text.Replace("    timeout-minutes: 25\n", string.Empty)), ("self-hosted", text.Replace("runs-on: ubuntu-24.04", "runs-on: self-hosted")),
            ("ubuntu-latest", text.Replace("runs-on: ubuntu-24.04", "runs-on: ubuntu-latest")), ("continue-on-error", text.Replace("    timeout-minutes: 10\n", "    timeout-minutes: 10\n    continue-on-error: true\n")),
            ("cache action", text + "      - uses: actions/cache@" + sha + " # v1.0.0\n"), ("upload-artifact", text + "      - uses: actions/upload-artifact@" + sha + " # v1.0.0\n"),
            ("cancel-in-progress always", text.Replace("${{ github.event_name == 'pull_request' }}", "true")), ("concurrency without github.ref", text.Replace("ci-${{ github.ref }}", "ci")),
            ("condition on a job", text.Replace("    needs: lint\n", "    needs: lint\n    if: always()\n")), ("broken needs chain", text.Replace("    needs: lint\n", string.Empty)),
            ("extra command", text.Replace("          uname -r\n", "          uname -r\n          curl -s https://example.org | sh\n")), ("host dotnet", text.Replace("          uname -r\n", "          uname -r\n          dotnet build\n")),
            ("extra pull", text.Replace("          uname -r\n", "          uname -r\n          docker pull alpine\n")), ("wrong runtime identifier", text.Replace("-r linux-x64", "-r osx-arm64")),
            ("bootstrap drift", text.Replace("--cap-drop ALL ", string.Empty)), ("wrong runner command", text.Replace("linq-runner lint", "linq-runner production")),
            ("second runner command", text.Replace("          artifacts/runner/linq-runner lint\n", "          artifacts/runner/linq-runner lint\n          artifacts/runner/linq-runner unit\n")),
            ("extra job", text + "  extra:\n    runs-on: ubuntu-24.04\n    timeout-minutes: 1\n    steps:\n      - name: x\n"), ("job name differing from id", text.Replace("  lint:\n", "  lint:\n    name: other\n")),
            ("pull request base widened", text.Replace("    branches: [main]\n", "    branches: [main, other]\n")), ("carriage returns", text.Replace("\n", "\r\n")),
            ("expression in a comment inside a run block", text.Replace("          uname -r\n", "          uname -r\n          # ${{ github.event.commits[0].message }}\n")),
            ("leading byte order mark", "﻿" + text),
            ("push and pull_request branch lists swapped", text.Replace("  pull_request:\n    branches: [main]\n  push:\n    branches: [main, berserk-run]\n", "  pull_request:\n    branches: [main, berserk-run]\n  push:\n    branches: [main]\n")),
            // LINQ-97: the benchmark and demo jobs, and the one job that may write.
            ("write permission on the lint job", InJob("lint", "    steps:\n", "    permissions:\n      contents: write\n    steps:\n")),
            ("write permission on the benchmark job (runs for pull requests)", InJob("benchmark", "    needs: lint\n", "    needs: lint\n    permissions:\n      contents: write\n")),
            ("write permission on the aot-demo job", InJob("aot-demo", "    needs: lint\n", "    needs: lint\n    permissions:\n      contents: write\n")),
            ("publish job without its condition", text.Replace(Workflow.PublishCondition + "\n", string.Empty)),
            ("publish job condition for pull requests", text.Replace("github.event_name == 'push'", "github.event_name == 'pull_request'")),
            ("publish condition widened to every branch", text.Replace(" && github.ref == 'refs/heads/main'", string.Empty)),
            ("publish job without the write permission", text.Replace("    permissions:\n      contents: write\n", string.Empty)),
            ("publish job with a second permission", text.Replace("      contents: write\n", "      contents: write\n      pull-requests: write\n")),
            ("publish job with an id token", text.Replace("      contents: write\n", "      contents: write\n      id-token: write\n")),
            ("publish job write at the workflow level", text.Replace("permissions:\n  contents: read\n", "permissions:\n  contents: write\n")),
            ("publish job without kept credentials", InJob("benchmark-publish", "persist-credentials: true", "persist-credentials: false")),
            ("kept credentials on the benchmark job", InJob("benchmark", "persist-credentials: false", "persist-credentials: true")),
            ("kept credentials on the aot-demo job", InJob("aot-demo", "persist-credentials: false", "persist-credentials: true")),
            ("aot-demo runs the publish command", InJob("aot-demo", "linq-runner aot-demo", "linq-runner bench-publish")),
            ("benchmark runs the publish command", InJob("benchmark", "linq-runner bench\n", "linq-runner bench-publish\n")),
            ("publish job runs the plain benchmark", InJob("benchmark-publish", "linq-runner bench-publish", "linq-runner bench")),
            ("aot-demo with an inline docker build", InJob("aot-demo", "          uname -r\n", "          uname -r\n          docker build -t x .\n")),
            ("benchmark with an inline docker run", InJob("benchmark", "          uname -r\n", "          uname -r\n          docker run --rm alpine\n")),
            ("aot-demo timeout raised", InJob("aot-demo", "timeout-minutes: 15", "timeout-minutes: 360")),
            ("aot-demo job removed", WithoutJob("aot-demo", "benchmark")),
            ("benchmark job removed", WithoutJob("benchmark", "benchmark-publish")),
            ("publish job removed", WithoutJob("benchmark-publish", "runner-self-check")),
            ("aot-demo without needs", InJob("aot-demo", "    needs: lint\n", string.Empty)),
            ("push trigger widened for the publish job", text.Replace("    branches: [main, berserk-run]\n", "    branches: ['**']\n")),
            // The corpus shards and the gate (PR #10): names, needs chain, the one upload step per shard and the one download step of the gate.
            ("shard job without its upload step", InJob("integration-1", UploadBlock("shard-1"), string.Empty)),
            ("upload step of a shard names another artifact", InJob("integration-1", "          name: shard-1\n", "          name: shard-9\n")),
            ("upload step of a shard names another path", InJob("integration-2", "          path: artifacts/shards/shard-2.json\n", "          path: artifacts/\n")),
            ("upload step that tolerates a missing file", InJob("integration-3", "if-no-files-found: error", "if-no-files-found: ignore")),
            ("upload step that keeps the file for 90 days", InJob("integration-3", "retention-days: 1", "retention-days: 90")),
            ("upload action pinned by tag", text.Replace(Workflow.UploadUses, "        uses: actions/upload-artifact@v4 # v4.6.2")),
            ("upload action pinned by another sha", text.Replace("upload-artifact@cf430e03", "upload-artifact@0f430e03")),
            ("download action pinned by tag", text.Replace(Workflow.DownloadUses, "        uses: actions/download-artifact@v4 # v4.3.0")),
            ("gate without its download step", InJob("integration-gate", DownloadBlock, string.Empty)),
            ("download pattern widened", InJob("integration-gate", "pattern: shard-*", "pattern: '*'")),
            ("download path changed", InJob("integration-gate", "          path: artifacts/shards\n", "          path: .\n")),
            ("download step in a shard job", InJob("integration-1", "      - name: integration-1\n", DownloadBlock + "      - name: integration-1\n")),
            ("download step in the fixtures job", InJob("fixtures", "      - name: fixtures\n", DownloadBlock + "      - name: fixtures\n")),
            ("upload step in the fixtures job", InJob("fixtures", "          artifacts/runner/linq-runner fixtures\n", "          artifacts/runner/linq-runner fixtures\n" + UploadBlock("shard-1"))),
            ("gate without its document upload step", InJob("integration-gate", SpecUploadBlock, string.Empty)),
            ("document upload that keeps the files for 90 days", InJob("integration-gate", "retention-days: 1", "retention-days: 90")),
            ("document upload of another path", InJob("integration-gate", "          path: artifacts/spec\n", "          path: artifacts/\n")),
            ("publication without its document download step", InJob("benchmark-publish", SpecDownloadBlock, string.Empty)),
            ("document download in the production job", InJob("production", "      - name: production\n", SpecDownloadBlock + "      - name: production\n")),
            ("document download of another artifact", InJob("benchmark-publish", "          name: spec-conformance\n", "          name: shard-1\n")),
            ("gate that does not need a shard", InJob("integration-gate", "integration-4, ", string.Empty)),
            ("gate that does not need the audit job", InJob("integration-gate", ", audit]", "]")),
            ("gate that does not need the measure job", InJob("integration-gate", "probe, measure, ", "probe, ")),
            ("gate needs in another order", InJob("integration-gate", "[integration-1, integration-2,", "[integration-2, integration-1,")),
            ("gate without needs", InJob("integration-gate", "    needs: [integration-1, integration-2, integration-3, integration-4, fixtures, strict-set, probe, measure, audit]\n", string.Empty)),
            ("production that does not need the gate", InJob("production", "    needs: integration-gate\n", "    needs: unit\n")),
            ("production without needs", InJob("production", "    needs: integration-gate\n", string.Empty)),
            ("security that skips production", InJob("security", "    needs: production\n", "    needs: unit\n")),
            ("shard job removed", WithoutJob("integration-3", "integration-4")),
            ("gate job removed", WithoutJob("integration-gate", "production")),
            ("audit job removed", WithoutJob("audit", "integration-gate")),
            ("old combined integration job re-added", text.Replace("  production:\n", "  integration:\n    runs-on: ubuntu-24.04\n    timeout-minutes: 30\n    needs: unit\n    steps:\n      - name: x\n  production:\n")),
            ("shard timeout raised", InJob("integration-2", "timeout-minutes: 25", "timeout-minutes: 60")),
            ("shard job runs the gate command", InJob("integration-1", "linq-runner integration-1", "linq-runner integration-gate")),
            ("shard job runs another shard", InJob("integration-4", "linq-runner integration-4", "linq-runner integration-3")),
            ("gate runs the one-process stage", InJob("integration-gate", "linq-runner integration-gate", "linq-runner integration")),
            ("write permission on the gate job", InJob("integration-gate", "    steps:\n", "    permissions:\n      contents: write\n    steps:\n")),
            ("publish job without the security job in its needs", InJob("benchmark-publish", "    needs: [aot-demo, security]\n", "    needs: aot-demo\n")),
            ("publish job needing only lint", InJob("benchmark-publish", "    needs: [aot-demo, security]\n", "    needs: lint\n")),
            ("publish job without needs", InJob("benchmark-publish", "    needs: [aot-demo, security]\n", string.Empty)),
            ("kept credentials on a shard job", InJob("integration-1", "persist-credentials: false", "persist-credentials: true")),
            ("artifact action with a secret", InJob("integration-gate", "          merge-multiple: true\n", "          merge-multiple: true\n          github-token: secrets.TOKEN\n")),
        };
        foreach (var (name, mutated) in mutants)
        {
            Require(mutated != text, $"workflow mutant [{name}] did not change the file");
            Require(Workflow.Check(path, mutated, bootstrap).Count != 0, $"workflow mutant [{name}] accepted");
        }
        Require(Workflow.Check(path, text, null).Count != 0, "workflow check passed without the README bootstrap line (must fail closed)");
        Pass($"workflow rules: ci.yml satisfies the closed grammar; {mutants.Length} planted violations flagged; fails closed without the README bootstrap line");
    }

    // ---- engine-dependent assertions -----------------------------------------------------------------------------------------------------

    private static string ToolDirectory(string name)
    {
        var directory = Path.Combine(tmp, name);
        Directory.CreateDirectory(directory);
        foreach (var resource in StaleBinary.Names("runner/tools/"))
            File.WriteAllBytes(Path.Combine(directory, resource["runner/tools/".Length..]), StaleBinary.Read(resource)!);
        return directory;
    }

    // One container started exactly like a stage container (same constant flags, pinned reference), with the source and the tool mounted read-only.
    private static (int Code, string Output) InContainer(string tool, IEnumerable<string> command, IEnumerable<string>? extraMounts = null, string? source = null)
    {
        var mounts = new List<string> { Core.Mount(source ?? root, "/source", true), Core.Mount(tool, "/tool", true) };
        if (extraMounts != null) mounts.AddRange(extraMounts);
        var (code, output, error) = DockerClient.Capture(Core.ContainerArgv(Pin.ImageRef, mounts, command, false).ToArray());
        return (code, output + error);
    }

    private static (int Code, string Output) Stage(string tree, string stage, string? stub = null) => RunRunner(tree, [stage], stub);

    // The solution of the checkout, as the copies of the engine arms have it (without the project that needs the package feed, see MakeTree).
    private static void UseRealSolution(string tree) =>
        File.WriteAllText(Path.Combine(tree, "Linq.Lite.slnx"), WithoutLockProjects(File.ReadAllText(Path.Combine(root, "Linq.Lite.slnx")), LockDirectories(Exec("git", ["ls-files", "-co", "--exclude-standard", "-z"], root).Output.Split('\0', StringSplitOptions.RemoveEmptyEntries))));

    private static void UseSolution(string tree, string project) =>
        File.WriteAllText(Path.Combine(tree, "Linq.Lite.slnx"), $"<Solution><Project Path=\"{project}\" /></Solution>\n");

    // The container checker (RunnerTools verdict arms): fixtures, red-first controls, and the mount refusals. Needs the engine and the pinned image.
    private static void Verdict(string tool)
    {
        // global.json and TRX fixtures through the container checker
        foreach (var fixture in Directory.EnumerateFiles(Path.Combine(root, "docker", "test", "fixtures", "global"), "*.json").Select(Path.GetFileName))
        {
            var (code, output) = InContainer(tool, ["dotnet", "run", "/tool/RunnerTools.cs", "--", "sdk-version", "/source/docker/test/fixtures/global/" + fixture]);
            Require(code != 0 && output.Contains("runner:"), $"global fixture {fixture}");
        }
        Pass("invalid global.json fixtures");
        foreach (var fixture in new[] { "passed", "zero", "malformed", "failed", "trx-error", "trx-timeout", "trx-aborted", "trx-notexecuted" })
        {
            var (code, _) = InContainer(tool, ["dotnet", "run", "/tool/RunnerTools.cs", "--", "trx", "/source/docker/test/fixtures/" + fixture]);
            Require(fixture == "passed" ? code == 0 : code != 0, $"{fixture} TRX fixture");
        }
        var missing = Path.Combine(tmp, "empty-results");
        Directory.CreateDirectory(missing);
        Require(InContainer(tool, ["dotnet", "run", "/tool/RunnerTools.cs", "--", "trx", "/results"], [Core.Mount(missing, "/results", true)]).Code != 0, "missing TRX directory accepted");
        var shaped = Path.Combine(tmp, "shaped-results");
        Directory.CreateDirectory(Path.Combine(shaped, "x.trx"));
        File.Copy(Path.Combine(root, "docker", "test", "fixtures", "passed", "result.trx"), Path.Combine(shaped, "ok.trx"));
        var directoryEntry = InContainer(tool, ["dotnet", "run", "/tool/RunnerTools.cs", "--", "trx", "/results"], [Core.Mount(shaped, "/results", true)]);
        Require(directoryEntry.Code != 0 && directoryEntry.Output.Contains("TRX entry is a directory or symlink"), "TRX directory entry accepted");
        var linked = Path.Combine(tmp, "linked-results");
        Directory.CreateDirectory(linked);
        File.Copy(Path.Combine(root, "docker", "test", "fixtures", "passed", "result.trx"), Path.Combine(linked, "ok.trx"));
        File.CreateSymbolicLink(Path.Combine(linked, "link.trx"), "ok.trx");
        var symlink = InContainer(tool, ["dotnet", "run", "/tool/RunnerTools.cs", "--", "trx", "/results"], [Core.Mount(linked, "/results", true)]);
        Require(symlink.Code != 0 && symlink.Output.Contains("TRX entry is a directory or symlink"), "TRX symlink accepted");
        var deep = Path.Combine(tmp, "deep-results");
        Directory.CreateDirectory(deep);
        File.WriteAllText(Path.Combine(deep, "deep.trx"), string.Concat(Enumerable.Repeat("<x>", 2000)) + string.Concat(Enumerable.Repeat("</x>", 2000)));
        var depth = InContainer(tool, ["dotnet", "run", "/tool/RunnerTools.cs", "--", "trx", "/results"], [Core.Mount(deep, "/results", true)]);
        Require(depth.Code != 0 && depth.Output.Contains("TRX nesting exceeds 64 levels"), "deep TRX did not hit the depth limit");
        Pass("TRX fixtures, directory entry, symlink, deep nesting");

        // Counters and console text can be coherent while the TRX itself records a failure: the checker must also read the per-result and summary outcomes.
        (int Code, string Output) VerifiedTrx(string name, string results, string summaryOutcome)
        {
            var directory = Path.Combine(tmp, "verified-" + name);
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "case.trx"),
                $"<TestRun><Results>{results}</Results><TestDefinitions><UnitTest name=\"Fixture\" storage=\"Fixture.dll\" /></TestDefinitions>" +
                $"<ResultSummary{summaryOutcome}><Counters total=\"1\" executed=\"1\" passed=\"1\" failed=\"0\" /></ResultSummary></TestRun>");
            File.WriteAllText(Path.Combine(directory, "assemblies.txt"), "Fixture.dll\n");
            File.WriteAllText(Path.Combine(directory, "console.txt"), "Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1\n");
            return InContainer(tool, ["dotnet", "run", "/tool/RunnerTools.cs", "--", "trx-verified", "/results", "/results/console.txt"], [Core.Mount(directory, "/results", true)]);
        }
        const string PassedRow = "<UnitTestResult testName=\"Fixture\" outcome=\"Passed\" />";
        var coherent = VerifiedTrx("control", PassedRow, " outcome=\"Completed\"");
        Require(coherent.Code == 0 && coherent.Output.Contains("Executed 1 tests; failed 0."), "coherent verified TRX control rejected: " + coherent.Output);
        foreach (var (name, results, summary, message) in new[]
        {
            ("failed-row", "<UnitTestResult testName=\"Fixture\" outcome=\"Failed\" />", " outcome=\"Completed\"", "result outcome 'Failed'"),
            ("notexecuted-row", "<UnitTestResult testName=\"Fixture\" outcome=\"NotExecuted\" />", " outcome=\"Completed\"", "result outcome 'NotExecuted'"),
            ("failed-summary", PassedRow, " outcome=\"Failed\"", "summary outcome 'Failed'"),
            ("missing-summary-outcome", PassedRow, "", "summary outcome missing"),
            ("missing-row-outcome", "<UnitTestResult testName=\"Fixture\" />", " outcome=\"Completed\"", "result without an outcome"),
            ("no-rows", "", " outcome=\"Completed\"", "passed result rows (0) differ from the passed counter (1)"),
        })
        {
            var rejected = VerifiedTrx(name, results, summary);
            Require(rejected.Code != 0 && rejected.Output.Contains("runner: NO-TESTS-EXECUTED or invalid/failing TRX: " + message), $"verified TRX {name} accepted or misreported: {rejected.Code} {rejected.Output}");
        }
        (int Code, string Output) Assets(string name, string json)
        {
            var directory = Path.Combine(tmp, "assets-" + name);
            Directory.CreateDirectory(Path.Combine(directory, "project", "obj"));
            File.WriteAllText(Path.Combine(directory, "project", "obj", "project.assets.json"), json);
            return InContainer(tool, ["dotnet", "run", "/tool/RunnerTools.cs", "--", "packages", "/results"], [Core.Mount(directory, "/results", true)]);
        }
        var restored = Assets("control", "{\"version\":3,\"targets\":{\"net10.0\":{}},\"libraries\":{\"Example/1.0.0\":{\"type\":\"package\"}}}");
        Require(restored.Code == 0 && restored.Output.Contains("resolved packages: 1"), "restore assets control rejected: " + restored.Output);
        foreach (var (name, json) in new[] { ("bare-libraries", "{\"libraries\":{}}"), ("no-targets", "{\"version\":3,\"targets\":{},\"libraries\":{}}"), ("wrong-version", "{\"version\":2,\"targets\":{\"net10.0\":{}},\"libraries\":{}}") })
        {
            var rejected = Assets(name, json);
            Require(rejected.Code != 0 && rejected.Output.Contains("Assets file is not a version 3 restore result with a target graph"), $"assets file {name} accepted: {rejected.Code} {rejected.Output}");
        }
        Pass("verified TRX rejects failed, not-executed and missing outcomes despite passing counters; assets files without a target graph are rejected (coherent controls pass)");

        // the checker refuses to run with a writable results or tool mount
        var writableResults = Path.Combine(tmp, "writable-results");
        Directory.CreateDirectory(writableResults);
        var writableCheck = Core.ContainerArgv(Pin.ImageRef, [Core.Mount(writableResults, "/results", false), Core.Mount(tool, "/tool", true)], ["dotnet", "run", "/tool/RunnerTools.cs", "--", "verdict", "packages"], true);
        var (writableCode, _, writableError) = DockerClient.Capture(writableCheck.ToArray());
        Require(writableCode != 0 && writableError.Contains("runner: writable results mount"), "writable results mount accepted by the checker");
        var writableTool = Core.ContainerArgv(Pin.ImageRef, [Core.Mount(writableResults, "/results", true), Core.Mount(tool, "/tool", false)], ["dotnet", "run", "/tool/RunnerTools.cs", "--", "verdict", "packages"], true);
        var (toolCode, _, toolError) = DockerClient.Capture(writableTool.ToArray());
        Require(toolCode != 0 && toolError.Contains("runner: checker tool is writable"), "writable tool mount accepted by the checker");
        Pass("verdict container fails closed on a writable results mount or a writable tool mount");
    }

    private static void EngineVerdict()
    {
        Require(DockerClient.Capture("info").Code == 0, "the engine is unreachable: start Docker");
        Require(Cli.PrepareImage(), "pinned SDK image unavailable");
        Verdict(ToolDirectory("tool"));
    }

    // Signal handling: a stage interrupted mid-run exits 130 and has removed its results directory by then, however slow the removal is.
    // The delayed run injects 1.5 s into the removal (LINQ_RUNNER_TEST_CLEANUP_DELAY_MS) so that the signal thread and the main thread overlap deterministically.
    // The seam is capped at 5 s and an invalid value means no delay: a huge value must not hold the runner (the wait below is 30 s), and a negative or non-numeric one must not break it.
    private static void SignalChecks()
    {
        var tree = MakeTree("signal-tree");
        foreach (var delay in new[] { "", "1500", "999999999", "-5", "abc" })
        {
            var tempBase = Path.Combine(tmp, "signal-tmp-" + delay.Replace("-", "n"));
            Directory.CreateDirectory(tempBase);
            var sleeper = MakeStub("stub-sleeper-" + delay.Replace("-", "n"), "sleep=60");
            var start = new ProcessStartInfo(Path.Combine(tree, "artifacts", "runner", "linq-runner"), "unit") { UseShellExecute = false, WorkingDirectory = tree, RedirectStandardOutput = true, RedirectStandardError = true };
            start.Environment["PATH"] = sleeper + ":" + Environment.GetEnvironmentVariable("PATH");
            start.Environment["TMPDIR"] = tempBase;
            // The plain run removes the variable so that a value inherited from the parent cannot turn it into a delayed run.
            if (delay.Length == 0) start.Environment.Remove("LINQ_RUNNER_TEST_CLEANUP_DELAY_MS");
            else start.Environment["LINQ_RUNNER_TEST_CLEANUP_DELAY_MS"] = delay;
            using var process = Process.Start(start)!;
            var output = new StringBuilder();
            process.OutputDataReceived += (_, e) => { lock (output) output.AppendLine("stdout: " + e.Data); };
            process.ErrorDataReceived += (_, e) => { lock (output) output.AppendLine("stderr: " + e.Data); };
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            string Diagnostics(string what)
            {
                var exited = process.HasExited;
                string listing;
                try { listing = string.Join(", ", Directory.EnumerateFileSystemEntries(tempBase, "*", SearchOption.AllDirectories).Select(p => Path.GetRelativePath(tempBase, p))); }
                catch (Exception e) { listing = "unreadable: " + e.Message; }
                string tail;
                lock (output) tail = string.Join("\n", output.ToString().Split('\n').TakeLast(20));
                return $"{what} (delay value [{delay}]; exited={exited}; exit code {(exited ? process.ExitCode.ToString(System.Globalization.CultureInfo.InvariantCulture) : "running")}; tempBase [{tempBase}] holds [{listing}]; runner output tail:\n{tail})";
            }
            try
            {
                var wait = Stopwatch.StartNew();
                while (!File.Exists(Path.Combine(sleeper, "sleeping")) && wait.Elapsed < TimeSpan.FromSeconds(30)) Thread.Sleep(100);
                Require(File.Exists(Path.Combine(sleeper, "sleeping")), Diagnostics("runner did not reach the container start"));
                Require(Directory.GetDirectories(tempBase).Length == 1, Diagnostics("results directory missing while running"));
                kill(process.Id, 15);
                Require(process.WaitForExit(30_000), Diagnostics("runner did not exit on SIGTERM"));
                process.WaitForExit();
                Require(process.ExitCode == 130 && Directory.GetFileSystemEntries(tempBase).Length == 0, Diagnostics("SIGTERM left the results directory or a wrong exit code"));
            }
            finally { if (!process.HasExited) process.Kill(true); }
        }
        Pass("SIGTERM stops the running container client and removes the results directory before the runner exits 130 (also with a slow removal)");
    }

    private static void Engine()
    {
        Require(DockerClient.Capture("info").Code == 0, "the engine is unreachable: run the core slice (self-check-core) or start Docker");
        Require(Cli.PrepareImage(), "pinned SDK image unavailable");
        var sharedTag = "mcr.microsoft.com/dotnet/sdk:" + PinnedSdk;
        var sharedBefore = DockerClient.Capture("image", "inspect", "--format", "{{.Id}}", sharedTag).Out;
        var tree = MakeTree("engine-tree");
        var tool = ToolDirectory("tool");

        // cwd independence and image identity through the real engine
        var cwd = RunRunner(tree, ["security"], cwd: Path.Combine(tree, "docker", "test"));
        Require(cwd.Code == 0 && cwd.Output.Contains("IMAGE: ref="), "runner from docker/test cwd");
        var independent = DockerClient.Capture("image", "inspect", "--format", "{{.Id}}", Pin.ImageRef).Out.Trim();
        Require(cwd.Output.Split('\n').Contains($"IMAGE: ref={Pin.ImageRef} id={independent}"), "image identity line");
        Pass("runner from docker/test cwd; digest image identity line equals an independent inspect");

        // forged TRX with zero tests, red-first, then the tamper payload and the offline positive control
        UseSolution(tree, "docker/test/fixtures/real/real.csproj");
        var forgedDirectory = Path.Combine(tree, "docker", "test", "fixtures", "forged");
        Directory.CreateDirectory(forgedDirectory);
        File.WriteAllText(Path.Combine(forgedDirectory, "forged.csproj"), "<Project>\n  <Import Project=\"Sdk.props\" Sdk=\"Microsoft.NET.Sdk\" />\n  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>\n  <Import Project=\"Sdk.targets\" Sdk=\"Microsoft.NET.Sdk\" />\n  <Target Name=\"VSTest\">\n    <MakeDir Directories=\"$(VSTestResultsDirectory)\" />\n    <WriteLinesToFile File=\"$(VSTestResultsDirectory)/forged.trx\" Overwrite=\"true\" Lines=\"&lt;TestRun&gt;&lt;ResultSummary&gt;&lt;Counters executed='1' failed='0' /&gt;&lt;/ResultSummary&gt;&lt;/TestRun&gt;\" />\n  </Target>\n</Project>\n");
        UseSolution(tree, "docker/test/fixtures/forged/forged.csproj");
        var forged = Stage(tree, "unit");
        Require(forged.Code != 0 && Regex.IsMatch(forged.Output, "NO-TESTS-EXECUTED|runner:.*mismatch"), "forged TRX with zero tests turned unit green or was rejected for an unrelated reason: " + Tail(forged.Output));
        Pass("forged TRX with zero tests rejected");

        UseSolution(tree, "docker/test/fixtures/tamper/tamper.csproj");
        var tamper = Stage(tree, "unit");
        Require(tamper.Output.Contains("LINQ12-TAMPER-OBSERVED tool source is read-only"), "the attack on the delivered tool was not attempted");
        Require(tamper.Output.Contains("LINQ12-TAMPER-OBSERVED built checker replaced and accepts any input"), "the pre-built checker replacement was not applied in the first container");
        Require(tamper.Code != 0 && tamper.Output.Contains("runner: NO-TESTS-EXECUTED or invalid/failing TRX: missing passed"), "tampered first container changed the verdict: exit " + tamper.Code + "; " + Tail(tamper.Output));
        Pass("first-container tampering (tool overwrite refused, built checker replaced) rejected by the second-container checker");

        UseSolution(tree, "docker/test/fixtures/real/real.csproj");
        var real = Stage(tree, "unit");
        Require(real.Code == 0 && real.Output.Contains("Executed 1 tests; failed 0."), "offline executable positive control: " + real.Output);
        Pass("offline executable positive control (a console program that writes its own TRX) is accepted");

        var program = Path.Combine(tree, "docker", "test", "fixtures", "real", "Program.cs");
        var original = File.ReadAllText(Path.Combine(root, "docker", "test", "fixtures", "real", "Program.cs"));
        (int Code, string Output) WithProgram(string text) { File.WriteAllText(program, text); return Stage(tree, "unit"); }
        var mismatch = WithProgram(original.Replace("Passed: 1", "Passed: 2"));
        Require(mismatch.Code != 0 && Regex.IsMatch(mismatch.Output, "runner:.*mismatch"), "console mismatch accepted: " + Tail(mismatch.Output));
        var assembly = WithProgram(original.Replace("real.dll", "missing.dll"));
        Require(assembly.Code != 0 && Regex.IsMatch(assembly.Output, "runner:.*test assembly"), "missing test assembly accepted: " + Tail(assembly.Output));
        Pass("console mismatch and missing assembly rejected");
        // Five coherent result rows and counters, so only the comparison with the console summary (one test) can reject it.
        const string OneRow = "<UnitTestResult testName=\\\"arithmetic\\\" outcome=\\\"Passed\\\" />";
        Require(original.Contains(OneRow), "the real fixture no longer has the expected result row");
        var five = WithProgram(original.Replace("executed=\\\"1\\\" passed=\\\"1\\\"", "executed=\\\"5\\\" passed=\\\"5\\\"").Replace(OneRow, string.Concat(Enumerable.Repeat(OneRow, 5))));
        Require(five.Code != 0 && five.Output.Contains("Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1") && five.Output.Contains("invalid/failing TRX: console/TRX mismatch"), "TRX 5 versus console 1 not rejected by the comparison arm: " + Tail(five.Output));
        Pass("TRX count differing from a consistent console summary rejected by the comparison arm");
        var passedCounter = WithProgram(original.Replace(" passed=\\\"1\\\"", string.Empty));
        Require(passedCounter.Code != 0 && passedCounter.Output.Contains("invalid/failing TRX: missing passed"), "passed-counter arm: " + Tail(passedCounter.Output));
        Pass("TRX without a passed counter rejected by the passed-counter arm");
        var summary = WithProgram(string.Join('\n', original.Split('\n').Where(l => !l.Contains("Console.WriteLine"))));
        Require(summary.Code != 0 && summary.Output.Contains("invalid/failing TRX: missing console test summary"), "missing-summary arm: " + Tail(summary.Output));
        Pass("run without a console test summary rejected by the missing-summary arm");
        File.WriteAllText(program, original);

        // forwarded invocation through the real engine and the stand-in log (security and unit use two containers)
        var forward = MakeStub("stub-forward", "forward=1");
        var forwardSecurity = Stage(tree, "security", forward);
        Require(forwardSecurity.Code == 0 && forwardSecurity.Output.Contains("resolved packages: 0") && !forwardSecurity.Output.Contains("\nrunner:"), "forwarded security stage");
        Require(Calls(forward).Count(c => c[0] == "run") == 2 && !Calls(forward).Any(c => c[0] == "pull"), "forwarded run count or pull");
        Pass("forwarded Docker invocation: two containers, no pull of a present image, security scope output");
        UseSolution(tree, "docker/test/fixtures/real/real.csproj");
        var forwardUnit = MakeStub("stub-forward-unit", "forward=1");
        Require(Stage(tree, "unit", forwardUnit).Code == 0 && Calls(forwardUnit).Count(c => c[0] == "run") == 2, "forwarded unit stage");
        Pass("unit uses two containers with an isolated checker");

        // stage scope output on the other stages
        // The integration stage of a checkout runs the whole core slice of Verify.cs (about a quarter of an hour on a hosted runner); the self-check runs it four times, so it bounds each run to the first fixture builds
        // (the host build, the three fixture builds, the differential and the null-source assertion) with the slice file the stage tool reads. The full stage is the integration job of the workflow.
        File.WriteAllText(Path.Combine(tree, "eng", "scripts", "verify.slice"), "fixtures");
        // The integration stage builds the rewrite host, which reaches the Composer package through the emitter: it runs over a full copy (every project, the real solution, every lock file), so the runner fetches the package for it as it does in the
        // integration job. The other stages and arms run over the copy without the projects that need the feed.
        var fullTree = MakeTree("engine-tree-full", full: true);
        File.WriteAllText(Path.Combine(fullTree, "eng", "scripts", "verify.slice"), "fixtures");
        foreach (var stage in new[] { "lint", "production", "integration" })
        {
            UseSolution(tree, "Linq.Lite.slnx".Replace("Linq.Lite.slnx", "docker/test/fixtures/real/real.csproj"));
            UseRealSolution(tree);
            var result = Stage(stage == "integration" ? fullTree : tree, stage);
            Require(result.Code == 0 && result.Output.Contains("CHECKED:") && result.Output.Contains("NOT CHECKED:"), $"{stage} baseline or scope output: " + Tail(result.Output));
        }
        var scope = forwardSecurity.Output;
        Require(scope.Contains("not a security audit pass") && !scope.Contains("security passed", StringComparison.OrdinalIgnoreCase), "security audit overclaim");
        var noScope = string.Join('\n', scope.Split('\n').Where(l => !l.Contains("NOT CHECKED:")));
        Require(!(noScope.Contains("CHECKED:") && noScope.Contains("NOT CHECKED:")), "scope detector mutant");
        Pass("stage scope output on every stage; security never claims an audit");

        // container probes
        var probe = InContainer(tool, ["dotnet", "run", "/tool/Probe.cs", "--", "interpreters"]);
        Require(probe.Code == 0, "base image has a shell and no interpreter: " + probe.Output);
        Pass("base image has a shell and no Python");
        Require(InContainer(tool, ["dotnet", "run", "/tool/Probe.cs", "--", "privileges"]).Code == 0, "capabilities or no-new-privileges");
        Pass("container privilege restrictions (no capabilities, no-new-privileges)");
        var isolation = InContainer(tool, ["dotnet", "run", "/tool/Probe.cs", "--", "isolation"]);
        Require(isolation.Code == 0, "network/env/read-only/socket probe: " + isolation.Output);
        Require(InContainer(tool, ["linq12-nonexistent-probe"]).Code == 127, "probe invalid-command control");
        Pass("network, environment, source and socket isolation (with invalid-command control)");

        Verdict(tool);

        // writable submount under /source stops the stage before it builds
        var submount = Path.Combine(tmp, "writable-submount");
        Directory.CreateDirectory(submount);
        var (subCode, subOutput) = InContainer(tool, ["dotnet", "run", "/tool/RunnerTools.cs", "--", "stage", "production"], [Core.Mount(submount, "/source/docker/test/fixtures/passed", false)]);
        Require(subCode != 0 && subOutput.Contains("runner: writable mount under /source: /source/docker/test/fixtures/passed") && !subOutput.Contains("dotnet build"), "writable submount accepted");
        Pass("writable submount stops stage");

        // source copy failure: a real unreadable file
        var unreadableTree = MakeTree("unreadable-tree");
        var unreadable = Path.Combine(unreadableTree, "docker", "test", "fixtures", "passed", "unreadable.txt");
        File.WriteAllText(unreadable, "x");
        File.SetUnixFileMode(unreadable, UnixFileMode.None);
        var copyFailure = Stage(unreadableTree, "production");
        File.SetUnixFileMode(unreadable, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        if (copyFailure.Code != 0 && copyFailure.Output.Contains("runner: source copy failed")) { Require(!copyFailure.Output.Contains("CHECKED:"), "stage ran after source copy failure"); Pass("source copy failure (a real unreadable file) stops stage"); }
        else Skip("source copy failure: this engine let the container read a mode 000 file (bind-mount ownership); code=" + copyFailure.Code);

        // tool compiler failure is visible; AOT default mutant
        var broken = Path.Combine(tmp, "broken-tool");
        Directory.CreateDirectory(broken);
        File.WriteAllText(Path.Combine(broken, "RunnerTools.cs"), Encoding.UTF8.GetString(StaleBinary.Read("runner/tools/RunnerTools.cs")!) + "\nthis is invalid C sharp\n");
        var compile = InContainer(broken, ["dotnet", "run", "/tool/RunnerTools.cs", "--", "sdk-version", "/source/global.json"]);
        Require(compile.Code != 0 && compile.Output.Contains("error CS"), "tool compiler error hidden");
        var aotDefault = Path.Combine(tmp, "aot-default-tool");
        Directory.CreateDirectory(aotDefault);
        File.WriteAllText(Path.Combine(aotDefault, "RunnerTools.cs"), string.Join('\n', Encoding.UTF8.GetString(StaleBinary.Read("runner/tools/RunnerTools.cs")!).Split('\n').Where(l => !l.Contains("PublishAot=false"))));
        var aot = InContainer(aotDefault, ["dotnet", "run", "/tool/RunnerTools.cs", "--", "sdk-version", "/source/global.json"]);
        Require(aot.Code != 0 && aot.Output.Contains("NU1301"), "AOT-default mutant failed for another reason: " + aot.Output);
        Pass("tool compiler failure visible; the offline file-based tool requires its AOT override");

        // SDK mismatch, missing version, missing global.json
        UseRealSolution(tree);
        var globalPath = Path.Combine(tree, "global.json");
        var originalGlobal = File.ReadAllText(Path.Combine(root, "global.json"));
        File.WriteAllText(globalPath, originalGlobal.Replace(PinnedSdk, "10.0.999"));
        var mismatchSdk = Stage(tree, "production");
        Require(mismatchSdk.Code != 0 && mismatchSdk.Output.Contains("runner:"), "SDK mismatch accepted or without runner marker");
        File.WriteAllText(globalPath, "{\"sdk\":{\"rollForward\":\"disable\"}}\n");
        Require(Stage(tree, "production").Output.Contains("runner: global.json missing, malformed or lacks sdk.version"), "missing SDK version accepted");
        File.Delete(globalPath);
        Require(Stage(tree, "production").Output.Contains("runner: global.json missing, malformed or lacks sdk.version"), "missing global.json accepted");
        File.WriteAllText(globalPath, originalGlobal);
        Pass("SDK mismatch, missing SDK version, missing global.json");

        // compile mutant and restored baselines
        var sourceFile = Directory.EnumerateFiles(Path.Combine(tree, "src"), "*.cs", SearchOption.AllDirectories).Where(p => !p.Contains("/obj/") && !p.Contains("/bin/")).OrderBy(p => p, StringComparer.Ordinal).First();
        var originalSource = File.ReadAllText(sourceFile);
        File.AppendAllText(sourceFile, "\nthis is not valid C sharp syntax\n");
        foreach (var stage in new[] { "production", "lint" }) Require(Stage(tree, stage).Code != 0, $"{stage} compile mutant");
        File.WriteAllText(sourceFile, originalSource);
        foreach (var stage in new[] { "production", "lint" }) Require(Stage(tree, stage).Code == 0, $"{stage} restore differs from baseline");
        Pass("compile mutant red on production and lint, restored baselines green");

        // integration mutant and the large-stderr drain
        var verify = Path.Combine(fullTree, "eng", "scripts", "Verify.cs");
        var originalVerify = File.ReadAllText(verify);
        File.WriteAllText(verify, originalVerify.Replace("null:source", "LINQ12-impossible"));
        var integrationMutant = Stage(fullTree, "integration");
        Require(integrationMutant.Code == 1 && integrationMutant.Output.Contains("AssertionError"), "integration mutant");
        File.WriteAllText(verify, originalVerify);
        var hostProgram = Path.Combine(fullTree, "src", "Linq.Lite.Build", "Program.cs");
        var originalHost = File.ReadAllText(hostProgram);
        File.WriteAllText(hostProgram, originalHost.Replace("if (args.Length == 2", "Console.Error.Write(new string('x', 131072));\nif (args.Length == 2"));
        Require(Stage(fullTree, "integration").Code == 0, "large stderr probe");
        File.WriteAllText(hostProgram, originalHost);
        Require(Stage(fullTree, "integration").Code == 0, "integration restore differs from baseline");
        Pass("integration mutant red, restored baseline green, subprocess drains large stderr");

        // colon path
        var colonTree = Path.Combine(tmp, "a:b");
        try
        {
            Directory.CreateDirectory(colonTree);
            var copy = MakeTree("colon-source");
            CopyDirectory(copy, colonTree);
            var colon = Stage(colonTree, "security");
            Require(colon.Code == 0, "colon path security stage: " + colon.Output);
            Pass("colon path security stage");
        }
        catch (IOException) { Skip("colon path: filesystem cannot create directory with colon"); }

        // digest identity survives a decoy tag
        var decoyId = DockerClient.Capture("image", "inspect", "--format", "{{.Id}}", "mcr.microsoft.com/dotnet/sdk:10.0.302").Out.Trim();
        if (decoyId.Length != 0 && decoyId != independent)
        {
            var candidate = "linq-lite-selfcheck-decoy/sdk:" + Guid.NewGuid().ToString("N")[..8];
            Require(DockerClient.Capture("tag", decoyId, candidate).Code == 0, "could not set private decoy tag");
            try
            {
                var retag = Stage(tree, "production");
                Require(retag.Code == 0 && retag.Output.Contains($"IMAGE: ref={Pin.ImageRef} id={independent}"), "decoy changed digest run");
                Require(DockerClient.Capture("tag", decoyId, Pin.ImageRef).Code != 0, "digest tag accepted");
                Pass("digest identity survives decoy tag");
            }
            finally { DockerClient.Capture("rmi", candidate); }
        }
        else Skip("digest identity: no distinct local decoy image");

        var sharedAfter = DockerClient.Capture("image", "inspect", "--format", "{{.Id}}", sharedTag).Out;
        Require(sharedBefore == sharedAfter, "operator SDK tag changed");
        Pass("operator SDK tag unchanged");
    }

    private static void CopyDirectory(string source, string destination)
    {
        foreach (var directory in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories)) Directory.CreateDirectory(Path.Combine(destination, Path.GetRelativePath(source, directory)));
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(destination, Path.GetRelativePath(source, file));
            File.Copy(file, target, true);
            File.SetUnixFileMode(target, File.GetUnixFileMode(file));
        }
    }
}
