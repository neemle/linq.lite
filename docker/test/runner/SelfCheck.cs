using System.Diagnostics;
using System.Reflection;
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

    [AttributeUsage(AttributeTargets.Method)]
    private sealed class CaseAttribute(Slice slice, int order = 0) : Attribute
    {
        internal Slice Slice { get; } = slice;
        internal int Order { get; } = order;
    }

    private const BindingFlags StaticMethods = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    private static List<string> RegisteredNames(Slice slice) =>
        typeof(SelfCheck).GetMethods(StaticMethods)
            .Select(m => (Method: m, Attribute: (CaseAttribute?)Attribute.GetCustomAttribute(m, typeof(CaseAttribute))))
            .Where(x => x.Attribute != null && x.Attribute.Slice == slice)
            .OrderBy(x => x.Attribute!.Order).ThenBy(x => x.Method.Name, StringComparer.Ordinal)
            .Select(x => x.Method.Name).ToList();

    private static int registryValidations;

    private static void RunCase(MethodInfo method) => ((Action)Delegate.CreateDelegate(typeof(Action), method))();

    private static void ValidateRegistry()
    {
        registryValidations++;
        RegistryGuard(Discovered(), MalformedCases(typeof(SelfCheck)));
    }

    private static Exception? CaughtBy(Action action)
    {
        try { action(); return null; }
        catch (Exception exception) { return exception; }
    }

    private static void Registered(Slice slice)
    {
        foreach (var name in RegisteredNames(slice))
            RunCase(typeof(SelfCheck).GetMethod(name, StaticMethods)!);
    }

    private static List<(Slice Slice, int Order, string Name)> Discovered() =>
        typeof(SelfCheck).GetMethods(StaticMethods)
            .Select(m => (Method: m, Attribute: (CaseAttribute?)Attribute.GetCustomAttribute(m, typeof(CaseAttribute))))
            .Where(x => x.Attribute != null)
            .Select(x => (x.Attribute!.Slice, x.Attribute.Order, x.Method.Name)).ToList();

    private const BindingFlags AllMethods =
        BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
        | BindingFlags.DeclaredOnly;

    private static readonly (Slice Slice, string[] Names)[] ExpectedCases =
    [
        (Slice.Core,
        [
            nameof(EntryCases), nameof(CleanupGateCases), nameof(RestoreInputCases), nameof(TamperStructureChecks),
            nameof(MutantClassificationCases),
            nameof(ReadmeAndBootstrapChecks), nameof(TripwireAllowlistCases), nameof(ScanSelectionCases),
            nameof(RegistryCases),
        ]),
        (Slice.Verdict, [nameof(ArmChecks), nameof(TrxChecks)]),
        (Slice.Full, [nameof(KnownLimitHollowProgramStaysGreen), nameof(SourceCopyCases),
            nameof(IntegrationSliceOutputInjectionCase), nameof(IntegrationSliceNameCases)]),
    ];

    private sealed class RegistrySamples
    {
        [Case(Slice.Core)] internal void NotStatic() { }

        [Case(Slice.Core)] internal static int ReturnsAValue() => 0;

        [Case(Slice.Core)] internal static void TakesAnArgument(int value) { }

        [Case(Slice.Core)] internal static void WellFormed() { }

        internal static void FailsOnPurpose() => throw new Failure("a case failed on purpose");
    }

    private static void RegistryGuard(List<(Slice Slice, int Order, string Name)> found, List<string> malformed)
    {
        var problems = RegistryProblems(found)
            .Concat(malformed.Select(m => m + " is not a static parameterless void")).ToList();
        if (problems.Count > 0) throw new Failure("case registry: " + string.Join("; ", problems));
    }

    private static bool Failed(Action action)
    {
        try { action(); return false; }
        catch (Failure) { return true; }
    }

    private static List<string> MalformedCases(Type type) =>
        type.GetMethods(AllMethods)
            .Where(m => Attribute.IsDefined(m, typeof(CaseAttribute))
                && !(m.IsStatic && m.GetParameters().Length == 0 && m.ReturnType == typeof(void)))
            .Select(m => m.Name).ToList();

    private static List<string> RegistryProblems(List<(Slice Slice, int Order, string Name)> found)
    {
        var problems = found.GroupBy(f => f.Name).Where(g => g.Count() > 1)
            .Select(g => $"{g.Key} is registered more than once").ToList();
        problems.AddRange(found.Where(f => !Enum.IsDefined(f.Slice)).Select(f => $"{f.Name} is in an undefined slice"));
        foreach (var (slice, names) in ExpectedCases)
        {
            var actual = found.Where(f => f.Slice == slice).OrderBy(f => f.Order)
                .ThenBy(f => f.Name, StringComparer.Ordinal).Select(f => f.Name).ToList();
            if (!actual.SequenceEqual(names))
                problems.Add(
                    $"{slice}: registered [{string.Join(", ", actual)}], expected [{string.Join(", ", names)}]");
        }
        return problems;
    }

    [Case(Slice.Core, 1000)]
    private static void RegistryCases()
    {
        Require(registryValidations == 1, "Run did not validate the registry before dispatch");
        var failing = typeof(RegistrySamples).GetMethod(nameof(RegistrySamples.FailsOnPurpose), AllMethods)!;
        var caught = CaughtBy(() => RunCase(failing));
        Require(caught is Failure { Message: "a case failed on purpose" },
            "a failing registered case did not surface as its own failure: " + caught?.GetType().Name);
        var found = Discovered();
        Require(RegistryProblems(found).Count == 0, "the case registry differs from the expected groups");
        var without = found.Where(f => f.Name != nameof(EntryCases)).ToList();
        Require(RegistryProblems(without).Count != 0, "a registry without EntryCases was accepted");
        Require(RegistryProblems([.. found, found[0]]).Count != 0, "a case registered twice was accepted");
        Require(MalformedCases(typeof(SelfCheck)).Count == 0, "a case method is not a static parameterless void");
        Require(MalformedCases(typeof(RegistrySamples)).Count == 3, "malformed case signatures were not all found");
        Require(!Failed(() => RegistryGuard(found, [])), "control: the complete registry was refused");
        Require(Failed(() => RegistryGuard(found.Where(f => f.Name != nameof(RegistryCases)).ToList(), [])),
            "a registry without its own validation case was accepted");
        Require(Failed(() => RegistryGuard(found.Where(f => f.Name != nameof(ArmChecks)).ToList(), [])),
            "a registry without the arm checks was accepted");
        Require(Failed(() => RegistryGuard([.. found, ((Slice)999, 0, "Unplaced")], [])),
            "a case in an undefined slice was accepted");
        Require(RegisteredNames(Slice.Core).Contains(nameof(RegistryCases))
            && !RegisteredNames(Slice.Full).Contains(nameof(RegistryCases))
            && !RegisteredNames(Slice.Core).Contains(nameof(Pass)),
            "the case registry does not find a registered method, mixes slices or lists an unmarked one");
        Pass(
            "case registry: the exact case groups and their order per slice, a missing or duplicated group and a "
            + "malformed signature refused, unmarked methods ignored");
    }

    internal static int Run(string rootPath, Slice slice)
    {
        root = rootPath;
        tmp = Path.Combine(Cli.TempBase(), "linq12-selfcheck." + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tmp);
        var full = slice == Slice.Full;
        var before = full ? Snapshot() : string.Empty;
        try
        {
            ValidateRegistry();
            if (slice != Slice.Verdict) { Core_(); Registered(Slice.Core); }
            if (slice == Slice.Verdict) { EngineVerdict(); Registered(Slice.Verdict); }
            if (full)
            {
                Engine();
                RestoreEngine();
                Registered(Slice.Verdict);
                Registered(Slice.Full);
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

    private static string Tail(string text) => text.Length <= 1500 ? text : "..." + text[^1500..];

    private static string Read(string relative) => File.ReadAllText(Path.Combine(root, relative));
}
