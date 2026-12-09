using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace LinqRunner;

// The self-check, part: argument validation, daemon and pull policy, the docker stand-in log, decoys, root discovery and the stale-binary regression (engine-free). A leaf adds its cases in a partial file of its own and marks each entry method [Case(slice, order)] (SelfCheck.cs).
internal static partial class SelfCheck
{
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

        EntryCases();
        TamperStructureChecks();
        AotChecks();
        SignalChecks();
        StaticScans();
        ReadmeAndBootstrapChecks();
        TripwireChecks();
        WorkflowChecks();
        RestoreChecks();
        InstrChecks();
    }

    // ---- entry cases (LINQ-71, LINQ-90): everything here needs only the built binary and the docker stand-in ---------------------------------

    private static bool HasRunnerLine(string output) => output.Split('\n').Any(l => l.StartsWith("runner:", StringComparison.Ordinal));

    // A checkout of just what the runner needs to start (its own sources, which the stale check compares) plus a copy of the binary.
    private static string MakeLightTree(string name)
    {
        var tree = Path.Combine(tmp, name);
        var (code, list) = Exec("git", ["ls-files", "-co", "--exclude-standard", "-z", "--", "docker/test/runner"], root);
        Require(code == 0, "git ls-files failed");
        foreach (var relative in list.Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            var target = Path.Combine(tree, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(root, relative), target, true);
        }
        var binary = Path.Combine(tree, "artifacts", "runner", "linq-runner");
        Directory.CreateDirectory(Path.GetDirectoryName(binary)!);
        File.Copy(Environment.ProcessPath!, binary, true);
        File.SetUnixFileMode(binary, (UnixFileMode)0b111_101_101);
        return tree;
    }

    // The dynamic V2 policy over one stand-in log and the runner's output: every container is isolated and pinned, the environment is an allowlist,
    // the only pull is the pinned reference, no image is built, committed, loaded, imported or tagged, the identity line appears once, a green run says nothing as `runner:`.
    private static List<string> V2Violations(List<List<string>> calls, string output, bool green)
    {
        var found = new List<string>();
        var runs = calls.Where(c => c.Count > 0 && c[0] == "run").ToList();
        if (runs.Count == 0) found.Add("no container was started");
        foreach (var run in runs)
        {
            foreach (var (flag, value) in new[] { ("--network", "none"), ("--pull", "never"), ("--cap-drop", "ALL"), ("--security-opt", "no-new-privileges") })
            {
                var at = Enumerable.Range(0, run.Count - 1).Where(i => run[i] == flag).ToList();
                if (at.Count == 0 || at.Any(i => run[i + 1] != value)) found.Add($"{flag} is missing or not {value}");
            }
            if (!run.Contains(Pin.ImageRef)) found.Add("the container does not use the pinned reference");
            for (var i = 0; i < run.Count - 1; i++)
                if (run[i] == "-e" && !Regex.IsMatch(run[i + 1], "^DOTNET_[A-Z_]+=.")) found.Add("environment variable outside the allowlist: " + run[i + 1].Split('=')[0]);
        }
        var pulls = calls.Where(c => c.Count > 0 && c[0] == "pull").ToList();
        if (pulls.Count > 1 || pulls.Any(p => !p.SequenceEqual(["pull", "-q", Pin.ImageRef]))) found.Add("a pull other than the single pinned one");
        foreach (var verb in new[] { "build", "buildx", "commit", "load", "import", "tag", "push", "save" })
            if (calls.Any(c => c.Count > 0 && c[0] == verb)) found.Add("forbidden docker verb " + verb);
        if (output.Split('\n').Count(l => l.StartsWith("IMAGE: ref=", StringComparison.Ordinal)) != 1) found.Add("the IMAGE line does not appear exactly once");
        if (green && HasRunnerLine(output)) found.Add("a green run printed a runner: line");
        return found;
    }

    // The directory name of the checkout a container call mounts as /source (names compared, not full paths: a temporary directory may sit behind a symlink).
    private static bool MountsSourceOf(List<List<string>> calls, string tree) =>
        calls.Where(c => c[0] == "run").All(c => c.Any(a => a.StartsWith("type=bind,src=", StringComparison.Ordinal) && a.EndsWith(",dst=/source,readonly", StringComparison.Ordinal)
            && Path.GetFileName(a["type=bind,src=".Length..^",dst=/source,readonly".Length]) == Path.GetFileName(tree)));

    private static List<List<string>> CloneCalls(List<List<string>> calls) => calls.Select(c => c.ToList()).ToList();

    private static void EntryCases()
    {
        var tree = MakeLightTree("entry-tree");

        // Injection shapes: rejected at the argument check with the usage text (and no runner: line), nothing started, no injected command ran.
        var marker = Path.Combine(tmp, "injection-marker");
        var shapes = new[]
        {
            "lint ", " lint", "lint\n", "\nlint", "'lint'", "\"lint\"", "-lint", "--lint", "lint x", "lint\nunit", "lint\tunit", "LINT",
            "lint;touch " + marker, "lint&&touch " + marker, "lint|touch " + marker, "$(touch " + marker + ")", "`touch " + marker + "`", "lint\ntouch " + marker, "..", "/", "lint/../lint", "-", "--",
        };
        var inject = MakeStub("stub-inject", "info=99");
        foreach (var shape in shapes)
        {
            var (code, output) = RunRunner(tree, [shape], inject);
            Require(code == 2 && output.Contains("Usage:") && !HasRunnerLine(output), $"argument shape [{shape.Replace("\n", "\\n")}] accepted, wrong status or mixed with a runner: line");
        }
        Require(!File.Exists(marker), "an injected command ran");
        Require(Calls(inject).Count == 0, "an injection shape started the Docker client");
        // Controls: the detectors can fail. A valid word starts the client and gives no usage; the marker detector sees a file created by a direct exec.
        var control = MakeStub("stub-inject-control", "info=99");
        var accepted = RunRunner(tree, ["lint"], control);
        Require(!accepted.Output.Contains("Usage:") && Calls(control).Count > 0, "control: a valid stage word was not accepted");
        Exec("touch", [marker]);
        Require(File.Exists(marker), "control: the marker detector cannot see a created file");
        File.Delete(marker);
        Pass("argument injection shapes (quotes, newlines, tabs, spaces, leading dash, substitution, separators): usage, nothing started, nothing executed; controls");

        // Usage, stage failure and daemon failure are told apart by the runner: prefix and the status.
        var failing = MakeStub("stub-distinct-fail", "run=3", "started=1");
        var failed = RunRunner(tree, ["lint"], failing);
        Require(failed.Code == 3 && !HasRunnerLine(failed.Output) && !failed.Output.Contains("Usage:"), "a failing stage is masked, or reported as usage or as a runner failure");
        var down = RunRunner(tree, ["lint"], MakeStub("stub-distinct-down", "info=1"));
        Require(down.Code != 0 && down.Code != 2 && down.Output.Split('\n').Contains("runner: Docker daemon unavailable") && !down.Output.Contains("Usage:"), "daemon unavailable looks like usage or lacks the runner: line");
        var usage = RunRunner(tree, ["nothing"], MakeStub("stub-distinct-usage"));
        Require(usage.Code == 2 && usage.Output.Contains("Usage:") && !HasRunnerLine(usage.Output), "usage carries a runner: line");
        Pass("usage, stage failure and daemon failure are distinguishable (status and runner: prefix)");

        // A checkout path or temporary directory the --mount CSV cannot carry is refused with a runner: line before any process starts.
        foreach (var name in new[] { "tree,comma", "tree\nbreak", "tree\rreturn" })
        {
            var odd = MakeLightTree(name);
            var oddStub = MakeStub("stub-path-" + Math.Abs(name.GetHashCode()), "run=0");
            var (code, output) = RunRunner(odd, ["lint"], oddStub);
            Require(code != 0 && output.Split('\n').Any(l => l.StartsWith("runner: unsupported checkout path", StringComparison.Ordinal)) && Calls(oddStub).Count == 0, $"checkout path [{name.Replace("\n", "\\n").Replace("\r", "\\r")}] was not refused before any process");
        }
        foreach (var temporary in new[] { Path.Combine(tmp, "tmp,comma"), Path.Combine(tmp, "tmp\nbreak"), "relative-tmp" })
        {
            var stubTemporary = MakeStub("stub-tmp-" + Math.Abs(temporary.GetHashCode()), "run=0");
            var (code, output) = RunRunner(tree, ["lint"], stubTemporary, new Dictionary<string, string> { ["TMPDIR"] = temporary });
            Require(code != 0 && output.Split('\n').Any(l => l.StartsWith("runner: unsupported temporary directory", StringComparison.Ordinal)) && Calls(stubTemporary).Count == 0, "temporary directory with a CSV character or a relative one was not refused before any process");
        }
        var okTemporary = Path.Combine(tmp, "tmp ok");
        Directory.CreateDirectory(okTemporary);
        var okStub = MakeStub("stub-tmp-ok", "run=0");
        Require(RunRunner(tree, ["lint"], okStub, new Dictionary<string, string> { ["TMPDIR"] = okTemporary }).Code == 0 && Calls(okStub).Any(c => c[0] == "run"), "control: a temporary directory with a space was refused");
        Pass("checkout and temporary paths with a comma, newline or carriage return (or relative) are refused before any process; control with a space");

        // The docker client is found through PATH only: a decoy in the working directory or beside the binary is not chosen.
        var cwdDecoy = Path.Combine(tmp, "decoy-cwd");
        Directory.CreateDirectory(cwdDecoy);
        var binaryDecoy = Path.Combine(tree, "artifacts", "runner");
        foreach (var directory in new[] { cwdDecoy, binaryDecoy })
        {
            File.Copy(Environment.ProcessPath!, Path.Combine(directory, "docker"), true);
            File.SetUnixFileMode(Path.Combine(directory, "docker"), (UnixFileMode)0b111_101_101);
            File.WriteAllLines(Path.Combine(directory, "scenario"), ["run=0"]);
        }
        var chosen = MakeStub("stub-chosen", "run=0");
        var path = Environment.GetEnvironmentVariable("PATH");
        foreach (var variant in new[] { chosen + ":" + path, ":" + chosen + ":" + path, chosen + "::" + path, ".:" + chosen + ":" + path, "relative:" + chosen + ":" + path, "./:" + chosen + ":" + path })
        {
            var result = RunRunner(tree, ["lint"], null, new Dictionary<string, string> { ["PATH"] = variant }, cwdDecoy);
            Require(result.Code == 0, "decoy case: the run failed");
        }
        Require(Calls(chosen).Count > 0 && !File.Exists(Path.Combine(cwdDecoy, "calls.log")) && !File.Exists(Path.Combine(binaryDecoy, "calls.log")), "a decoy docker in the working directory or the binary directory was chosen");
        // Controls: both decoys are working docker clients that DO win when a PATH entry names their directory.
        var decoyFirst = MakeStub("stub-decoy-control", "run=0");
        RunRunner(tree, ["lint"], null, new Dictionary<string, string> { ["PATH"] = cwdDecoy + ":" + decoyFirst + ":" + path });
        Require(File.Exists(Path.Combine(cwdDecoy, "calls.log")), "control: the working-directory decoy does not win when PATH names its directory");
        File.Delete(Path.Combine(cwdDecoy, "calls.log"));
        RunRunner(tree, ["lint"], null, new Dictionary<string, string> { ["PATH"] = binaryDecoy + ":" + decoyFirst + ":" + path }, cwdDecoy);
        Require(File.Exists(Path.Combine(binaryDecoy, "calls.log")), "control: the binary-directory decoy does not win when PATH names that directory");
        File.Delete(Path.Combine(binaryDecoy, "calls.log"));
        File.Delete(Path.Combine(binaryDecoy, "docker"));
        Pass("docker is resolved through PATH only (decoys in the working and binary directories, empty and relative PATH entries); controls that each decoy wins when PATH names its directory");

        // Root discovery follows the real binary: any working directory, a copy, a hardlink; a symlink resolves back to the real tree.
        var location = MakeStub("stub-location", "run=0");
        foreach (var cwd in new[] { Path.Combine(tree, "docker", "test"), Path.Combine(tree, "docker", "test", "runner"), Path.Combine(tmp, "foreign-cwd") })
        {
            Directory.CreateDirectory(cwd);
            var result = RunRunner(tree, ["lint"], location, null, cwd);
            Require(result.Code == 0 && !HasRunnerLine(result.Output), $"the runner failed from the working directory {Path.GetRelativePath(tmp, cwd)}");
        }
        Require(Calls(location).Any(c => c[0] == "run") && MountsSourceOf(Calls(location), tree), "the source mount is not the checkout of the binary");
        var linked = MakeLightTree("linked-tree");
        var linkedBinary = Path.Combine(linked, "artifacts", "runner", "linq-runner");
        File.Delete(linkedBinary);
        Require(Exec("ln", [Path.Combine(tree, "artifacts", "runner", "linq-runner"), linkedBinary]).Code == 0, "hardlink creation failed");
        var linkedStub = MakeStub("stub-linked", "run=0");
        Require(RunRunner(linked, ["lint"], linkedStub, null, Path.Combine(tmp, "foreign-cwd")).Code == 0 && Calls(linkedStub).Any(c => c[0] == "run") && MountsSourceOf(Calls(linkedStub), linked), "a hardlinked binary did not find its own checkout");
        var symlinked = MakeLightTree("symlinked-tree");
        var symlink = Path.Combine(symlinked, "artifacts", "runner", "linq-runner");
        File.Delete(symlink);
        File.CreateSymbolicLink(symlink, Path.Combine(tree, "artifacts", "runner", "linq-runner"));
        var symlinkStub = MakeStub("stub-symlinked", "run=0");
        Require(RunRunner(symlinked, ["lint"], symlinkStub).Code == 0 && Calls(symlinkStub).Any(c => c[0] == "run") && MountsSourceOf(Calls(symlinkStub), tree) && !MountsSourceOf(Calls(symlinkStub), symlinked), "a symlinked binary did not resolve to the real checkout");
        // A binary outside any checkout, and one in a tree that only imitates the marker, fail closed before any container.
        var lost = Path.Combine(tmp, "lost", "artifacts", "runner");
        Directory.CreateDirectory(lost);
        File.Copy(Environment.ProcessPath!, Path.Combine(lost, "linq-runner"), true);
        File.SetUnixFileMode(Path.Combine(lost, "linq-runner"), (UnixFileMode)0b111_101_101);
        var lostStub = MakeStub("stub-lost", "run=0");
        var lostResult = Exec(Path.Combine(lost, "linq-runner"), ["lint"], tree, new Dictionary<string, string> { ["PATH"] = lostStub + ":" + path });
        Require(lostResult.Code != 0 && lostResult.Output.Contains("runner: cannot locate the checkout") && Calls(lostStub).Count == 0, "a binary outside a checkout ran");
        var imitation = Path.Combine(tmp, "imitation");
        Directory.CreateDirectory(Path.Combine(imitation, "docker", "test", "runner"));
        Directory.CreateDirectory(Path.Combine(imitation, "artifacts", "runner"));
        File.WriteAllText(Path.Combine(imitation, "docker", "test", "runner", "Pin.cs"), "// not the runner\n");
        File.Copy(Environment.ProcessPath!, Path.Combine(imitation, "artifacts", "runner", "linq-runner"), true);
        File.SetUnixFileMode(Path.Combine(imitation, "artifacts", "runner", "linq-runner"), (UnixFileMode)0b111_101_101);
        var imitationStub = MakeStub("stub-imitation", "run=0");
        var imitationResult = RunRunner(imitation, ["lint"], imitationStub);
        Require(imitationResult.Code != 0 && imitationResult.Output.Contains("runner: runner binary is stale") && Calls(imitationStub).Count == 0, "a checkout that only imitates the marker file ran a stage");
        Pass("root discovery: any working directory, copied and hardlinked binary, symlink resolves to the real tree, a binary outside a checkout or beside an imitation fails closed");

        // Stale-binary regression on the light tree: unchanged passes, one byte in a runner source or tool fails closed, an edit outside the runner does not.
        var staleStub = MakeStub("stub-stale-regression", "run=0");
        Require(RunRunner(tree, ["lint"], staleStub).Code == 0, "an unmodified copy was refused");
        var outside = Path.Combine(tree, "docs-outside-runner.txt");
        File.WriteAllText(outside, "an edit outside docker/test/runner\n");
        Require(RunRunner(tree, ["lint"], staleStub).Code == 0, "an edit outside docker/test/runner made the binary stale");
        File.Delete(outside);
        foreach (var relative in new[] { "docker/test/runner/Core.cs", "docker/test/runner/tools/RunnerTools.cs" })
        {
            var file = Path.Combine(tree, relative);
            var original = File.ReadAllBytes(file);
            var before = Calls(staleStub).Count;
            File.AppendAllText(file, " ");
            var result = RunRunner(tree, ["lint"], staleStub);
            File.WriteAllBytes(file, original);
            Require(result.Code != 0 && result.Output.Contains("runner: runner binary is stale") && Calls(staleStub).Count == before, $"one changed byte in {relative} was accepted or reached Docker");
        }
        Require(RunRunner(tree, ["lint"], staleStub).Code == 0, "control: the restored copy is refused");
        Pass("stale-binary regression: unchanged and outside edits pass; one byte in a runner source or tool fails closed before Docker");

        // Dynamic V2 over the stand-in log for lint, integration and production; the detector is shown on doctored logs.
        List<List<string>> sample = [];
        string sampleOutput = string.Empty;
        foreach (var stage in new[] { "lint", "integration", "production" })
        {
            var v2 = MakeStub("stub-v2-" + stage, "run=0");
            var result = RunRunner(tree, [stage], v2);
            var calls = Calls(v2);
            var violations = V2Violations(calls, result.Output, green: true);
            Require(result.Code == 0 && violations.Count == 0, $"V2 for {stage}: " + string.Join("; ", violations));
            sample = calls; sampleOutput = result.Output;
        }
        var absentV2 = MakeStub("stub-v2-absent", "absent=1", "run=0");
        var absentResult = RunRunner(tree, ["production"], absentV2);
        Require(V2Violations(Calls(absentV2), absentResult.Output, true).Count == 0 && Calls(absentV2).Count(c => c[0] == "pull") == 1, "V2 with an absent image");
        List<List<string>> Doctor(Action<List<List<string>>> edit) { var copy = CloneCalls(sample); edit(copy); return copy; }
        var run = (List<List<string>> calls) => calls.First(c => c[0] == "run");
        var mutants = new Dictionary<string, (List<List<string>> Calls, string Output, bool Green)>
        {
            ["network bridge"] = (Doctor(c => run(c)[run(c).IndexOf("--network") + 1] = "bridge"), sampleOutput, true),
            ["no pull policy"] = (Doctor(c => { var r = run(c); var i = r.IndexOf("--pull"); r.RemoveRange(i, 2); }), sampleOutput, true),
            ["capabilities kept"] = (Doctor(c => { var r = run(c); var i = r.IndexOf("--cap-drop"); r.RemoveRange(i, 2); }), sampleOutput, true),
            ["secret in the environment"] = (Doctor(c => { var r = run(c); r.Insert(r.IndexOf(Pin.ImageRef), "-e"); r.Insert(r.IndexOf(Pin.ImageRef), "TOKEN=1"); }), sampleOutput, true),
            ["tag-only image"] = (Doctor(c => { var r = run(c); r[r.IndexOf(Pin.ImageRef)] = Pin.ImageRef[..Pin.ImageRef.IndexOf('@')]; }), sampleOutput, true),
            ["image build"] = (Doctor(c => c.Add(["build", "-q", "."])), sampleOutput, true),
            ["image commit"] = (Doctor(c => c.Add(["commit", "x", "y"])), sampleOutput, true),
            ["foreign pull"] = (Doctor(c => c.Add(["pull", "-q", "alpine"])), sampleOutput, true),
            ["double pull"] = (Doctor(c => { c.Add(["pull", "-q", Pin.ImageRef]); c.Add(["pull", "-q", Pin.ImageRef]); }), sampleOutput, true),
            ["no container"] = (Doctor(c => c.RemoveAll(x => x[0] == "run")), sampleOutput, true),
            ["IMAGE line twice"] = (CloneCalls(sample), sampleOutput + sampleOutput, true),
            ["IMAGE line missing"] = (CloneCalls(sample), string.Join('\n', sampleOutput.Split('\n').Where(l => !l.StartsWith("IMAGE:", StringComparison.Ordinal))), true),
            ["runner: line in a green run"] = (CloneCalls(sample), sampleOutput + "runner: something\n", true),
        };
        foreach (var (name, doctored) in mutants)
            Require(V2Violations(doctored.Calls, doctored.Output, doctored.Green).Count != 0, $"V2 mutant [{name}] accepted");
        Pass("dynamic V2 over the stand-in log for lint, integration and production (flags, pin, environment allowlist, pulls, forbidden verbs, IMAGE once, no runner: on green) with doctored-log mutants");

        // The host tools the runner must never start: every stage run leaves no record, and each shim is shown to record when started directly.
        var hostShims = MakeStub("shims-entry", "run=0");
        foreach (var stage in new[] { "lint", "integration", "production" }) RunRunner(tree, [stage], hostShims);
        Require(!File.Exists(Path.Combine(hostShims, "host-tool-called")), "a host tool was started by a stage run");
        foreach (var tool in new[] { "dotnet", "python", "python3", "pip" })
        {
            Exec(Path.Combine(hostShims, tool), ["x"]);
            Require(File.ReadAllText(Path.Combine(hostShims, "host-tool-called")).Split('\n').Contains(tool), $"control: the {tool} shim does not record");
        }
        Pass("no host dotnet, python, python3 or pip is started by lint, integration or production (each shim shown to record)");
    }
}
