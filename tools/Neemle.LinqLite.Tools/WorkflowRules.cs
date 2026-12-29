using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal static class WorkflowRules
{
    private const string Retention = "retention-days: 7";

    private const string NotCancelled = "    if: ${{ !cancelled() }}";

    private const string TestsPassed = "    if: ${{ !cancelled() && needs.test.result == 'success' }}";

    private const string Builds = @"docker\s+(buildx\s+)?build|dotnet\s+(build|publish|pack|msbuild)"
        + @"|samples/Demo|--\s+(demo-aot|demo-jit|consumer|measure-compact|emit-for-scan|docker-build)\b";

    public static IEnumerable<string> Problems(string file, string[] lines)
    {
        var jobs = WorkflowJobs.Read(lines);
        return Uploads(file, lines)
            .Concat(UnitsTable(file, jobs))
            .Concat(Gate(file, jobs, "oracle", ["oracle-leg"]))
            .Concat(Gate(file, jobs, "oracle-aot", ["oracle", "oracle-aot-leg"]))
            .Concat(Gate(file, jobs, "measure", ["measure-leg"]))
            .Concat(Results(file, jobs, "measure"))
            .Concat(new[] { "demo-aot", "demo-compact", "measure-leg", "instr-leg", "stack" }
                .SelectMany(job => Both(file, jobs, job)))
            .Concat(Consumer(file, jobs, "measure-leg"))
            .Concat(Consumer(file, jobs, "instr-leg"))
            .Concat(Kept(file, lines))
            .Concat(Shell(file, lines));
    }

    public static IEnumerable<string> Deletions(string file, string[] lines)
    {
        return lines
            .Select((line, at) => (Text: line, Number: at + 1))
            .Where(line => Regex.IsMatch(line.Text, @"\bactions:\s*['""]?write\b|\bpermissions:\s*['""]?write-all\b"))
            .Select(line => $"line {line.Number} of {file} may delete Actions runs; CI deletes nothing");
    }

    private static IEnumerable<string> Shell(string file, string[] lines)
    {
        return lines
            .Select((line, at) => (Text: line, Number: at + 1))
            .Where(line => Regex.IsMatch(line.Text, @"\.sh\b"))
            .Select(line => $"line {line.Number} of {file} calls a shell script; a step calls dotnet");
    }

    private static IEnumerable<string> Uploads(string file, string[] lines)
    {
        var starts = Enumerable.Range(0, lines.Length)
            .Where(at => lines[at].StartsWith("      - ", StringComparison.Ordinal))
            .Append(lines.Length)
            .ToList();
        foreach (var (start, end) in starts.Zip(starts.Skip(1)))
        {
            var step = lines[start..end];
            var upload = Array.FindIndex(step, line => line.Contains("uses: actions/upload-artifact"));
            if (upload >= 0 && !step.Any(line => line.EndsWith(Retention, StringComparison.Ordinal)))
            {
                yield return $"upload-artifact without {Retention} at line {start + upload + 1} of {file}";
            }
        }
    }

    private static IEnumerable<string> UnitsTable(string file, WorkflowJobs jobs)
    {
        if (!jobs.Body("units-table").Contains("    continue-on-error: true"))
        {
            yield return $"job units-table is missing from {file} or lacks continue-on-error: true "
                + "(it reads the network, so it never gates)";
        }
    }

    private static IEnumerable<string> Gate(string file, WorkflowJobs jobs, string job, string[] needs)
    {
        var body = jobs.Body(job);
        var wanted = $"    needs: [{string.Join(", ", needs)}, channels]";
        if (!body.Contains(wanted) || !body.Contains(NotCancelled))
        {
            yield return $"job {job} is missing from {file} or does not need {string.Join(", ", needs)} "
                + "and run if not cancelled (it is the gate of the legs, a skipped leg must turn it red)";
        }
    }

    private static IEnumerable<string> Results(string file, WorkflowJobs jobs, string job)
    {
        var body = jobs.Body(job);
        var gated = body.Any(line => Regex.IsMatch(line, "^      - run: dotnet run .* -- needs-gate$"))
            && body.Contains("          NEEDS: ${{ toJSON(needs) }}")
            && !body.Any(line => line.Contains("continue-on-error", StringComparison.Ordinal));
        if (!gated)
        {
            yield return $"job {job} of {file} does not fail unless every job it needs succeeded "
                + "(its step is needs-gate with the results in NEEDS)";
        }
    }

    private static IEnumerable<string> Both(string file, WorkflowJobs jobs, string job)
    {
        if (!jobs.Body(job).Contains("        arch: [x64, arm64]"))
        {
            yield return $"job {job} is missing from {file} or does not run on both x64 and arm64";
        }
    }

    private static IEnumerable<string> Consumer(string file, WorkflowJobs jobs, string job)
    {
        var body = jobs.Body(job);
        if (!body.Contains("    needs: [test, demo-aot, demo-jit, channels]") || !body.Contains(TestsPassed))
        {
            yield return $"job {job} is missing from {file} or does not need test, demo-aot and demo-jit and run "
                + "if test succeeded (a failed or skipped producer must fail the consumer by name, never skip it)";
        }

        if (Regex.IsMatch(string.Join(' ', body), Builds))
        {
            yield return $"job {job} builds the Demo; only demo-aot and demo-jit build it, "
                + "the consumers download and verify";
        }
    }

    private static IEnumerable<string> Kept(string file, string[] lines)
    {
        return lines
            .Select((line, at) => (Text: line.Trim(), Number: at + 1))
            .Where(line => line.Text.StartsWith("retention-days:", StringComparison.Ordinal) && line.Text != Retention)
            .Select(line => $"line {line.Number} of {file}: every artifact is kept 7 days");
    }
}
