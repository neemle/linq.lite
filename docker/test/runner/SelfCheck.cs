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

    // A case group registers itself: a parameterless static method in any partial file marked [Case(slice, order)] runs after the fixed cases of its slice
    // (Core: no engine; Verdict: the container checker; Full: the whole engine), by order and then by name. A leaf adds a partial file and touches no shared file.
    [AttributeUsage(AttributeTargets.Method)]
    private sealed class CaseAttribute(Slice slice, int order = 0) : Attribute
    {
        internal Slice Slice { get; } = slice;
        internal int Order { get; } = order;
    }

    private static List<string> RegisteredNames(Slice slice) =>
        typeof(SelfCheck).GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)
            .Select(m => (Method: m, Attribute: (CaseAttribute?)Attribute.GetCustomAttribute(m, typeof(CaseAttribute))))
            .Where(x => x.Attribute != null && x.Attribute.Slice == slice)
            .OrderBy(x => x.Attribute!.Order).ThenBy(x => x.Method.Name, StringComparer.Ordinal).Select(x => x.Method.Name).ToList();

    private static void Registered(Slice slice)
    {
        foreach (var name in RegisteredNames(slice))
            typeof(SelfCheck).GetMethod(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)!.Invoke(null, null);
    }

    // Proof of the registry itself: this very method is found, the slices are separate and a method without the attribute is not.
    [Case(Slice.Core, 1000)]
    private static void RegistryCases()
    {
        Require(RegisteredNames(Slice.Core).Contains(nameof(RegistryCases)) && !RegisteredNames(Slice.Full).Contains(nameof(RegistryCases)) && !RegisteredNames(Slice.Core).Contains(nameof(Pass)), "the case registry does not find a registered method, mixes slices or lists an unmarked one");
        Pass("case registry: a partial file registers its cases with an attribute (found by slice, in order, unmarked methods ignored)");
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
            if (slice != Slice.Verdict) { Core_(); Registered(Slice.Core); }
            if (slice == Slice.Verdict) { EngineVerdict(); Registered(Slice.Verdict); }
            if (full)
            {
                Engine();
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
    private static string MakeTree(string name)
    {
        var tree = Path.Combine(tmp, name);
        var (code, list) = Exec("git", ["ls-files", "-co", "--exclude-standard", "-z"], root);
        Require(code == 0, "git ls-files failed");
        foreach (var relative in list.Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            var source = Path.Combine(root, relative);
            if (!File.Exists(source)) continue;
            var target = Path.Combine(tree, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(source, target, true);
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
