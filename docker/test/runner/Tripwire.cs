using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace LinqRunner;

// Accident detector for the tip tree (Architecture Decision v5 R4.8, AC-11): no tracked shell script or Python, no Dockerfile outside the one
// recorded exception, no interpreter shebang, and no executable-bearing file that spawns python or pip, names an embedded-Python package, starts a
// shell from C#, or uses an MSBuild Exec / Command (Exec runs through /bin/sh). It is not a proof that no hidden interpreter exists.
internal static class Tripwire
{
    internal sealed record Entry(string Path, string? Text);

    // Files that must name the banned tokens as data (this scan's own rules and the self-check's planted samples and probes).
    private static readonly string[] NamesTheTokens = ["docker/test/runner/Tripwire.cs", "docker/test/runner/Workflow.cs", "docker/test/runner/SelfCheck.cs", "docker/test/runner/tools/Probe.cs", "docker/test/runner/DockerStub.cs"];
    // docker/aot/Dockerfile is the multi-stage NativeAOT demo recipe of LINQ-97 (it replaces the LINQ-24 toolchain image); it is a build recipe, not a script.
    private static readonly string[] DockerfileException = ["docker/aot/Dockerfile"];
    private static readonly string[] Executable = [".cs", ".csproj", ".props", ".targets", ".json", ".yml", ".yaml", ".slnx"];

    private static readonly Regex Python = new(@"\bpython3?\b|\bpip3?\b|ironpython|pythonnet", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex MsBuildExec = new(@"<Exec\b|\sCommand\s*=", RegexOptions.Compiled);
    private static readonly Regex ShellStart = new(@"(ProcessStartInfo\(|Process\.Start\()\s*@?""(sh|bash|zsh|dash|/bin/sh|/bin/bash|cmd|cmd\.exe)""", RegexOptions.Compiled);

    // The self-check is one partial class in several files (SelfCheck.cs, SelfCheck.Entry.cs, ...); all of them name the banned tokens as planted samples.
    private static bool IsSelfCheckPart(string path) => path.StartsWith("docker/test/runner/SelfCheck", StringComparison.Ordinal) && path.EndsWith(".cs", StringComparison.Ordinal) && !path.Substring("docker/test/runner/".Length).Contains('/');

    internal static List<string> Scan(IEnumerable<Entry> entries)
    {
        var violations = new List<string>();
        foreach (var entry in entries)
        {
            var name = Path.GetFileName(entry.Path);
            var extension = Path.GetExtension(entry.Path);
            if (extension.Equals(".sh", StringComparison.OrdinalIgnoreCase) || extension.Equals(".py", StringComparison.OrdinalIgnoreCase)) violations.Add($"{entry.Path}: tracked script ({extension})");
            if ((name.Equals("Dockerfile", StringComparison.OrdinalIgnoreCase) || extension.Equals(".dockerfile", StringComparison.OrdinalIgnoreCase)) && !DockerfileException.Contains(entry.Path)) violations.Add($"{entry.Path}: Dockerfile");
            if (entry.Text == null) continue;
            if (entry.Text.StartsWith("#!", StringComparison.Ordinal)) violations.Add($"{entry.Path}: interpreter line");
            if (!Executable.Contains(extension, StringComparer.OrdinalIgnoreCase) || NamesTheTokens.Contains(entry.Path) || IsSelfCheckPart(entry.Path)) continue;
            if (Python.Match(entry.Text) is { Success: true } python) violations.Add($"{entry.Path}: Python token '{python.Value}'");
            if (MsBuildExec.IsMatch(entry.Text)) violations.Add($"{entry.Path}: MSBuild Exec/Command (runs through /bin/sh)");
            if (extension.Equals(".cs", StringComparison.OrdinalIgnoreCase) && ShellStart.IsMatch(entry.Text)) violations.Add($"{entry.Path}: shell started from C#");
        }
        return violations;
    }

    internal static List<Entry>? TrackedFiles(string root)
    {
        var start = new ProcessStartInfo("git") { UseShellExecute = false, WorkingDirectory = root, RedirectStandardOutput = true };
        foreach (var arg in new[] { "ls-files", "-z" }) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) return null;
        var entries = new List<Entry>();
        foreach (var path in output.Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            var full = Path.Combine(root, path);
            if (!File.Exists(full)) { entries.Add(new Entry(path, null)); continue; }
            var bytes = File.ReadAllBytes(full);
            entries.Add(new Entry(path, bytes.Contains((byte)0) ? null : Encoding.UTF8.GetString(bytes)));
        }
        return entries;
    }

    // Every tracked file under .github/workflows/ is held to the closed grammar, here and in the self-check (one shared path).
    internal static List<string> WorkflowViolations(IReadOnlyList<Entry> files, string readme)
    {
        var violations = new List<string>();
        var workflows = files.Where(f => f.Path.StartsWith(".github/workflows/", StringComparison.Ordinal)).ToList();
        if (!workflows.Any(f => f.Path == ".github/workflows/ci.yml")) violations.Add(".github/workflows/ci.yml: the workflow is not tracked (fail closed)");
        foreach (var workflow in workflows)
        {
            if (workflow.Text == null) { violations.Add($"{workflow.Path}: missing, unreadable or containing a NUL byte (fail closed)"); continue; }
            violations.AddRange(Workflow.Check(workflow.Path, workflow.Text, Workflow.CanonicalBootstrap(readme)));
        }
        return violations;
    }

    internal static int Run(string root)
    {
        var files = TrackedFiles(root);
        if (files == null) { Console.Error.WriteLine("runner: git ls-files failed (the tripwire needs git and a checkout)"); return 1; }
        var violations = Scan(files);
        var readme = File.Exists(Path.Combine(root, "docker", "test", "README.md")) ? File.ReadAllText(Path.Combine(root, "docker", "test", "README.md")) : string.Empty;
        violations.AddRange(WorkflowViolations(files, readme));
        foreach (var violation in violations) Console.Error.WriteLine("TRIPWIRE: " + violation);
        Console.WriteLine($"TRIPWIRE: {files.Count} tracked files scanned, {violations.Count} violations. A detector of accidents, not a proof that no hidden interpreter exists.");
        return violations.Count == 0 ? 0 : 1;
    }
}
