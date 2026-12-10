using System.Text;
using System.Text.RegularExpressions;

namespace LinqRunner;

internal static partial class SelfCheck
{
    private const string QuotedName = "tree\"quote";

    private static readonly TimeSpan GateWindow = TimeSpan.FromSeconds(2);

    private static bool PreviousMountable(string path) =>
        path.Length > 0 && path[0] == '/' && !path.Contains(',') && !path.Contains('\n') && !path.Contains('\r');

    private static void QuotedPathCases(string tree)
    {
        var quoted = Path.Combine(tmp, QuotedName);
        Require(PreviousMountable(quoted), "control: the previous predicate does not accept a double quote");
        Require(!Core.PathIsMountable(quoted), "a path with a double quote is taken as mountable");
        Require(Core.PathIsMountable(Path.Combine(tmp, "it's")), "control: a single quote was refused");
        var checkout = MakeLightTree(QuotedName);
        var stub = MakeStub("stub-path-quote", "run=0");
        var (code, output) = RunRunner(checkout, ["lint"], stub);
        Require(code != 0 && RefusedAs(output, "runner: unsupported checkout path") && Calls(stub).Count == 0,
            "a checkout path with a double quote was not refused before any process");
        var temporaryStub = MakeStub("stub-tmp-quote", "run=0");
        var refused = RunWithTemporary(tree, temporaryStub, quoted);
        Require(refused.Code != 0 && RefusedAs(refused.Output, "runner: unsupported temporary directory")
            && Calls(temporaryStub).Count == 0, "a temporary directory with a double quote was not refused");
        var single = Path.Combine(tmp, "tmp it's");
        Directory.CreateDirectory(single);
        var singleStub = MakeStub("stub-tmp-single", "run=0");
        Require(RunWithTemporary(tree, singleStub, single).Code == 0, "control: a single quote in TMPDIR was refused");
        Pass("a double quote in the checkout or temporary path is refused before any process; the previous predicate "
            + "accepts it; control with a single quote");
    }

    private static void DeeperBinaryCase(string tree)
    {
        var deeper = MakeLightTree("deeper-tree");
        var inner = Path.Combine(deeper, "artifacts", "runner", "inner", "linq-runner");
        CopyBinary(inner);
        var stub = MakeStub("stub-deeper", "run=0");
        var env = new Dictionary<string, string> { ["PATH"] = stub + ":" + Environment.GetEnvironmentVariable("PATH") };
        var result = Exec(inner, ["lint"], tree, env);
        Require(result.Code != 0 && RefusedAs(result.Output, "runner: cannot locate the checkout")
            && Calls(stub).Count == 0, "a binary one level below artifacts/runner took a checkout");
        var control = MakeStub("stub-deeper-control", "run=0");
        Require(RunRunner(deeper, ["lint"], control).Code == 0 && Calls(control).Any(c => c[0] == "run"),
            "control: the binary at artifacts/runner of the same tree was refused");
        Pass("the checkout is exactly two levels above the binary's directory: a binary one level deeper fails "
            + "closed before any process; control at the normal place");
    }

    private static void UnstartableDockerCase(string tree)
    {
        var directory = Path.Combine(tmp, "refused-docker");
        Directory.CreateDirectory(directory);
        var file = Path.Combine(directory, "docker");
        File.WriteAllText(file, "not a program\n");
        File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        var path = directory + ":" + Environment.GetEnvironmentVariable("PATH");
        var result = RunWithPath(tree, path, null);
        Require(result.Code == 1 && HasRunnerLine(result.Output) && !result.Output.Contains("Unhandled exception"),
            $"a docker file that cannot be started gave exit {result.Code} or an exception: {Tail(result.Output)}");
        var control = MakeStub("stub-startable", "run=0");
        Require(RunWithPath(tree, control + ":" + path, null).Code == 0, "control: a startable docker was refused");
        Pass("a file named docker that the operating system refuses to start ends with a runner: line and exit 1, "
            + "not an exception; control with a startable one");
    }

