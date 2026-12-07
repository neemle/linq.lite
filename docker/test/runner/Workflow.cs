using System.Text.RegularExpressions;

namespace LinqRunner;

// Mechanical rules for .github/workflows/*.yml (LINQ-25 AC-1, AC-2 and the threat model): the file is a closed, fail-closed grammar. Every line must
// match a known shape; anything else (a new trigger, key, step, action, condition, expression) is a violation, so a change needs this file changed
// too. The shapes encode: only actions/checkout pinned by a 40-hex SHA, read-only token, no secrets/cache/artifacts/conditions, no expression inside
// a run block, a timeout on every job, hosted ubuntu-24.04 only, a concurrency group with github.ref that cancels only pull requests, and a closed
// list of run commands (the documented bootstrap with the linux-x64 identifier, three fact commands, exactly one runner command per job).
internal static class Workflow
{
    internal static readonly (string Id, string Command, string? Needs, int Timeout)[] Jobs =
    [
        ("lint", "lint", null, 15), ("unit", "unit", "lint", 15), ("integration", "integration", "unit", 15),
        ("production", "production", "integration", 15), ("security", "security", "production", 15), ("runner-self-check", "self-check", null, 45),
    ];

    private static readonly string[] FactCommands = ["docker version", "docker info --format '{{.Driver}}'", "uname -r"];
    private static readonly string[] Forbidden =
    [
        "pull_request_target", "schedule:", "workflow_run", "issue_comment", "merge_group", "secrets.", "self-hosted", "continue-on-error", "upload-artifact", "download-artifact",
        "actions/cache", "cache:", "setup-", "github.head_ref", "github.event.pull_request.title", "github.event.pull_request.body", "github.event.head_commit.message",
        "docker pull", "docker build", "curl ", "wget ", "apt ", "pip ", "npm ",
    ];

    // The documented bootstrap line of docker/test/README.md for the hosted runner: the README line with the runtime identifier replaced, nothing else.
    internal static string? CanonicalBootstrap(string readme)
    {
        var line = readme.Replace("\r", string.Empty).Split('\n').FirstOrDefault(l => l.StartsWith("mkdir -p artifacts/runner && docker run", StringComparison.Ordinal));
        return line == null || !line.Contains("-r osx-arm64", StringComparison.Ordinal) ? null : line.Replace("-r osx-arm64", "-r linux-x64", StringComparison.Ordinal);
    }

    private static readonly Regex Uses = new(@"^      - uses: actions/checkout@[0-9a-f]{40} # v\d+\.\d+\.\d+$", RegexOptions.Compiled);
    private static readonly Regex JobKey = new(@"^  ([a-z][a-z0-9-]*):$", RegexOptions.Compiled);
    private static readonly Regex StepName = new(@"^      - name: [A-Za-z0-9 ()-]+$", RegexOptions.Compiled);
    private static readonly Regex Runner = new(@"^artifacts/runner/linq-runner ([a-z-]+)$", RegexOptions.Compiled);

