using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LinqRunner;

// LINQ-97: the NativeAOT demo and the measurements (replaces the LINQ-24 apt-based image and its operator-only commands). All three commands build the targets of
// docker/aot/Dockerfile, so this file is the only runner code that may run `docker build` and the only one that gives a container network access (the build stages pull
// the base image and restore the ILCompiler packs; every container that RUNS the demo is `--network none --read-only` from a FROM scratch image).
//   aot-demo       negative control (an AOT-unsafe program must not publish), then the library and plain demo images: both run, the outputs are equal, the binary is one static file
//   bench          the demo's benchmark in both images (plus instruction counts), a Markdown report, the job summary, and the failing allocation gate
//   bench-publish  bench, then the report is committed to the `benchmarks` branch; only for a push to main (the job holds the only write permission of the workflow)
internal static class Aot
{
    internal const string LibraryImage = "linq-lite-demo-lib";
    internal const string PlainImage = "linq-lite-demo-baseline";
    internal const string MeasureImage = "linq-lite-demo-instr";
    internal const string ReportImage = "linq-lite-demo-report";
    private const string BinaryPath = "/linq-lite-demo";

    internal static readonly string[] RunIsolation =
        ["--network", "none", "--read-only", "--cap-drop", "ALL", "--security-opt", "no-new-privileges", "--pids-limit", "256", "--memory", "2g"];

    // musl, because a glibc executable cannot be linked statically by the NativeAOT toolchain; the identifier is the architecture of the docker host.
    internal static string? Rid() => RuntimeInformation.OSArchitecture switch { Architecture.X64 => "linux-musl-x64", Architecture.Arm64 => "linux-musl-arm64", _ => null };

    private static (int Code, string Output) Build(string root, string target, string? tag, string rid)
    {
        var argv = new List<string> { "build", "--progress=plain", "--file", Path.Combine(root, "docker", "aot", "Dockerfile"), "--target", target, "--build-arg", "RID=" + rid };
        if (tag != null) { argv.Add("--tag"); argv.Add(tag); }
        argv.Add(root);
        return DockerClient.Run(argv);
    }

    private static (int Code, string Out, string Error) RunImage(string image, bool isolated, params string[] arguments)
    {
        var argv = new List<string> { "run", "--rm" };
        if (isolated) argv.AddRange(RunIsolation); else argv.AddRange(["--network", "none", "--cap-drop", "ALL", "--security-opt", "no-new-privileges", "--pids-limit", "256", "--memory", "2g"]);
        argv.Add(image);
        argv.AddRange(arguments);
        return DockerClient.Capture(argv.ToArray());
    }

    // The negative control: the Dockerfile target `negative` publishes a program that builds a generic type from a runtime type; it must fail with IL3050, otherwise the proof proves nothing.
    internal static string? NegativeControl(int code, string output) =>
        code == 0 ? "the AOT-unsafe negative control was accepted: the publish must fail (IL3050)" :
        output.Contains("IL3050", StringComparison.Ordinal) ? null : "the negative control failed, but not with IL3050 (another failure hides the check)";

    private static bool Prepare(out string rid)
    {
        rid = Rid() ?? string.Empty;
        if (rid.Length == 0) { Console.Error.WriteLine("runner: unsupported docker host architecture for the NativeAOT demo"); return false; }
        if (DockerClient.Capture("info").Code != 0) { Console.Error.WriteLine("runner: Docker daemon unavailable"); return false; }
        return true;
    }