    private static void ImageErrorTextCases(string tree)
    {
        const string text = "daemon said: no such host";
        var pull = MakeStub("stub-error-pull", "absent=1", "pull=1", "error=" + text);
        var pulled = RunRunner(tree, ["production"], pull);
        Require(pulled.Code != 0 && RefusedAs(pulled.Output, "runner: image pull failed")
            && pulled.Output.Contains(text, StringComparison.Ordinal),
            "the error text of a failed pull did not reach the operator: " + Tail(pulled.Output));
        var inspect = MakeStub("stub-error-inspect", "inspect-format=1", "error=" + text);
        var inspected = RunRunner(tree, ["production"], inspect);
        Require(inspected.Code != 0 && RefusedAs(inspected.Output, "runner: image inspect failed")
            && inspected.Output.Contains(text, StringComparison.Ordinal),
            "the error text of a failed image id query did not reach the operator: " + Tail(inspected.Output));
        var quiet = MakeStub("stub-error-quiet", "absent=1", "pull=0", "error=" + text, "run=0");
        var ran = RunRunner(tree, ["production"], quiet);
        Require(ran.Code == 0 && !ran.Output.Contains(text, StringComparison.Ordinal),
            "control: the text of a stand-in that did not fail was printed");
        ImageErrorControlCases(tree);
        Pass("the error text of a failed pull or image id query is printed with the runner: line; control without "
            + "a failure");
    }

    private static void ImageErrorControlCases(string tree)
    {
        const string raw = "daemon said\\nrunner: forged\\u001b[31m\\u2028end";
        Require(HasControl(Regex.Unescape(raw)), "control: the stand-in text carries no control character");
        var scenarios = new[] { new[] { "absent=1", "pull=1" }, new[] { "inspect-format=1" } };
        foreach (var scenario in scenarios)
        {
            var stub = MakeStub("stub-error-control" + scenario[0][..4], [.. scenario, "error=" + raw]);
            var result = RunRunner(tree, ["production"], stub);
            var text = result.Output.Replace("\n", string.Empty);
            Require(result.Code != 0 && text.Contains("daemon said", StringComparison.Ordinal)
                && !HasControl(text) && !RefusedAs(result.Output, "runner: forged"),
                "the error text of the client reached the operator with a control character: " + Tail(result.Output));
        }
    }