    internal static List<string> Check(string path, string text, string? bootstrap)
    {
        var violations = new List<string>();
        void Add(string message) => violations.Add($"{path}: {message}");
        if (bootstrap == null) { Add("the README bootstrap line was not found (fail closed)"); return violations; }
        var lines = text.Split('\n');
        if (text.Contains('\r')) Add("carriage return (fail closed)");
        if (text.Length > 0 && text[0] == '﻿') Add("leading byte order mark (fail closed)");
        // An expression is allowed only on the two concurrency lines; comments are not exempt (a comment inside a literal block scalar is part of the script).
        var allowedExpressions = new[] { "  group: ci-${{ github.ref }}", "  cancel-in-progress: ${{ github.event_name == 'pull_request' }}" };
        for (var number = 0; number < lines.Length; number++)
            if (lines[number].Contains("${{", StringComparison.Ordinal) && !allowedExpressions.Contains(lines[number], StringComparer.Ordinal))
                Add($"line {number + 1}: expression outside the concurrency lines [{lines[number].Trim()}]");
        foreach (var token in Forbidden) if (text.Contains(token, StringComparison.Ordinal)) Add($"forbidden token '{token}'");
        var jobLines = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        string? job = null;
        var topLevel = new[]
        {
            "name: ci", "on:", "  pull_request:", "    branches: [main]", "  push:", "    branches: [main, berserk-run]", "  workflow_dispatch:", "permissions:", "  contents: read",
            "concurrency:", "  group: ci-${{ github.ref }}", "  cancel-in-progress: ${{ github.event_name == 'pull_request' }}", "jobs:",
        };
        var seenTop = new List<string>();
        var inRun = false;
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index];
            if (line.Length == 0 && index == lines.Length - 1) continue;
            if (inRun && job != null && job.Length != 0)
            {
                // Inside a literal block scalar every line belongs to the script, including comment-shaped ones; a blank line belongs to it only if the block continues.
                var indented = line.StartsWith("          ", StringComparison.Ordinal);
                var continues = line.Trim().Length == 0 && lines.Skip(index + 1).FirstOrDefault(l => l.Trim().Length != 0)?.StartsWith("          ", StringComparison.Ordinal) == true;
                if (indented || continues) { jobLines[job].Add(line); continue; }
                inRun = false;
            }
            if (line.TrimStart().StartsWith('#') || line.Trim().Length == 0) continue;
            if (job == null)
            {
                if (topLevel.Contains(line, StringComparer.Ordinal)) { seenTop.Add(line); if (line == "jobs:") job = string.Empty; continue; }
                Add($"line {index + 1}: unrecognized top-level line [{line}]");
                continue;
            }
            if (JobKey.Match(line) is { Success: true } key) { job = key.Groups[1].Value; if (!jobLines.TryAdd(job, [])) Add($"duplicate job {job}"); inRun = false; continue; }
            if (job.Length == 0) { Add($"line {index + 1}: content before the first job [{line}]"); continue; }
            jobLines[job].Add(line);
            if (line == "        run: |") inRun = true;
        }
        foreach (var required in topLevel) if (!seenTop.Contains(required)) Add($"missing line [{required}]");
        if (!seenTop.SequenceEqual(topLevel)) Add("top-level lines repeated, missing or reordered (the on: structure must be exactly the expected one)");
        if (!jobLines.Keys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(Jobs.Select(j => j.Id).OrderBy(k => k, StringComparer.Ordinal))) Add("job set is not exactly " + string.Join(", ", Jobs.Select(j => j.Id)));
        foreach (var (id, command, needs, timeout) in Jobs)
        {
            if (!jobLines.TryGetValue(id, out var body)) continue;
            var expected = new List<string> { "    runs-on: ubuntu-24.04", $"    timeout-minutes: {timeout}" };
            if (needs != null) expected.Add($"    needs: {needs}");
            expected.AddRange(["    steps:"]);
            var head = body.Take(expected.Count).ToList();
            if (!head.OrderBy(l => l, StringComparer.Ordinal).SequenceEqual(expected.OrderBy(l => l, StringComparer.Ordinal))) Add($"job {id}: header must be exactly runs-on ubuntu-24.04, timeout-minutes {timeout}{(needs != null ? ", needs " + needs : string.Empty)}, steps");
            var steps = body.Skip(expected.Count).ToList();
            var shape = new List<string>();
            var commands = new List<string>();
            for (var i = 0; i < steps.Count; i++)
            {
                var line = steps[i];
                if (Uses.IsMatch(line)) shape.Add("uses");
                else if (line == "        with:") shape.Add("with");
                else if (line == "          persist-credentials: false") shape.Add("persist");
                else if (StepName.IsMatch(line)) shape.Add("name");
                else if (line == "        run: |")
                {
                    shape.Add("run");
                    for (i++; i < steps.Count && steps[i].StartsWith("          ", StringComparison.Ordinal); i++) commands.Add(steps[i].Trim());
                    i--;
                }
                else Add($"job {id}: unrecognized line [{line}]");
            }
            if (!shape.SequenceEqual(["uses", "with", "persist", "name", "run", "name", "run", "name", "run"])) Add($"job {id}: steps must be checkout (persist-credentials: false), bootstrap, facts, runner command");
            var bootstrapCount = commands.Count(c => c == bootstrap);
            var runnerCommands = commands.Where(c => Runner.IsMatch(c)).ToList();
            if (bootstrapCount != 1) Add($"job {id}: the bootstrap command must appear exactly once and equal the README line with linux-x64");
            if (!runnerCommands.SequenceEqual([$"artifacts/runner/linq-runner {command}"])) Add($"job {id}: must run exactly 'artifacts/runner/linq-runner {command}'");
            foreach (var other in commands.Where(c => c != bootstrap && !Runner.IsMatch(c) && !FactCommands.Contains(c))) Add($"job {id}: run command outside the closed list [{other}]");
            foreach (var expression in commands.Where(c => c.Contains("${{", StringComparison.Ordinal))) Add($"job {id}: expression inside a run block [{expression}]");
        }
        return violations;
    }
}
