using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace LinqRunner;

internal static partial class SelfCheck
{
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

    [Case(Slice.Full, 10)]
    private static void KnownLimitHollowProgramStaysGreen()
    {
        var tree = MakeTree("engine-tree-hollow");
        var hollow = Path.Combine(tree, "docker", "test", "fixtures", "real-hollow");
        Directory.CreateDirectory(hollow);
        var fixture = Path.Combine(root, "docker", "test", "fixtures", "real");
        File.Copy(Path.Combine(fixture, "real.csproj"), Path.Combine(hollow, "real.csproj"));
        var program = File.ReadAllText(Path.Combine(fixture, "Program.cs"));
        File.WriteAllText(Path.Combine(hollow, "Program.cs"),
            Edit(program, "if (2 + 2 != 4) throw new Exception(\"Arithmetic test failed\");\n", string.Empty));
        UseSolution(tree, "docker/test/fixtures/real-hollow/real.csproj");
        var result = Stage(tree, "unit");
        Require(result.Code == 0 && result.Output.Contains("Executed 1 tests; failed 0."),
            "known limit changed: a program that writes a passing TRX without running its test is no longer green: "
            + Tail(result.Output));
        Pass(
            "KNOWN LIMIT: a project-controlled program that executes no test but writes a coherent passing TRX, "
            + "summary and assembly name keeps the unit stage green (the second container checks consistency of the "
            + "evidence, not that the tests ran)");
    }

    private static void TamperEngineCases(string tree)
    {
        UseSolution(tree, "docker/test/fixtures/tamper/tamper.csproj");
        var tamper = Stage(tree, "unit");
        Require(TamperProven(tamper.Output),
            "the attack on the delivered tool or the pre-built checker was not seen to happen (a marker is missing): "
            + Tail(tamper.Output));
        Require(tamper.Code != 0 && tamper.Output.Contains("runner: NO-TESTS-EXECUTED or invalid/failing TRX: missing passed"), "tampered first container changed the verdict: exit " + tamper.Code + "; " + Tail(tamper.Output));
        Pass("first-container tampering (tool overwrite refused, built checker replaced) rejected by the second-container checker");

        var tamperSource = File.ReadAllText(Path.Combine(root, "docker", "test", "fixtures", "tamper",
            "tamper.csproj"));
        WrongCacheCase(tree, tamperSource);
        SurvivingControlCase(tree, tamperSource);
        Pass(
            "a payload aimed at a wrong cache path proves nothing and fails; the offline positive control stays green "
            + "under the same tamper");
    }

    private static void WrongCacheCase(string tree, string tamperSource)
    {
        var wrongCache = Path.Combine(tree, "docker", "test", "fixtures", "tamper-wrong-cache");
        Directory.CreateDirectory(wrongCache);
        File.WriteAllText(Path.Combine(wrongCache, "tamper.csproj"),
            Edit(tamperSource, DiscoveryTest, DiscoveryTest.Replace("runfile", "elsewhere")));
        UseSolution(tree, "docker/test/fixtures/tamper-wrong-cache/tamper.csproj");
        var misdirected = Stage(tree, "unit");
        Require(misdirected.Code != 0 && !TamperProven(misdirected.Output),
            "a payload aimed at a wrong cache path was accepted as a proven attack: " + Tail(misdirected.Output));
    }

    private static void SurvivingControlCase(string tree, string tamperSource)
    {
        var coexist = Path.Combine(tree, "docker", "test", "fixtures", "tamper-real");
        Directory.CreateDirectory(coexist);
        var task = Regex.Match(tamperSource, @"  <UsingTask TaskName=""TamperWithChecker"".*?</UsingTask>\r?\n",
            RegexOptions.Singleline).Value;
        var realProject = File.ReadAllText(Path.Combine(root, "docker", "test", "fixtures", "real", "real.csproj"));
        const string Target = "<Target Name=\"VSTest\" DependsOnTargets=\"Build\">";
        Require(task.Length > 0 && realProject.Contains(Target, StringComparison.Ordinal),
            "tamper-real fixture anchors missing");
        File.WriteAllText(Path.Combine(coexist, "real.csproj"),
            realProject.Replace("  <Target Name=\"VSTest\"", task + "  <Target Name=\"VSTest\"",
                StringComparison.Ordinal)
                .Replace(Target, Target + "\n    <TamperWithChecker />", StringComparison.Ordinal));
        File.Copy(Path.Combine(root, "docker", "test", "fixtures", "real", "Program.cs"),
            Path.Combine(coexist, "Program.cs"), true);
        UseSolution(tree, "docker/test/fixtures/tamper-real/real.csproj");
        var survives = Stage(tree, "unit");
        Require(TamperProven(survives.Output) && survives.Code == 0
            && survives.Output.Contains("Executed 1 tests; failed 0."),
            "the positive control did not survive the tamper: " + Tail(survives.Output));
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

        TamperEngineCases(tree);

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