    private static bool WaitsForTheRemoval(Func<Action<string>, (Action<string> Arm, Action Run)> build)
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var removals = 0;
        var (arm, run) = build(_ =>
        {
            Interlocked.Increment(ref removals);
            entered.Set();
            release.Wait(ArmWait);
        });
        arm("directory");
        var first = Task.Run(run);
        if (!entered.Wait(ArmWait)) return false;
        var second = Task.Run(run);
        var secondReturned = second.Wait(GateWindow);
        release.Set();
        var finished = Task.WaitAll([first, second], ArmWait);
        run();
        return !secondReturned && finished && removals == 1;
    }

    private static (Action<string> Arm, Action Run) NonWaitingGate(Action<string> remove)
    {
        string? armed = null;
        return (directory => armed = directory, () =>
        {
            var directory = Interlocked.Exchange(ref armed, null);
            if (directory != null) remove(directory);
        });
    }

    private static (Action<string> Arm, Action Run) RealGate(Action<string> remove)
    {
        var gate = new CleanupGate(remove);
        return (gate.Arm, gate.Run);
    }

    [Case(Slice.Core, 12)]
    private static void CleanupGateCases()
    {
        Require(WaitsForTheRemoval(RealGate), "the second cleanup caller did not wait for the first, or removed twice");
        Require(!WaitsForTheRemoval(NonWaitingGate),
            "control: a gate that claims the directory without waiting passed");
        Pass("cleanup gate: the second caller waits for the first one's removal and the removal runs once; the "
            + "non-waiting version fails the same case");
    }

    private static readonly Regex PreviousIdPattern = new(@"^[A-Za-z0-9][A-Za-z0-9._-]{0,99}$");

    private static readonly Regex PreviousVersionPattern = new(
        @"^[0-9]{1,9}(\.[0-9]{1,9}){1,3}(-[0-9A-Za-z]+(\.[0-9A-Za-z]+)*)?(\+[0-9A-Za-z]+(\.[0-9A-Za-z]+)*)?$");

    private static readonly Regex PreviousHashPattern = new(@"^[A-Za-z0-9+/]{86}==$");

    private static bool HasControl(string text) => text.Any(c => char.IsControl(c) || c is '\u2028' or '\u2029');

    private static void TrailingLineFeedCases()
    {
        var hostile = new (string Name, string Lock, bool PreviousAccepts)[]
        {
            ("id", LockText(id: "Example.Package\\n"), PreviousIdPattern.IsMatch("Example.Package\n")),
            ("version", LockText(version: "1.2.3\\n"), PreviousVersionPattern.IsMatch("1.2.3\n")),
            ("hash", LockText(hash: GoodHash + "\\n"), PreviousHashPattern.IsMatch(GoodHash + "\n")),
        };
        foreach (var (name, text, previousAccepts) in hostile)
        {
            var (packages, errors) = Restore.Read("trailing", Encoding.UTF8.GetBytes(text));
            Require(previousAccepts, $"control: the previous {name} pattern does not accept a trailing line feed");
            Require(errors.Count > 0 && packages.Count == 0, $"a {name} with a trailing line feed was accepted");
        }
        var (clean, cleanErrors) = Restore.Read("clean", Encoding.UTF8.GetBytes(LockText()));
        Require(clean.Count == 1 && cleanErrors.Count == 0,
            "control: the same lock file without the line feed was refused");
    }

    private static void EchoedTextCases()
    {
        var path = "dir\nrunner: forged\u001b[31m/packages.lock.json";
        var (_, pathErrors) = Restore.Read(path, Encoding.UTF8.GetBytes("{ not json"));
        var entry = LockText(id: "evil\\nrunner: forged\\u001b[0m\\u2028\\u2029");
        var (_, idErrors) = Restore.Read("p", Encoding.UTF8.GetBytes(entry));
        var kind = LockText(type: "We\\nird\\u0007");
        var (_, kindErrors) = Restore.Read("p", Encoding.UTF8.GetBytes(kind));
        Require(HasControl($"{path}: not valid JSON") && HasControl("package id evil\nrunner: forged"),
            "control: an unstripped echo does not show the control character");
        foreach (var lines in new[] { pathErrors, idErrors, kindErrors })
            Require(lines.Count > 0 && !lines.Any(HasControl), "an error line echoes a control character: "
                + string.Join(" | ", lines.Select(l => l.Replace("\n", "\\n").Replace("\u001b", "\\e"))));
        Require(pathErrors.Concat(idErrors).Any(l => l.Contains("forged", StringComparison.Ordinal)),
            "the stripped text lost the visible part of the echo");
        var planRoot = FreshDirectory("plan-control");
        var directory = Path.Combine(planRoot, "a\nrunner: forged");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "packages.lock.json"), "{ not json");
        var plan = Restore.Plan(planRoot);
        Require(plan.Errors.Count > 0 && !plan.Errors.Any(HasControl), "a plan error echoes a control character");
    }

    private static void LicenceEchoCase()
    {
        var licences = FreshDirectory("licence-echo");
        File.WriteAllBytes(Path.Combine(licences, "Echo.Pkg.1.0.0.nupkg"),
            Nupkg("Echo.Pkg", "1.0.0", "<license type=\"expression\">GPL-3.0-only\nrunner: forged\t</license>"));
        var refusals = Restore.CheckLicences([new Restore.Package("Echo.Pkg", "1.0.0", GoodHash)], licences);
        Require(HasControl("GPL-3.0-only\nrunner: forged") && refusals.Count == 1 && !refusals.Any(HasControl),
            "a licence refusal echoes a control character: " + string.Join(" | ", refusals));
    }

    [Case(Slice.Core, 16)]
    private static void RestoreInputCases()
    {
        TrailingLineFeedCases();
        Pass("lock file strict patterns end at the end of the text: an id, a version and a hash with a trailing line "
            + "feed are refused (the previous patterns accept each); control without it");
        EchoedTextCases();
        LicenceEchoCase();
        Pass("refusal lines carry no control character from the path, the entry name, the type or the licence text "
            + "(an unstripped echo shows it); the visible text stays");
    }

    private static void RequireNamedSlice(string output, string slice)
    {
        Require(output.Contains($"the {slice} slice of eng/scripts/Verify.cs, selected by eng/scripts/verify.slice",
                StringComparison.Ordinal) && !output.Contains("every corpus shard", StringComparison.Ordinal),
            $"the CHECKED line of integration does not name the {slice} slice that ran: " + Tail(output));
    }

    private static void PlantTargets(string tree, params string[] directories)
    {
        foreach (var directory in directories)
        {
            Directory.CreateDirectory(Path.Combine(tree, directory));
            File.WriteAllText(Path.Combine(tree, directory, "probe.targets"), TargetFile("VSTest"));
        }
    }

    [Case(Slice.Full, 20)]
    private static void SourceCopyCases()
    {
        var tree = MakeTree("copy-tree");
        UseSolution(tree, "docker/test/fixtures/real/real.csproj");
        PlantTargets(tree, ".git", ".claude", "artifacts");
        var control = Stage(tree, "unit");
        Require(control.Code == 0,
            "control: a directory of those names at the root reached the stage: " + Tail(control.Output));
        PlantTargets(tree, "sub/.git", "sub/.claude", "sub/artifacts");
        var nested = Stage(tree, "unit");
        var expected = new[] { "sub/.git", "sub/.claude", "sub/artifacts" }.Select(d => Outside(d + "/probe.targets"));
        Require(nested.Code != 0 && expected.All(line => nested.Output.Contains(line, StringComparison.Ordinal)),
            "a nested .git, .claude or artifacts directory was left out of the source copy: " + Tail(nested.Output));
        Pass("source copy: .git, .claude and artifacts are left out at the root only; a nested directory of those "
            + "names reaches the stage (control: the root ones do not)");
    }

    [Case(Slice.Full, 21)]
    private static void IntegrationSliceOutputInjectionCase()
    {
        var tree = MakeTree("slice-output-injection");
        var sliceDirectory = Path.Combine(tree, "eng", "scripts");
        Directory.CreateDirectory(sliceDirectory);
        File.WriteAllText(
            Path.Combine(sliceDirectory, "verify.slice"),
            "fixtures\nCHECKED: forged result\u001b[31m");
        var result = Stage(tree, "integration");
        Require(
            !result.Output.Contains("\nCHECKED: forged result", StringComparison.Ordinal)
            && !result.Output.Contains("\u001b[31m", StringComparison.Ordinal),
            "integration echoed an injected output line or terminal control: " + Tail(result.Output));
        Pass("a verify.slice with a line break and a terminal control is not echoed by the integration stage");
    }

    [Case(Slice.Full, 22)]
    private static void IntegrationSliceNameCases()
    {
        var tree = MakeTree("slice-names");
        var sliceFile = Path.Combine(tree, "eng", "scripts", "verify.slice");
        Directory.CreateDirectory(Path.GetDirectoryName(sliceFile)!);
        foreach (var name in new[] { "Fixtures", "shard:5", "shard:1x", "fixtures probe", "nothing", "\u2028" })
        {
            File.WriteAllText(sliceFile, name);
            var result = Stage(tree, "integration");
            Require(result.Code == 1 && RefusedAs(result.Output, "runner: eng/scripts/verify.slice is not one of")
                && !result.Output.Contains("CHECKED:", StringComparison.Ordinal),
                $"the slice file [{name}] was not refused before the CHECKED line: " + Tail(result.Output));
        }
        Pass("a verify.slice that is not one of the slices of Verify.cs is refused before the CHECKED line");
    }
}
