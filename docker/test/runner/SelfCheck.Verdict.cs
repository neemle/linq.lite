using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace LinqRunner;

internal static partial class SelfCheck
{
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

    private sealed record TrxShape(string Rows, string Counters, string Storage);

    private sealed record ArmCase(string Name, string? Message, TrxShape Shape, string Console);

    private sealed record TrxCase(string Name, Func<string> Prepare, string? Message, bool PrefixOnly = false);

    private const string FixtureRow = "<UnitTestResult testName=\"Fixture\" outcome=\"Passed\" />";

    private const string FixtureConsole = "Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1\n";

    private const string FixtureCounters = "total=\"1\" executed=\"1\" passed=\"1\" failed=\"0\"";

    private const string ArithmeticArm =
        @"\n[ ]*if \(total != f \+ p \+ skipped\) throw new FormatException\(""console totals mismatch""\);";

    private const string ComparisonArm =
        @"\n[ ]*if \(consolePassed != passed[^\n]*\n[ ]*throw new FormatException\(""console/TRX mismatch""\);";

    private const string AssemblyArm = @"\n[ ]*if \(!assemblyFound\) throw new FormatException\([^\n]*\);";

    private const string SummaryArm = @"\n[ ]*if \(summaries\.Count == 0\) throw new FormatException\([^\n]*\);";