    private static long? InspectNumber(string image, string format)
    {
        var inspect = DockerClient.Capture("image", "inspect", "--format", format, image);
        return inspect.Code == 0 && long.TryParse(inspect.Out.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    // The one file of an image, copied out of a container that is created and never started.
    private static byte[]? ExtractBinary(string image) => ExtractFile(image, BinaryPath);

    private static byte[]? ExtractFile(string image, string path)
    {
        var create = DockerClient.Capture("create", image, path); // the path is only the command of a container that is never started (an image with no entrypoint needs one to be created)
        var id = create.Out.Trim();
        if (create.Code != 0 || id.Length == 0) return null;
        var file = Path.Combine(Cli.TempBase(), "linq-aot-bin." + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            var copy = DockerClient.Capture("cp", id + ":" + path, file);
            return copy.Code == 0 && File.Exists(file) ? File.ReadAllBytes(file) : null;
        }
        finally
        {
            DockerClient.Capture("rm", id);
            try { File.Delete(file); } catch (Exception) { }
        }
    }

    internal static int Demo(string root)
    {
        if (!Prepare(out var rid)) return 1;
        Console.WriteLine("AOT-DEMO: runtime identifier " + rid);
        var negative = Build(root, "negative", null, rid);
        if (NegativeControl(negative.Code, negative.Output) is { } controlFailure) { Console.Error.WriteLine("runner: " + controlFailure); return 1; }
        Console.WriteLine("AOT-DEMO: negative control failed to publish with IL3050 as required");
        foreach (var (target, image) in new[] { ("lib", LibraryImage), ("baseline", PlainImage) })
            if (Build(root, target, image, rid).Code != 0) { Console.Error.WriteLine($"runner: the {target} image did not build"); return 1; }
        var library = RunImage(LibraryImage, true);
        var plain = RunImage(PlainImage, true);
        if (library.Code != 0 || plain.Code != 0) { Console.Error.WriteLine($"runner: the demo container failed (library exit {library.Code}, plain exit {plain.Code}): {library.Error}{plain.Error}"); return 1; }
        Console.Write(library.Out);
        if (library.Out != plain.Out || library.Out.Length == 0) { Console.Error.WriteLine("runner: the library demo output differs from the plain build's output (or is empty)\n--- plain ---\n" + plain.Out); return 1; }
        Console.WriteLine($"AOT-DEMO: the library image and the plain image print the same {library.Out.Split('\n').Length - 1} lines");
        foreach (var (name, image) in new[] { ("library", LibraryImage), ("plain", PlainImage) })
        {
            var binary = ExtractBinary(image);
            if (binary == null) { Console.Error.WriteLine($"runner: cannot extract the binary of the {name} image"); return 1; }
            var (isStatic, detail) = Elf.Check(binary);
            var layers = InspectNumber(image, "{{len .RootFS.Layers}}");
            Console.WriteLine($"AOT-DEMO: {name} image {InspectNumber(image, "{{.Size}}")} bytes, binary {binary.Length} bytes, layers {layers}, ELF: {detail}");
            if (!isStatic) { Console.Error.WriteLine($"runner: the {name} binary is not one static file: {detail}"); return 1; }
            if (layers != 1) { Console.Error.WriteLine($"runner: the {name} image must hold exactly one layer (the single file), found {layers}"); return 1; }
        }
        Console.WriteLine("AOT-DEMO: PASS (static native binary, FROM scratch, output equal to the plain build)");
        return 0;
    }

    // ---- measurements --------------------------------------------------------------------------------------------------------------------------------------------------------

    private static readonly Regex Collected = new(@"Collected\s*:\s*(\d+)", RegexOptions.Compiled);

    private static string FirstLine(string text) => text.Split('\n').Select(l => l.Trim()).LastOrDefault(l => l.Length != 0) ?? string.Empty;

    // Dynamic instruction counts: callgrind counts every instruction of the whole process, so each workload is run twice (few and more iterations) and the difference is divided by the extra operations. The process itself is not
    // perfectly repeatable (a collection, a tiering decision or a lazily initialised type can shift a few dozen instructions from one run to the next), so for a workload that costs next to nothing per call the difference of
    // two short runs can come out slightly below zero (chunk-count, answered from the length, read -3). Such a workload is measured again over many more calls, where that fixed noise is divided by a thousand; a reading that is
    // still not above zero but lies within the noise floor is reported as 1 (the least a call can cost, never zero) with the raw reading kept in the report; a reading below the floor stays negative and fails the gate, as do a
    // missing, zero (planted) or non-finite figure. The figure is never made up for a run that failed.
    internal const int NoiseFloor = 50;
    internal const int CheapPerCall = 500;

    // The per-call figure of two totals and its raw reading: the raw difference over the extra calls, clamped to 1 when it is zero or negative but within the noise floor.
    internal static (double Value, double Raw) PerCall(long fewTotal, long moreTotal, int fewCalls, int moreCalls)
    {
        var raw = (moreTotal - fewTotal) / (double)(moreCalls - fewCalls);
        return (raw <= 0 && raw >= -NoiseFloor ? 1 : raw, raw);
    }

    // The profile of one workload on one binary: the instructions that one extra operation executes and how often (Instr.cs), or the reason there is none. Fail soft: a missing profile never fails a gate, the report says why.
    internal sealed record Hotness(Dictionary<ulong, double>? PerOperation, string Reason);

    private static Bench.Counts Dynamic(BenchRun library, Dictionary<(string Binary, string Workload), Hotness> hotness)
    {
        var libraryCounts = new Dictionary<string, double>(); var plainCounts = new Dictionary<string, double>();
        var failures = new List<string>(); var readings = new List<string>();
        // A workload whose run fails is a failure of that workload (named, with the image and the tool's last line); the counts already collected stay, and the other workloads are still measured.
        foreach (var row in library.Rows)
            foreach (var (binary, into) in new[] { ("/measure/lib", libraryCounts), ("/measure/baseline", plainCounts) })
            {
                var figure = Measure(row.Name, binary, 2, 12, failures);
                if (figure is { Raw: < CheapPerCall })
                {
                    var again = Measure(row.Name, binary, 12, 1012, failures);
                    if (again != null) figure = again;
                }
                if (figure is not { } measured) continue;
                into[row.Name] = measured.Value;
                hotness[(binary, row.Name)] = new Hotness(measured.PerOperation, measured.Reason);
                if (measured.Value != measured.Raw) readings.Add($"{row.Name} ({(binary == "/measure/lib" ? "library" : "plain")}): raw reading {measured.Raw.ToString("F2", CultureInfo.InvariantCulture)} Ir/op, within the noise floor of {NoiseFloor}, reported as {measured.Value.ToString("F0", CultureInfo.InvariantCulture)}");
            }
        return new Bench.Counts(failures.Count == 0 ? "measured (deterministic)" : $"incomplete: {failures.Count} failed run(s), see the evidence gate", libraryCounts, plainCounts, failures, readings);
    }

    // callgrind on one workload: the totals come from its own summary, the profile per instruction address from a file it writes inside the container, copied out before the container is removed (the container is
    // network-less and capability-less as every container of the measurement image).
    private static (int Code, string Text, string? Profile) RunCallgrind(string binary, string workload, int iterations)
    {
        var name = "linq-callgrind-" + Guid.NewGuid().ToString("N")[..12];
        var run = DockerClient.Capture("run", "--name", name, "--network", "none", "--cap-drop", "ALL", "--security-opt", "no-new-privileges", "--pids-limit", "256", "--memory", "2g", MeasureImage,
            "valgrind", "--tool=callgrind", "--dump-instr=yes", "--dump-line=no", "--callgrind-out-file=/tmp/callgrind.out", binary, "instr", workload, iterations.ToString(CultureInfo.InvariantCulture));
        string? profile = null;
        var file = Path.Combine(Cli.TempBase(), "linq-callgrind." + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            if (run.Code == 0 && DockerClient.Capture("cp", name + ":/tmp/callgrind.out", file).Code == 0 && File.Exists(file) && new FileInfo(file).Length <= 256L * 1024 * 1024) profile = File.ReadAllText(file);
        }
        finally
        {
            DockerClient.Capture("rm", "-f", name);
            try { File.Delete(file); } catch (Exception) { }
        }
        return (run.Code, run.Error + run.Out, profile);
    }

    private static (double Value, double Raw, Dictionary<ulong, double>? PerOperation, string Reason)? Measure(string workload, string binary, int few, int more, List<string> failures)
    {
        var totals = new long[2];
        var profiles = new Instr.Profile?[2];
        var reason = string.Empty;
        for (var run = 0; run < 2; run++)
        {
            var iterations = run == 0 ? few : more;
            var result = RunCallgrind(binary, workload, iterations);
            var match = Collected.Match(result.Text);
            if (result.Code != 0 || !match.Success)
            {
                failures.Add($"{workload}: callgrind failed on {binary} with {iterations} iterations (exit {result.Code}): {FirstLine(result.Text)}");
                return null;
            }
            totals[run] = long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            if (result.Profile == null) { reason = "the callgrind output file could not be copied out of the container"; continue; }
            var (profile, error) = Instr.ParseProfile(result.Profile);
            profiles[run] = profile;
            if (profile == null) reason = "the callgrind profile was refused: " + error;
        }
        var (value, raw) = PerCall(totals[0], totals[1], few, more);
        var perOperation = profiles[0] != null && profiles[1] != null ? Instr.PerOperation(profiles[0]!, profiles[1]!, few, more) : null;
        return (value, raw, perOperation, reason);
    }

    // Static counts: the symbols of the debug file and the disassembly of the stripped binary; an instruction belongs to the symbol whose range holds its address.
    internal static (long Instructions, int Symbols, List<(string Name, long Instructions)> PerSymbol) CountInstructions(string symbolTable, string disassembly, Func<string, bool> select)
    {
        var ranges = new List<(ulong Start, ulong End, string Name)>();
        foreach (var line in symbolTable.Split('\n'))
        {
            var fields = line.Split(' ', 4, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length < 4 || fields[2] is not ("t" or "T") || !select(fields[3].Trim())) continue;
            if (ulong.TryParse(fields[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var start) && ulong.TryParse(fields[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var size) && size != 0)
                ranges.Add((start, start + size, fields[3].Trim()));
        }
        ranges.Sort((a, b) => a.Start.CompareTo(b.Start));
        var per = new long[ranges.Count];
        foreach (var line in disassembly.Split('\n'))
        {
            var colon = line.IndexOf(":\t", StringComparison.Ordinal);
            if (colon <= 0 || !ulong.TryParse(line.AsSpan(0, colon).Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var address)) continue;
            int low = 0, high = ranges.Count - 1;
            while (low <= high)
            {
                var middle = (low + high) / 2;
                if (address < ranges[middle].Start) high = middle - 1;
                else if (address >= ranges[middle].End) low = middle + 1;
                else { per[middle]++; break; }
            }
        }
        return (per.Sum(), ranges.Count, ranges.Select((r, i) => (r.Name, per[i])).Where(x => x.Item2 != 0).ToList());
    }

    // The symbols of the generated query helpers and of the support types the rewriter emits (LinqLiteGenerated, LinqLiteGroup, LinqLiteGrouping, LinqLiteLookup, LinqLiteArrayBuilder); never the demo's own code, whose
    // namespace and type names start with LinqLiteDemo.
    internal static bool IsGeneratedSymbol(string name) => Regex.IsMatch(name, @"(?<![A-Za-z0-9])LinqLite(Generated|Grouping|Group|Lookup|ArrayBuilder)(?![A-Za-z])");

    // The symbol tables (the debug files) and the disassembly (the stripped binaries) of both builds, read once: the static counts and the machine-code section use the same texts.
    internal sealed record BinaryTexts(string LibraryNm, string PlainNm, string LibraryCode, string PlainCode);

    private static BinaryTexts? ReadBinaries()
    {
        string Tool(string binary, params string[] tool)
        {
            var result = RunImage(MeasureImage, false, tool.Concat([binary]).ToArray());
            return result.Code == 0 ? result.Out : string.Empty;
        }
        var texts = new BinaryTexts(Tool("/measure/lib.dbg", "nm", "-S", "-n", "--defined-only"), Tool("/measure/baseline.dbg", "nm", "-S", "-n", "--defined-only"),
            Tool("/measure/lib", "objdump", "-d", "--no-show-raw-insn"), Tool("/measure/baseline", "objdump", "-d", "--no-show-raw-insn"));
        return texts.LibraryNm.Length == 0 || texts.PlainNm.Length == 0 || texts.LibraryCode.Length == 0 || texts.PlainCode.Length == 0 ? null : texts;
    }

    private static Bench.StaticCounts Static(BinaryTexts? texts)
    {
        if (texts == null) return new Bench.StaticCounts("unavailable: nm or objdump could not read the binaries", 0, 0, 0, 0, []);
        var lib = CountInstructions(texts.LibraryNm, texts.LibraryCode, IsGeneratedSymbol);
        var bcl = CountInstructions(texts.PlainNm, texts.PlainCode, name => name.Contains("System_Linq_", StringComparison.Ordinal));
        return new Bench.StaticCounts("measured", lib.Instructions, lib.Symbols, bcl.Instructions, bcl.Symbols, lib.PerSymbol.OrderByDescending(x => x.Instructions).Take(40).ToList());
    }

    // LINQ-98: the hot code of every workload in both builds (Instr.cs). Fail soft in every step: a missing text or profile is a stated reason in the report, never a failure of a gate.
    private static string MachineCode(BenchRun library, BinaryTexts? texts, Dictionary<(string Binary, string Workload), Hotness> hotness, IReadOnlyDictionary<string, Bench.SiteStatus>? statuses)
    {
        if (texts == null) return Instr.Section([], "unavailable: nm or objdump could not read the binaries");
        var librarySymbols = Instr.ParseSymbols(texts.LibraryNm);
        var plainSymbols = Instr.ParseSymbols(texts.PlainNm);
        var libraryStarts = Instr.InstructionAddresses(texts.LibraryCode);
        var plainStarts = Instr.InstructionAddresses(texts.PlainCode);
        var rows = new List<Instr.Row>();
        Instr.Side Side(string binary, string workload, IReadOnlyList<Instr.Symbol> symbols, string code, ulong[] starts) =>
            hotness.TryGetValue((binary, workload), out var h) ? (h.PerOperation == null ? Instr.Unavailable(h.Reason.Length == 0 ? "no profile" : h.Reason) : Instr.Analyze(h.PerOperation, symbols, code, starts)) : Instr.Unavailable("the workload was not measured");
        foreach (var row in library.Rows)
        {
            var status = statuses != null && statuses.TryGetValue(row.Name, out var s) ? s.Status : "unknown";
            rows.Add(new Instr.Row(row.Name, status, Side("/measure/lib", row.Name, librarySymbols, texts.LibraryCode, libraryStarts), Side("/measure/baseline", row.Name, plainSymbols, texts.PlainCode, plainStarts)));
        }
        var usable = rows.Count(r => r.Library.Available && r.Plain.Available);
        return Instr.Section(rows, usable == rows.Count ? "measured for every workload" : $"measured for {usable} of {rows.Count} workloads (the others are marked in the tables)");
    }

    private static string Facts(string key, string fallback = "unknown") => Environment.GetEnvironmentVariable(key) is { Length: > 0 } value ? value : fallback;

    private static string CpuModel()
    {
        try { return File.ReadLines("/proc/cpuinfo").FirstOrDefault(l => l.StartsWith("model name", StringComparison.Ordinal))?.Split(':', 2)[1].Trim() ?? "unknown"; }
        catch (Exception) { return "unknown"; }
    }

    // The last published report, for the change section: a file named artifacts/bench/previous.md if one is there (a local comparison), otherwise, inside GitHub Actions, latest.md of the `benchmarks` branch of the repository
    // itself (a public repository: the fetch needs no credentials). Nothing is guessed: no report is no delta.
    private static string? PreviousReport(string root)
    {
        try
        {
            var inActions = Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true";
            // A local comparison file is for a local run only: inside GitHub Actions a file of the checked-out tree must never stand in for the published report.
            var local = Path.Combine(root, "artifacts", "bench", "previous.md");
            if (!inActions && File.Exists(local)) return File.ReadAllText(local);
            var repository = Environment.GetEnvironmentVariable("GITHUB_REPOSITORY") ?? string.Empty;
            if (!inActions || !Regex.IsMatch(repository, @"^[A-Za-z0-9._-]+/[A-Za-z0-9._-]+$")) return null;
            var directory = Path.Combine(Cli.TempBase(), "linq-bench-previous." + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(directory);
            try
            {
                if (Git(directory, "init", "-q").Code != 0) return null;
                if (Git(directory, "fetch", "-q", "--depth", "1", $"https://github.com/{repository}.git", "benchmarks").Code != 0) return null;
                var shown = Git(directory, "show", "FETCH_HEAD:latest.md");
                return shown.Code == 0 ? shown.Out : null;
            }
            finally { try { Directory.Delete(directory, true); } catch (Exception) { } }
        }
        catch (Exception) { return null; }
    }

    // Measures both images. Returns the Markdown report and whether the gate passed; the process exit code is decided by the caller.
    internal static (int Code, string Report) Measure(string root)
    {
        if (!Prepare(out var rid)) return (1, string.Empty);
        foreach (var (target, image) in new[] { ("lib", LibraryImage), ("baseline", PlainImage) })
            if (Build(root, target, image, rid).Code != 0) { Console.Error.WriteLine($"runner: the {target} image did not build"); return (1, string.Empty); }
        // PERFMON: the narrowest capability that lets the binary open hardware counters when the VM exposes them; the container is still network-less and read-only.
        string[] BenchArgv(string image) => ["run", "--rm", .. RunIsolation, "--cap-add", "PERFMON", image, "bench"];
        var libraryRuns = new List<BenchRun>(); var plainRuns = new List<BenchRun>();
        // Interleaved (library, plain, library, plain): a slow minute of the shared host hits both builds.
        for (var pass = 0; pass < 2; pass++)
            foreach (var (image, runs) in new[] { (LibraryImage, libraryRuns), (PlainImage, plainRuns) })
            {
                var result = DockerClient.Capture(BenchArgv(image));
                var parsed = result.Code == 0 ? Bench.Parse(result.Out, out var error) : null;
                if (parsed == null) { Console.Error.WriteLine($"runner: the benchmark of {image} failed (exit {result.Code}): {FirstLine(result.Error + result.Out)}"); return (1, string.Empty); }
                runs.Add(parsed);
            }
        var library = Bench.Merge(libraryRuns); var plain = Bench.Merge(plainRuns);
        var failures = Bench.Gate(library, plain);
        // Evidence that decides the verdict is required, not optional: the build status of every workload (read from the report of the library build, independent of valgrind) and the instruction counts of both
        // builds (valgrind in the measurement image). Only the static disassembly is optional. A piece of evidence that is missing is a failure of the evidence gate, never a pass.
        string? statusError = null;
        Dictionary<string, Bench.SiteStatus>? statuses = null;
        if (Build(root, "report", ReportImage, rid).Code != 0) statusError = "the report image did not build: the build status of every workload is required evidence";
        else
        {
            var reportBytes = ExtractFile(ReportImage, "/report.json");
            try { statuses = reportBytes == null ? null : Bench.Statuses(File.ReadAllText(Path.Combine(root, "samples", "LinqLiteDemo", "Program.cs")), Encoding.UTF8.GetString(reportBytes)); }
            catch (Exception e) when (e is JsonException or IOException) { statusError = "the build report of the library image could not be read: " + e.Message; }
            if (reportBytes == null && statusError == null) statusError = "the build report could not be copied out of the report image";
        }
        var instrumented = Build(root, "instr", MeasureImage, rid).Code == 0;
        var hotness = new Dictionary<(string Binary, string Workload), Hotness>();
        var dynamic = instrumented ? Dynamic(library, hotness) : new Bench.Counts("unavailable: the measurement image did not build", new Dictionary<string, double>(), new Dictionary<string, double>());
        var texts = instrumented ? ReadBinaries() : null;
        var stat = instrumented ? Static(texts) : new Bench.StaticCounts("unavailable: the measurement image did not build", 0, 0, 0, 0, []);
        var evidence = Bench.Evidence(library, statuses, statusError, instrumented, dynamic);
        var facts = new Dictionary<string, string>
        {
            ["commit"] = Facts("GITHUB_SHA"), ["run"] = Facts("GITHUB_RUN_ID") + " (attempt " + Facts("GITHUB_RUN_ATTEMPT", "1") + ")", ["event"] = Facts("GITHUB_EVENT_NAME") + " " + Facts("GITHUB_REF"),
            ["date (UTC)"] = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), ["runner"] = Facts("RUNNER_OS") + " " + Facts("RUNNER_ARCH") + ", image " + Facts("ImageOS") + " " + Facts("ImageVersion"),
            ["cpu"] = CpuModel() + ", " + Environment.ProcessorCount.ToString(CultureInfo.InvariantCulture) + " logical processors", ["docker host architecture"] = RuntimeInformation.OSArchitecture.ToString(), ["runtime identifier"] = rid,
        };
        var previousText = PreviousReport(root);
        var report = Bench.Report(library, plain, dynamic, stat, facts, failures, statuses, evidence, previousText == null ? null : Bench.ParsePrevious(previousText), previousRequested: true);
        string machine;
        try { machine = instrumented ? MachineCode(library, texts, hotness, statuses) : Instr.Section([], "unavailable: the measurement image did not build"); }
        catch (Exception e) when (e is IOException or FormatException or InvalidOperationException or KeyNotFoundException or ArgumentException or OutOfMemoryException) { machine = Instr.Section([], "unavailable: the analysis stopped (" + e.GetType().Name + ")"); }
        report = report.TrimEnd('\n') + "\n\n" + machine;
        Console.WriteLine(report);
        var summary = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
        if (!string.IsNullOrEmpty(summary) && Path.IsPathRooted(summary))
        {
            try { File.AppendAllText(summary, report + "\n"); } catch (Exception e) { Console.Error.WriteLine("runner: cannot write the job summary: " + e.Message); }
        }
        var directory = Path.Combine(root, "artifacts", "bench");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "latest.md"), report);
        foreach (var failure in failures.Concat(evidence)) Console.Error.WriteLine("runner: " + failure);
        return (failures.Count == 0 && evidence.Count == 0 ? 0 : 1, report);
    }

    // ---- the persistent report ----------------------------------------------------------------------------------------------------------------------------------------------

    // The only write the workflow does: only for a push to main of the repository itself, in the job that holds `contents: write`. The check is repeated here so a mistake in the workflow file cannot widen it.
    internal static string? PublishRefusal(Func<string, string?> environment)
    {
        if (environment("GITHUB_ACTIONS") != "true") return "not running in GitHub Actions";
        if (environment("GITHUB_EVENT_NAME") != "push") return "only a push event publishes (event: " + (environment("GITHUB_EVENT_NAME") ?? "none") + ")";
        if (environment("GITHUB_REF") != "refs/heads/main") return "only the main branch publishes (ref: " + (environment("GITHUB_REF") ?? "none") + ")";
        if (string.IsNullOrEmpty(environment("GITHUB_SHA")) || string.IsNullOrEmpty(environment("GITHUB_RUN_ID"))) return "the commit or the run id is missing";
        return null;
    }

    private static (int Code, string Out, string Error) Git(string directory, params string[] argv)
    {
        var start = new ProcessStartInfo("git") { UseShellExecute = false, WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true };
        start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        foreach (var arg in argv) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        process.StandardInput.Close();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        return (process.ExitCode, stdout.Result, stderr.Result);
    }

    internal static int Publish(string root)
    {
        if (PublishRefusal(Environment.GetEnvironmentVariable) is { } refusal) { Console.Error.WriteLine("runner: bench-publish refused: " + refusal); return 1; }
        var (code, report) = Measure(root);
        if (code != 0) { Console.Error.WriteLine("runner: the report is not published: the measurement or its gate failed"); return code; }
        var sha = Environment.GetEnvironmentVariable("GITHUB_SHA")![..Math.Min(12, Environment.GetEnvironmentVariable("GITHUB_SHA")!.Length)];
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var worktree = Path.Combine(Cli.TempBase(), "linq-bench-publish." + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            for (var attempt = 1; attempt <= 3; attempt++)
            {
                var fetched = Git(root, "fetch", "--no-tags", "--depth=1", "origin", "+refs/heads/benchmarks:refs/remotes/origin/benchmarks").Code == 0;
                if (Directory.Exists(worktree)) { Git(root, "worktree", "remove", "--force", worktree); if (Directory.Exists(worktree)) Directory.Delete(worktree, true); }
                var added = fetched ? Git(root, "worktree", "add", "--detach", worktree, "refs/remotes/origin/benchmarks") : Git(root, "worktree", "add", "--detach", worktree, "HEAD");
                if (added.Code != 0) { Console.Error.WriteLine("runner: cannot create the worktree: " + added.Error); return 1; }
                if (!fetched)
                {
                    // The first publication: a branch with no history in common with the code.
                    if (Git(worktree, "checkout", "--orphan", "benchmarks-new").Code != 0 || Git(worktree, "rm", "-r", "-f", "-q", ".").Code != 0) { Console.Error.WriteLine("runner: cannot start the orphan branch"); return 1; }
                }
                Directory.CreateDirectory(Path.Combine(worktree, "history"));
                File.WriteAllText(Path.Combine(worktree, "latest.md"), report);
                // The documents the gate generated (conformance matrix, corpus status report) are informational and sit beside the report; a missing one is said, never invented.
                foreach (var name in new[] { "spec-conformance.md", "corpus-status.md" })
                {
                    var source = new FileInfo(Path.Combine(root, "artifacts", "spec", name));
                    if (source.Exists && source.LinkTarget == null && source.Length is > 0 and <= 16 * 1024 * 1024) File.WriteAllBytes(Path.Combine(worktree, name), File.ReadAllBytes(source.FullName));
                    else Console.Error.WriteLine($"runner: {name} was not downloaded and is not published this time");
                }
                File.WriteAllText(Path.Combine(worktree, "history", stamp + "-" + sha + ".md"), report);
                File.WriteAllText(Path.Combine(worktree, "README.md"), "# Linq.Lite benchmark reports\n\nGenerated by the `benchmark-publish` job of `.github/workflows/ci.yml` for every push to `main`; nothing else writes to this branch.\n`latest.md` is the newest report, `history/` keeps one file per run (UTC time and commit).\n`spec-conformance.md` (the generated conformance matrix) and `corpus-status.md` (the status of every corpus site) come from the same run; they are informational and nothing compares them with a committed copy.\n");
                var identity = new[] { "-c", "user.name=github-actions[bot]", "-c", "user.email=41898282+github-actions[bot]@users.noreply.github.com" };
                if (Git(worktree, [.. identity, "add", "-A"]).Code != 0) return 1;
                var commit = Git(worktree, [.. identity, "commit", "-q", "-m", $"Benchmarks for {sha} (run {Environment.GetEnvironmentVariable("GITHUB_RUN_ID")})"]);
                if (commit.Code != 0) { Console.Error.WriteLine("runner: commit failed: " + commit.Error + commit.Out); return 1; }
                var push = Git(worktree, "push", "origin", "HEAD:refs/heads/benchmarks");
                if (push.Code == 0) { Console.WriteLine($"BENCH-PUBLISH: pushed {stamp}-{sha}.md to branch benchmarks (latest.md updated)"); return 0; }
                Console.Error.WriteLine($"runner: push attempt {attempt} failed: {push.Error}");
            }
            return 1;
        }
        finally
        {
            Git(root, "worktree", "remove", "--force", worktree);
            try { if (Directory.Exists(worktree)) Directory.Delete(worktree, true); } catch (Exception) { }
        }
    }
}
