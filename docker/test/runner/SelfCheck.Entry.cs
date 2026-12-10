using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace LinqRunner;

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

        AotChecks();
        SignalChecks();
        StaticScans();
        TripwireChecks();
        WorkflowChecks();
        RestoreChecks();
        InstrChecks();
    }

    private const UnixFileMode ExecutableMode = (UnixFileMode)0b111_101_101;

    private const string SourceMountStart = "type=bind,src=";

    private const string SourceMountEnd = ",dst=/source,readonly";

    private static readonly (string Flag, string Value)[] ConstantFlags =
    [
        ("--network", "none"), ("--pull", "never"), ("--cap-drop", "ALL"), ("--security-opt", "no-new-privileges"),
    ];

    private static readonly string[] ForbiddenVerbs =
        ["build", "buildx", "commit", "load", "import", "tag", "push", "save"];

    private static readonly (string Name, Action<List<List<string>>> Edit)[] CallMutants =
    [
        ("network bridge", c => FirstRun(c)[FirstRun(c).IndexOf("--network") + 1] = "bridge"),
        ("no pull policy", c => DropFlag(c, "--pull")),
        ("capabilities kept", c => DropFlag(c, "--cap-drop")),
        ("secret in the environment", AddSecretEnvironment),
        ("secret by the long environment option", c => InsertBeforeImage(c, "--env", "TOKEN=1")),
        ("secret by the long option with an equals sign", c => InsertBeforeImage(c, "--env=TOKEN=1")),
        ("secret by the short option written together", c => InsertBeforeImage(c, "-eTOKEN=1")),
        ("environment file", c => InsertBeforeImage(c, "--env-file", "/x")),
        ("conflicting network option after none", c => ConflictingNetwork(FirstRun(c))),
        ("privileged added", c => InsertBeforeImage(c, "--privileged")),
        ("capability added", c => InsertBeforeImage(c, "--cap-add=SYS_ADMIN")),
        ("security option overridden", c => InsertBeforeImage(c, "--security-opt=seccomp=unconfined")),
        ("tag-only image", TagOnlyImage),
        ("image build", c => c.Add(["build", "-q", "."])),
        ("image commit", c => c.Add(["commit", "x", "y"])),
        ("foreign pull", c => c.Add(["pull", "-q", "alpine"])),
        ("double pull", c => { c.Add(["pull", "-q", Pin.ImageRef]); c.Add(["pull", "-q", Pin.ImageRef]); }),
        ("no container", c => c.RemoveAll(x => x[0] == "run")),
    ];

    private static bool HasRunnerLine(string output) =>
        output.Split('\n').Any(l => l.StartsWith("runner:", StringComparison.Ordinal));

    private static void CopyBinary(string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(Environment.ProcessPath!, target, true);
        File.SetUnixFileMode(target, ExecutableMode);
    }

    private static string MakeLightTree(string name)
    {
        var tree = Path.Combine(tmp, name);
        string[] arguments = ["ls-files", "-co", "--exclude-standard", "-z", "--", "docker/test/runner"];
        var (code, list) = Exec("git", arguments, root);
        Require(code == 0, "git ls-files failed");
        foreach (var relative in list.Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            var target = Path.Combine(tree, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(root, relative), target, true);
        }
        CopyBinary(Path.Combine(tree, "artifacts", "runner", "linq-runner"));
        return tree;
    }

    private static readonly HashSet<string> FlagOptions = ["--rm", "-i"];

    private static readonly HashSet<string> ValueOptions =
        ["--network", "--pull", "--cap-drop", "--security-opt", "--pids-limit", "--memory", "--env", "--mount"];

    private static (string Name, string? Inline) SplitOption(string token)
    {
        if (token.StartsWith("--", StringComparison.Ordinal) && token.Contains('='))
            return (token[..token.IndexOf('=')], token[(token.IndexOf('=') + 1)..]);
        if (token.StartsWith("-e", StringComparison.Ordinal) && token.Length > 2 && token[1] == 'e')
            return ("-e", token[2..]);
        return (token, null);
    }

    private static string CanonicalOption(string name) =>
        name switch { "--net" => "--network", "-e" => "--env", _ => name };

    private static (List<(string Name, string Value)> Options, List<string> Problems) ParseOptions(List<string> run)
    {
        var options = new List<(string Name, string Value)>();
        var problems = new List<string>();
        for (var i = 1; i < run.Count && run[i].StartsWith('-'); i++)
        {
            var (raw, inline) = SplitOption(run[i]);
            var name = CanonicalOption(raw);
            if (FlagOptions.Contains(name) && inline == null) options.Add((name, string.Empty));
            else if (ValueOptions.Contains(name))
                options.Add((name, inline ?? (i + 1 < run.Count ? run[++i] : string.Empty)));
            else problems.Add("option outside the closed list: " + run[i]);
        }
        return (options, problems);
    }

    private static IEnumerable<string> OptionViolations(List<string> run)
    {
        var (options, problems) = ParseOptions(run);
        foreach (var problem in problems) yield return problem;
        foreach (var (flag, value) in ConstantFlags)
            if (!options.Where(o => o.Name == flag).Select(o => o.Value).SequenceEqual([value]))
                yield return $"{flag} is missing, repeated or not {value}";
        foreach (var (_, value) in options.Where(o => o.Name == "--env"))
            if (!Regex.IsMatch(value, "^DOTNET_[A-Z_]+=."))
                yield return "environment variable outside the allowlist: " + value.Split('=')[0];
    }

    private static List<string> ContainerViolations(List<string> run)
    {
        var found = OptionViolations(run).ToList();
        if (!run.Contains(Pin.ImageRef)) found.Add("the container does not use the pinned reference");
        return found;
    }

    private static List<string> V2Violations(List<List<string>> calls, string output, bool green)
    {
        var found = new List<string>();
        var runs = calls.Where(c => c.Count > 0 && c[0] == "run").ToList();
        if (runs.Count == 0) found.Add("no container was started");
        found.AddRange(runs.SelectMany(ContainerViolations));
        var pulls = calls.Where(c => c.Count > 0 && c[0] == "pull").ToList();
        if (pulls.Count > 1 || pulls.Any(p => !p.SequenceEqual(["pull", "-q", Pin.ImageRef])))
            found.Add("a pull other than the single pinned one");
        found.AddRange(ForbiddenVerbs.Where(v => calls.Any(c => c.Count > 0 && c[0] == v))
            .Select(v => "forbidden docker verb " + v));
        var images = output.Split('\n').Count(l => l.StartsWith("IMAGE: ref=", StringComparison.Ordinal));
        if (images != 1) found.Add("the IMAGE line does not appear exactly once");
        if (green && HasRunnerLine(output)) found.Add("a green run printed a runner: line");
        return found;
    }

    private static bool IsSourceMountOf(string argument, string tree) =>
        argument.StartsWith(SourceMountStart, StringComparison.Ordinal)
        && argument.EndsWith(SourceMountEnd, StringComparison.Ordinal)
        && Path.GetFileName(argument[SourceMountStart.Length..^SourceMountEnd.Length]) == Path.GetFileName(tree);

    private static bool MountsSourceOf(List<List<string>> calls, string tree) =>
        calls.Where(c => c[0] == "run").All(c => c.Any(a => IsSourceMountOf(a, tree)));

    private static List<List<string>> CloneCalls(List<List<string>> calls) => calls.Select(c => c.ToList()).ToList();

    private static List<string> FirstRun(List<List<string>> calls) => calls.First(c => c[0] == "run");

    private static void DropFlag(List<List<string>> calls, string flag)
    {
        var run = FirstRun(calls);
        run.RemoveRange(run.IndexOf(flag), 2);
    }

    private static void AddSecretEnvironment(List<List<string>> calls)
    {
        var run = FirstRun(calls);
        run.Insert(run.IndexOf(Pin.ImageRef), "-e");
        run.Insert(run.IndexOf(Pin.ImageRef), "TOKEN=1");
    }

    private static void ConflictingNetwork(List<string> run) =>
        run.Insert(run.IndexOf("--network") + 2, "--network=host");

    private static void InsertBeforeImage(List<List<string>> calls, params string[] tokens)
    {
        var run = FirstRun(calls);
        run.InsertRange(run.IndexOf(Pin.ImageRef), tokens);
    }

    private static void TagOnlyImage(List<List<string>> calls)
    {
        var run = FirstRun(calls);
        run[run.IndexOf(Pin.ImageRef)] = Pin.ImageRef[..Pin.ImageRef.IndexOf('@')];
    }

    [Case(Slice.Core, 10)]
    private static void EntryCases()
    {
        var tree = MakeLightTree("entry-tree");
        InjectionCases(tree);
        DistinctOutcomeCases(tree);
        UnmountablePathCases(tree);
        QuotedPathCases(tree);
        DockerLookupCases(tree);
        UnstartableDockerCase(tree);
        ImageErrorTextCases(tree);
        RootDiscoveryCases(tree);
        DeeperBinaryCase(tree);
        StaleRegressionCases(tree);
        V2Cases(tree);
        HostShimCases(tree);
    }

    private static string[] InjectionShapes(string marker) =>
    [
        "lint ", " lint", "lint\n", "\nlint", "'lint'", "\"lint\"", "-lint", "--lint", "lint x", "lint\nunit",
        "lint\tunit", "LINT", "lint;touch " + marker, "lint&&touch " + marker, "lint|touch " + marker,
        "$(touch " + marker + ")", "`touch " + marker + "`", "lint\ntouch " + marker, "..", "/", "lint/../lint",
        "-", "--",
    ];

    private static void InjectionCases(string tree)
    {
        var marker = Path.Combine(tmp, "injection-marker");
        var inject = MakeStub("stub-inject", "info=99");
        foreach (var shape in InjectionShapes(marker))
        {
            var (code, output) = RunRunner(tree, [shape], inject);
            Require(code == 2 && output.Contains("Usage:") && !HasRunnerLine(output),
                $"argument shape [{shape.Replace("\n", "\\n")}] accepted, wrong status or mixed with a runner: line");
        }
        Require(!File.Exists(marker), "an injected command ran");
        Require(Calls(inject).Count == 0, "an injection shape started the Docker client");
        var control = MakeStub("stub-inject-control", "info=99");
        var accepted = RunRunner(tree, ["lint"], control);
        Require(!accepted.Output.Contains("Usage:") && Calls(control).Count > 0,
            "control: a valid stage word was not accepted");
        Exec("touch", [marker]);
        Require(File.Exists(marker), "control: the marker detector cannot see a created file");
        File.Delete(marker);
        Pass(
            "argument injection shapes (quotes, newlines, tabs, spaces, leading dash, substitution, separators): "
            + "usage, nothing started, nothing executed; controls");
    }

    private static void DistinctOutcomeCases(string tree)
    {
        var failing = MakeStub("stub-distinct-fail", "run=3", "started=1");
        var failed = RunRunner(tree, ["lint"], failing);
        Require(failed.Code == 3 && !HasRunnerLine(failed.Output) && !failed.Output.Contains("Usage:"),
            "a failing stage is masked, or reported as usage or as a runner failure");
        var down = RunRunner(tree, ["lint"], MakeStub("stub-distinct-down", "info=1"));
        Require(down.Code != 0 && down.Code != 2
            && down.Output.Split('\n').Contains("runner: Docker daemon unavailable") && !down.Output.Contains("Usage:"),
            "daemon unavailable looks like usage or lacks the runner: line");
        var usage = RunRunner(tree, ["nothing"], MakeStub("stub-distinct-usage"));
        Require(usage.Code == 2 && usage.Output.Contains("Usage:") && !HasRunnerLine(usage.Output),
            "usage carries a runner: line");
        Pass("usage, stage failure and daemon failure are distinguishable (status and runner: prefix)");
    }

    private static bool RefusedAs(string output, string refusal) =>
        output.Split('\n').Any(l => l.StartsWith(refusal, StringComparison.Ordinal));

    private static void CheckoutPathCases()
    {
        foreach (var name in new[] { "tree,comma", "tree\nbreak", "tree\rreturn" })
        {
            var odd = MakeLightTree(name);
            var stub = MakeStub("stub-path-" + Math.Abs(name.GetHashCode()), "run=0");
            var (code, output) = RunRunner(odd, ["lint"], stub);
            Require(code != 0 && RefusedAs(output, "runner: unsupported checkout path") && Calls(stub).Count == 0,
                $"checkout path [{name.Replace("\n", "\\n").Replace("\r", "\\r")}] was not refused before any process");
        }
    }

    private static (int Code, string Output) RunWithTemporary(string tree, string stub, string temporary) =>
        RunRunner(tree, ["lint"], stub, new Dictionary<string, string> { ["TMPDIR"] = temporary });

    private static void TemporaryDirectoryCases(string tree)
    {
        var refused = new[] { Path.Combine(tmp, "tmp,comma"), Path.Combine(tmp, "tmp\nbreak"), "relative-tmp" };
        foreach (var temporary in refused)
        {
            var stub = MakeStub("stub-tmp-" + Math.Abs(temporary.GetHashCode()), "run=0");
            var (code, output) = RunWithTemporary(tree, stub, temporary);
            Require(code != 0 && RefusedAs(output, "runner: unsupported temporary directory") && Calls(stub).Count == 0,
                "temporary directory with a CSV character or a relative one was not refused before any process");
        }
        var accepted = Path.Combine(tmp, "tmp ok");
        Directory.CreateDirectory(accepted);
        var okStub = MakeStub("stub-tmp-ok", "run=0");
        Require(RunWithTemporary(tree, okStub, accepted).Code == 0 && Calls(okStub).Any(c => c[0] == "run"),
            "control: a temporary directory with a space was refused");
    }

    private static void UnmountablePathCases(string tree)
    {
        CheckoutPathCases();
        TemporaryDirectoryCases(tree);
        Pass(
            "checkout and temporary paths with a comma, newline or carriage return (or relative) are refused before "
            + "any process; control with a space");
    }

    private static void PlantDecoys(params string[] directories)
    {
        foreach (var directory in directories)
        {
            CopyBinary(Path.Combine(directory, "docker"));
            File.WriteAllLines(Path.Combine(directory, "scenario"), ["run=0"]);
        }
    }

    private static string[] PathVariants(string chosen, string? path) =>
    [
        chosen + ":" + path, ":" + chosen + ":" + path, chosen + "::" + path,
        ".:" + chosen + ":" + path, "relative:" + chosen + ":" + path, "./:" + chosen + ":" + path,
    ];

    private static (int Code, string Output) RunWithPath(string tree, string path, string? cwd) =>
        RunRunner(tree, ["lint"], null, new Dictionary<string, string> { ["PATH"] = path }, cwd);

    private static void DecoyControls(string tree, string cwdDecoy, string binaryDecoy, string? path)
    {
        var decoyFirst = MakeStub("stub-decoy-control", "run=0");
        RunWithPath(tree, cwdDecoy + ":" + decoyFirst + ":" + path, null);
        Require(File.Exists(Path.Combine(cwdDecoy, "calls.log")),
            "control: the working-directory decoy does not win when PATH names its directory");
        File.Delete(Path.Combine(cwdDecoy, "calls.log"));
        RunWithPath(tree, binaryDecoy + ":" + decoyFirst + ":" + path, cwdDecoy);
        Require(File.Exists(Path.Combine(binaryDecoy, "calls.log")),
            "control: the binary-directory decoy does not win when PATH names that directory");
        File.Delete(Path.Combine(binaryDecoy, "calls.log"));
        File.Delete(Path.Combine(binaryDecoy, "docker"));
    }

    private static void DockerLookupCases(string tree)
    {
        var cwdDecoy = Path.Combine(tmp, "decoy-cwd");
        Directory.CreateDirectory(cwdDecoy);
        var binaryDecoy = Path.Combine(tree, "artifacts", "runner");
        PlantDecoys(cwdDecoy, binaryDecoy);
        var chosen = MakeStub("stub-chosen", "run=0");
        var path = Environment.GetEnvironmentVariable("PATH");
        foreach (var variant in PathVariants(chosen, path))
            Require(RunWithPath(tree, variant, cwdDecoy).Code == 0, "decoy case: the run failed");
        Require(Calls(chosen).Count > 0 && !File.Exists(Path.Combine(cwdDecoy, "calls.log"))
            && !File.Exists(Path.Combine(binaryDecoy, "calls.log")),
            "a decoy docker in the working directory or the binary directory was chosen");
        DecoyControls(tree, cwdDecoy, binaryDecoy, path);
        Pass(
            "docker is resolved through PATH only (decoys in the working and binary directories, empty and relative "
            + "PATH entries); controls that each decoy wins when PATH names its directory");
    }

    private static void WorkingDirectoryCases(string tree)
    {
        var location = MakeStub("stub-location", "run=0");
        var directories = new[]
        {
            Path.Combine(tree, "docker", "test"), Path.Combine(tree, "docker", "test", "runner"),
            Path.Combine(tmp, "foreign-cwd"),
        };
        foreach (var cwd in directories)
        {
            Directory.CreateDirectory(cwd);
            var result = RunRunner(tree, ["lint"], location, null, cwd);
            Require(result.Code == 0 && !HasRunnerLine(result.Output),
                $"the runner failed from the working directory {Path.GetRelativePath(tmp, cwd)}");
        }
        Require(Calls(location).Any(c => c[0] == "run") && MountsSourceOf(Calls(location), tree),
            "the source mount is not the checkout of the binary");
    }

    private static void HardlinkedBinaryCase(string tree)
    {
        var linked = MakeLightTree("linked-tree");
        var linkedBinary = Path.Combine(linked, "artifacts", "runner", "linq-runner");
        File.Delete(linkedBinary);
        var real = Path.Combine(tree, "artifacts", "runner", "linq-runner");
        Require(Exec("ln", [real, linkedBinary]).Code == 0, "hardlink creation failed");
        var stub = MakeStub("stub-linked", "run=0");
        var result = RunRunner(linked, ["lint"], stub, null, Path.Combine(tmp, "foreign-cwd"));
        Require(result.Code == 0 && Calls(stub).Any(c => c[0] == "run") && MountsSourceOf(Calls(stub), linked),
            "a hardlinked binary did not find its own checkout");
    }

    private static void SymlinkedBinaryCase(string tree)
    {
        var symlinked = MakeLightTree("symlinked-tree");
        var symlink = Path.Combine(symlinked, "artifacts", "runner", "linq-runner");
        File.Delete(symlink);
        File.CreateSymbolicLink(symlink, Path.Combine(tree, "artifacts", "runner", "linq-runner"));
        var stub = MakeStub("stub-symlinked", "run=0");
        var calls = () => Calls(stub);
        Require(RunRunner(symlinked, ["lint"], stub).Code == 0 && calls().Any(c => c[0] == "run")
            && MountsSourceOf(calls(), tree) && !MountsSourceOf(calls(), symlinked),
            "a symlinked binary did not resolve to the real checkout");
    }

    private static void LostBinaryCase(string tree)
    {
        var lost = Path.Combine(tmp, "lost", "artifacts", "runner");
        CopyBinary(Path.Combine(lost, "linq-runner"));
        var stub = MakeStub("stub-lost", "run=0");
        var path = Environment.GetEnvironmentVariable("PATH");
        var env = new Dictionary<string, string> { ["PATH"] = stub + ":" + path };
        var result = Exec(Path.Combine(lost, "linq-runner"), ["lint"], tree, env);
        Require(result.Code != 0 && result.Output.Contains("runner: cannot locate the checkout")
            && Calls(stub).Count == 0, "a binary outside a checkout ran");
    }

    private static void ImitationCase()
    {
        var imitation = Path.Combine(tmp, "imitation");
        Directory.CreateDirectory(Path.Combine(imitation, "docker", "test", "runner"));
        File.WriteAllText(Path.Combine(imitation, "docker", "test", "runner", "Pin.cs"), "// not the runner\n");
        CopyBinary(Path.Combine(imitation, "artifacts", "runner", "linq-runner"));
        var stub = MakeStub("stub-imitation", "run=0");
        var result = RunRunner(imitation, ["lint"], stub);
        Require(result.Code != 0 && result.Output.Contains("runner: runner binary is stale") && Calls(stub).Count == 0,
            "a checkout that only imitates the marker file ran a stage");
    }

    private static void RootDiscoveryCases(string tree)
    {
        WorkingDirectoryCases(tree);
        HardlinkedBinaryCase(tree);
        SymlinkedBinaryCase(tree);
        LostBinaryCase(tree);
        ImitationCase();
        Pass(
            "root discovery: any working directory, copied and hardlinked binary, symlink resolves to the real tree, "
            + "a binary outside a checkout or beside an imitation fails closed");
    }

    private static void ChangedByteCase(string tree, string stub, string relative)
    {
        var file = Path.Combine(tree, relative);
        var original = File.ReadAllBytes(file);
        var before = Calls(stub).Count;
        File.AppendAllText(file, " ");
        var result = RunRunner(tree, ["lint"], stub);
        File.WriteAllBytes(file, original);
        Require(result.Code != 0 && result.Output.Contains("runner: runner binary is stale")
            && Calls(stub).Count == before, $"one changed byte in {relative} was accepted or reached Docker");
    }

    private static void StaleRegressionCases(string tree)
    {
        var stub = MakeStub("stub-stale-regression", "run=0");
        Require(RunRunner(tree, ["lint"], stub).Code == 0, "an unmodified copy was refused");
        var outside = Path.Combine(tree, "docs-outside-runner.txt");
        File.WriteAllText(outside, "an edit outside docker/test/runner\n");
        Require(RunRunner(tree, ["lint"], stub).Code == 0, "an edit outside docker/test/runner made the binary stale");
        File.Delete(outside);
        foreach (var relative in new[] { "docker/test/runner/Core.cs", "docker/test/runner/tools/RunnerTools.cs" })
            ChangedByteCase(tree, stub, relative);
        Require(RunRunner(tree, ["lint"], stub).Code == 0, "control: the restored copy is refused");
        Pass(
            "stale-binary regression: unchanged and outside edits pass; one byte in a runner source or tool fails "
            + "closed before Docker");
    }

    private static (List<List<string>> Calls, string Output) SampleV2Run(string tree)
    {
        (List<List<string>> Calls, string Output) sample = ([], string.Empty);
        foreach (var stage in new[] { "lint", "integration", "production" })
        {
            var stub = MakeStub("stub-v2-" + stage, "run=0");
            var result = RunRunner(tree, [stage], stub);
            var violations = V2Violations(Calls(stub), result.Output, green: true);
            Require(result.Code == 0 && violations.Count == 0, $"V2 for {stage}: " + string.Join("; ", violations));
            sample = (Calls(stub), result.Output);
        }
        return sample;
    }

    private static (string Name, string Output)[] OutputMutants(string output) =>
    [
        ("IMAGE line twice", output + output),
        ("IMAGE line missing", string.Join('\n', output.Split('\n').Where(l => !l.StartsWith("IMAGE:")))),
        ("runner: line in a green run", output + "runner: something\n"),
    ];

    private static void V2Cases(string tree)
    {
        var (sample, output) = SampleV2Run(tree);
        var absent = MakeStub("stub-v2-absent", "absent=1", "run=0");
        var absentResult = RunRunner(tree, ["production"], absent);
        Require(V2Violations(Calls(absent), absentResult.Output, true).Count == 0
            && Calls(absent).Count(c => c[0] == "pull") == 1, "V2 with an absent image");
        foreach (var (name, edit) in CallMutants)
        {
            var doctored = CloneCalls(sample);
            edit(doctored);
            Require(V2Violations(doctored, output, true).Count != 0, $"V2 mutant [{name}] accepted");
        }
        foreach (var (name, doctoredOutput) in OutputMutants(output))
            Require(V2Violations(CloneCalls(sample), doctoredOutput, true).Count != 0, $"V2 mutant [{name}] accepted");
        Pass(
            "dynamic V2 over the stand-in log for lint, integration and production (flags, pin, environment "
            + "allowlist, pulls, forbidden verbs, IMAGE once, no runner: on green) with doctored-log mutants");
    }

    private static void HostShimCases(string tree)
    {
        var shims = MakeStub("shims-entry", "run=0");
        foreach (var stage in new[] { "lint", "integration", "production" }) RunRunner(tree, [stage], shims);
        Require(!File.Exists(Path.Combine(shims, "host-tool-called")), "a host tool was started by a stage run");
        foreach (var tool in new[] { "dotnet", "python", "python3", "pip" })
        {
            Exec(Path.Combine(shims, tool), ["x"]);
            Require(File.ReadAllText(Path.Combine(shims, "host-tool-called")).Split('\n').Contains(tool),
                $"control: the {tool} shim does not record");
        }
        Pass(
            "no host dotnet, python, python3 or pip is started by lint, integration or production (each shim shown to "
            + "record)");
    }
}