    private const string EntryArm =
        @"\n[ ]*if \(\(File\.GetAttributes\(file\)[^\n]*\n[ ]*throw new FormatException\("
        + @"""TRX entry is a directory or symlink""\);";

    private static readonly TrxShape Coherent = new(FixtureRow, FixtureCounters, "Fixture.dll");

    private static readonly ArmCase[] Arms =
    [
        new("control", null, Coherent, FixtureConsole),
        new("zero tests forged", "executed=0, failed=0",
            new(string.Empty, "total=\"0\" executed=\"0\" passed=\"0\" failed=\"0\"", "Fixture.dll"),
            "Passed!  - Failed: 0, Passed: 0, Skipped: 0, Total: 0\n"),
        new("console arithmetic", "console totals mismatch", Coherent,
            "Passed!  - Failed: 0, Passed: 2, Skipped: 0, Total: 1\n"),
        new("comparison", "console/TRX mismatch",
            new(Repeated(FixtureRow, 5), "total=\"5\" executed=\"5\" passed=\"5\" failed=\"0\"", "Fixture.dll"),
            FixtureConsole),
        new("test assembly", "no TRX test assembly exists in built output", Coherent with { Storage = "missing.dll" },
            FixtureConsole),
        new("passed counter", "missing passed",
            Coherent with { Counters = "total=\"1\" executed=\"1\" failed=\"0\"" }, FixtureConsole),
        new("console summary", "missing console test summary", Coherent, "no summary line here\n"),
    ];

    private static string ArmTrx(ArmCase arm) =>
        $"<TestRun><Results>{arm.Shape.Rows}</Results>"
        + $"<TestDefinitions><UnitTest name=\"Fixture\" storage=\"{arm.Shape.Storage}\" /></TestDefinitions>"
        + $"<ResultSummary outcome=\"Completed\"><Counters {arm.Shape.Counters} /></ResultSummary></TestRun>";

    private static string? RunArm(string tool, ArmCase arm)
    {
        var directory = Path.Combine(tmp, "arm-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "case.trx"), ArmTrx(arm));
        File.WriteAllText(Path.Combine(directory, "assemblies.txt"), "Fixture.dll\n");
        File.WriteAllText(Path.Combine(directory, "console.txt"), arm.Console);
        var (code, output) = InContainer(tool,
            ["dotnet", "run", "/tool/RunnerTools.cs", "--", "trx-verified", "/results", "/results/console.txt"],
            [Core.Mount(directory, "/results", true)]);
        if (arm.Message == null)
            return code == 0 && output.Contains("Executed 1 tests; failed 0.")
                ? null : $"the control was rejected ({code}): {Tail(output)}";
        var expected = "runner: NO-TESTS-EXECUTED or invalid/failing TRX: " + arm.Message;
        return code != 0 && output.Split('\n').Contains(expected) ? null
            : $"expected [{expected}], got exit {code}: {Tail(output)}";
    }

    private static string Edit(string text, string anchor, string replacement)
    {
        var at = text.IndexOf(anchor, StringComparison.Ordinal);
        Require(at >= 0 && text.IndexOf(anchor, at + 1, StringComparison.Ordinal) < 0,
            "checker mutant anchor missing or not unique: " + anchor);
        return text.Remove(at, anchor.Length).Insert(at, replacement);
    }

    private static string Swap(string text, string a, string b) =>
        Edit(Edit(Edit(text, a, "\u0001"), b, a), "\u0001", b);

    private static string DeleteLines(string text, string pattern)
    {
        var match = Regex.Matches(text, pattern);
        Require(match.Count == 1, "checker mutant pattern does not match exactly once: " + pattern);
        return text.Remove(match[0].Index, match[0].Length);
    }

    private static (string Name, string Source, string[] Cases)[] ArmMutants(string source) =>
    [
        ("swap console arithmetic and comparison texts",
            Swap(source, "\"console totals mismatch\"", "\"console/TRX mismatch\""),
            ["console arithmetic", "comparison"]),
        ("swap summary and assembly texts",
            Swap(source, "\"missing console test summary\"", "\"no TRX test assembly exists in built output\""),
            ["console summary", "test assembly"]),
        ("delete the arithmetic arm", DeleteLines(source, ArithmeticArm), ["console arithmetic"]),
        ("delete the comparison arm", DeleteLines(source, ComparisonArm), ["comparison"]),
        ("delete the assembly arm", DeleteLines(source, AssemblyArm), ["test assembly"]),
        ("delete the passed-counter arm",
            Edit(source, "verified ? Count(counters, \"passed\") : count - failures", "count - failures"),
            ["passed counter"]),
        ("delete the summary arm", DeleteLines(source, SummaryArm), ["console summary"]),
    ];

    private enum MutantOutcome { Caught, Survived, CouldNotRun }

    private static MutantOutcome Classify(string? controlFailure, Func<IEnumerable<string?>> caseFailures)
    {
        if (controlFailure != null) return MutantOutcome.CouldNotRun;
        return caseFailures().Any(f => f != null) ? MutantOutcome.Caught : MutantOutcome.Survived;
    }

    private static string MutantDirectory(string prefix, string source)
    {
        var directory = ToolDirectory(prefix + Guid.NewGuid().ToString("N")[..8]);
        File.WriteAllText(Path.Combine(directory, "RunnerTools.cs"), source);
        return directory;
    }

    private static MutantOutcome ArmOutcome(string directory, string[] cases) =>
        Classify(RunArm(directory, Arms[0]),
            () => cases.Select(c => RunArm(directory, Arms.Single(a => a.Name == c))).ToList());

    private static void ArmMutantChecks(string source)
    {
        foreach (var (name, mutated, cases) in ArmMutants(source))
        {
            Require(mutated != source, $"checker mutant [{name}] changed nothing");
            var outcome = ArmOutcome(MutantDirectory("tool-mutant-", mutated), cases);
            Require(outcome == MutantOutcome.Caught,
                $"checker mutant [{name}] was not caught by any arm case: {outcome}");
        }
        var broken = ArmOutcome(MutantDirectory("tool-broken-", source + "\n@@ not C# @@\n"), [Arms[2].Name]);
        Require(broken == MutantOutcome.CouldNotRun, $"a checker that does not compile was reported as {broken}");
    }

    [Case(Slice.Core, 25)]
    private static void MutantClassificationCases()
    {
        Require(Classify("error CS1002", () => ["any"]) == MutantOutcome.CouldNotRun,
            "a control that fails (a checker that does not run) counted as caught");
        Require(Classify(null, () => [null, "rejected"]) == MutantOutcome.Caught, "a rejecting case was not caught");
        Require(Classify(null, () => [null, null]) == MutantOutcome.Survived, "a silent mutant was not reported");
        Pass("checker mutant classification: a control that fails is could-not-run, never caught");
    }

    [Case(Slice.Verdict, 10)]
    private static void ArmChecks()
    {
        var real = ToolDirectory("tool-arms");
        foreach (var arm in Arms)
        {
            var failure = RunArm(real, arm);
            Require(failure == null, $"arm case [{arm.Name}]: {failure}");
        }
        Pass(
            "checker arms, each with its own case and an arm-identifying text (zero tests forged, console arithmetic, "
            + "comparison, test assembly, passed counter, console summary) and a coherent control");
        ArmMutantChecks(File.ReadAllText(Path.Combine(real, "RunnerTools.cs")));
        Pass("checker mutants (two arm-text swaps, deletion of each of the five arms) turn an arm case red");
    }

    private static string TrxDirectory(string name, Action<string> fill)
    {
        var directory = Path.Combine(tmp, "trx-" + name + "-" + Guid.NewGuid().ToString("N")[..6]);
        Directory.CreateDirectory(directory);
        fill(directory);
        return directory;
    }

    private static string Fixture(string name) =>
        TrxDirectory(name,
            d => File.Copy(Path.Combine(root, "docker", "test", "fixtures", name, "result.trx"),
                Path.Combine(d, "result.trx")));

    private static string Passed(string name) => Path.Combine(root, "docker", "test", "fixtures", name, "result.trx");

    private static string Repeated(string text, int times) => string.Concat(Enumerable.Repeat(text, times));

    private static string NestedTrx(string name, int depth, string inner) =>
        TrxDirectory(name, d => File.WriteAllText(Path.Combine(d, name + ".trx"),
            Repeated("<x>", depth) + inner + Repeated("</x>", depth)));

    private static string CounterTrx(string name, int digits) =>
        TrxDirectory(name, d => File.WriteAllText(Path.Combine(d, name + ".trx"),
            $"<TestRun><ResultSummary><Counters executed=\"1{new string('0', digits)}\" failed=\"0\" />"
            + "</ResultSummary></TestRun>"));

    private static string EntryTrx(string name, Action<string> plant) =>
        TrxDirectory(name, d =>
        {
            File.Copy(Passed("passed"), Path.Combine(d, "ok.trx"));
            plant(d);
        });

    private static List<TrxCase> FixtureTrxCases() =>
    [
        new("passed", () => Fixture("passed"), null),
        new("zero", () => Fixture("zero"), "executed=0, failed=0"),
        new("failed", () => Fixture("failed"), "executed=1, failed=1"),
        new("malformed", () => Fixture("malformed"), string.Empty, PrefixOnly: true),
        new("missing", () => TrxDirectory("missing", _ => { }), "no TRX results"),
        new("error counter", () => Fixture("trx-error"), "error counter is nonzero"),
        new("timeout counter", () => Fixture("trx-timeout"), "timeout counter is nonzero"),
        new("aborted counter", () => Fixture("trx-aborted"), "aborted counter is nonzero"),
        new("notExecuted counter", () => Fixture("trx-notexecuted"), "notExecuted counter is nonzero"),
    ];

    private static List<TrxCase> ShapedTrxCases() =>
    [
        new("directory named *.trx",
            () => EntryTrx("directory", d => Directory.CreateDirectory(Path.Combine(d, "x.trx"))),
            "TRX entry is a directory or symlink"),
        new("symlink named *.trx",
            () => EntryTrx("symlink", d => File.CreateSymbolicLink(Path.Combine(d, "link.trx"), "ok.trx")),
            "TRX entry is a directory or symlink"),
        new("deep nesting", () => NestedTrx("deep", 2000, string.Empty), "TRX nesting exceeds 64 levels"),
        new("moderate nesting (control)",
            () => NestedTrx("moderate", 10, File.ReadAllText(Passed("passed"))), null),
        new("counter of thousands of digits", () => CounterTrx("long", 5000), "counter too long"),
        new("long but bounded counter (control)", () => CounterTrx("bounded", 100), null),
    ];

    private static List<TrxCase> TrxCases() => [.. FixtureTrxCases(), .. ShapedTrxCases()];

    private static string? RunTrx(string tool, TrxCase trx)
    {
        var (code, output) = InContainer(tool, ["dotnet", "run", "/tool/RunnerTools.cs", "--", "trx", "/results"],
            [Core.Mount(trx.Prepare(), "/results", true)]);
        if (trx.Message == null)
            return code == 0 && Regex.IsMatch(output, @"Executed \d+ tests; failed 0\.")
                ? null : $"the control was rejected ({code}): {Tail(output)}";
        var expected = "runner: NO-TESTS-EXECUTED or invalid/failing TRX: " + trx.Message;
        var matched = output.Split('\n')
            .Any(l => trx.PrefixOnly ? l.StartsWith(expected, StringComparison.Ordinal) : l == expected);
        return code != 0 && matched ? null : $"expected [{expected}], got exit {code}: {Tail(output)}";
    }

    private static List<(string Name, string Source, string[] Cases)> TrxMutants(string source)
    {
        var mutants = new List<(string Name, string Source, string[] Cases)>
        {
            ("accept a directory or symlink named *.trx", DeleteLines(source, EntryArm),
                ["directory named *.trx", "symlink named *.trx"]),
            ("drop the depth bound", Edit(source, "depthReader.Depth > 64", "depthReader.Depth > 640000"),
                ["deep nesting"]),
            ("drop the counter length bound", Edit(source, "value.Length > 4300", "value.Length > 4300000"),
                ["counter of thousands of digits"]),
            ("accept zero executed tests", Edit(source, "executed == 0 || failed != 0", "failed != 0"), ["zero"]),
            ("accept failed tests", Edit(source, "executed == 0 || failed != 0", "executed == 0"), ["failed"]),
        };
        foreach (var counter in new[] { "error", "timeout", "aborted", "notExecuted" })
            mutants.Add(($"ignore the {counter} counter",
                Edit(source, "\"" + counter + "\"", "\"" + counter + "Ignored\""), [counter + " counter"]));
        return mutants;
    }

    private static MutantOutcome TrxOutcome(string directory, string[] cases) =>
        Classify(RunTrx(directory, TrxCases().Single(t => t.Name == "passed")),
            () => cases.Select(c => RunTrx(directory, TrxCases().Single(t => t.Name == c))).ToList());

    private static void TrxMutantChecks(string source)
    {
        foreach (var (name, mutated, cases) in TrxMutants(source))
        {
            Require(mutated != source, $"checker mutant [{name}] changed nothing");
            var outcome = TrxOutcome(MutantDirectory("tool-trx-mutant-", mutated), cases);
            Require(outcome == MutantOutcome.Caught,
                $"checker mutant [{name}] was not caught by any TRX case: {outcome}");
        }
        var broken = TrxOutcome(MutantDirectory("tool-trx-broken-", source + "\n@@ not C# @@\n"), ["zero"]);
        Require(broken == MutantOutcome.CouldNotRun, $"a checker that does not compile was reported as {broken}");
    }

    [Case(Slice.Verdict, 20)]
    private static void TrxChecks()
    {
        var real = ToolDirectory("tool-trx");
        foreach (var trx in TrxCases())
        {
            var failure = RunTrx(real, trx);
            Require(failure == null, $"TRX case [{trx.Name}]: {failure}");
        }
        Pass(
            "TRX fixture matrix with the reason of each rejection (zero, failed, malformed, missing, "
            + "error/timeout/aborted/notExecuted counters, directory and symlink entries, nesting, counter length) and "
            + "accepting controls");
        TrxMutantChecks(File.ReadAllText(Path.Combine(real, "RunnerTools.cs")));
        Pass(
            "TRX checker mutants (directory or symlink accepted, depth bound dropped, counter bound dropped, zero or "
            + "failed tests accepted, each of the four counters ignored) turn a TRX case red");
    }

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
}
