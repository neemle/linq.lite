using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json;

namespace LinqRunner;

// The pure part of the NativeAOT demo and benchmark commands (LINQ-97): the ELF check, the parsing of the demo's BENCH lines, the allocation gate and the
// Markdown report. Nothing here starts a process or touches the disk, so the self-check asserts it with planted inputs.
internal static class Elf
{
    // The binary must be one static file: no PT_INTERP (no dynamic loader) and no DT_NEEDED entry (no shared library). Little-endian ELF64 only (linux x64 and arm64).
    internal static (bool Static, string Detail) Check(byte[] image)
    {
        if (image.Length < 64 || image[0] != 0x7f || image[1] != (byte)'E' || image[2] != (byte)'L' || image[3] != (byte)'F') return (false, "not an ELF file");
        if (image[4] != 2 || image[5] != 1) return (false, "not a little-endian ELF64 file");
        var headers = (long)BitConverter.ToUInt64(image, 0x20);
        var size = BitConverter.ToUInt16(image, 0x36);
        var count = BitConverter.ToUInt16(image, 0x38);
        if (size < 56 || headers <= 0 || headers + (long)size * count > image.Length) return (false, "program headers outside the file");
        var interpreter = false;
        var needed = 0;
        for (var i = 0; i < count; i++)
        {
            var at = (int)(headers + (long)size * i);
            var type = BitConverter.ToUInt32(image, at);
            if (type == 3) interpreter = true; // PT_INTERP
            if (type != 2) continue; // PT_DYNAMIC
            var offset = (long)BitConverter.ToUInt64(image, at + 8);
            var length = (long)BitConverter.ToUInt64(image, at + 32);
            if (offset < 0 || offset + length > image.Length) return (false, "dynamic section outside the file");
            for (var entry = offset; entry + 16 <= offset + length; entry += 16)
            {
                var tag = BitConverter.ToInt64(image, (int)entry);
                if (tag == 0) break; // DT_NULL
                if (tag == 1) needed++; // DT_NEEDED
            }
        }
        var machine = BitConverter.ToUInt16(image, 0x12) switch { 0x3e => "x86-64", 0xb7 => "aarch64", var other => "machine " + other.ToString(CultureInfo.InvariantCulture) };
        return interpreter || needed != 0
            ? (false, $"{machine}: " + (interpreter ? "has a program interpreter (PT_INTERP) " : string.Empty) + (needed != 0 ? $"needs {needed} shared libraries (DT_NEEDED)" : string.Empty))
            : (true, $"{machine}: no PT_INTERP, no DT_NEEDED");
    }
}

internal sealed record BenchRow(string Name, string Family, long Iterations, double NsMin, double NsMedian, double Bytes, double WindowMs, double? Instructions, double? Cycles, string Check);

internal sealed record BenchRun(Dictionary<string, string> Environment, List<BenchRow> Rows);

internal static class Bench
{
    private static double? Optional(string text) => text == "-" ? null : double.Parse(text, CultureInfo.InvariantCulture);

    // BENCH-ENV|key=value|... and BENCH|name|family|iterations|nsMin|nsMedian|bytes|windowMs|instructions|cycles|check, as printed by samples/LinqLiteDemo.
    internal static BenchRun? Parse(string output, out string error)
    {
        error = string.Empty;
        var environment = new Dictionary<string, string>(StringComparer.Ordinal);
        var rows = new List<BenchRow>();
        foreach (var raw in output.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            var fields = line.Split('|');
            try
            {
                if (fields[0] == "BENCH-ENV") foreach (var pair in fields.Skip(1)) { var parts = pair.Split('=', 2); if (parts.Length == 2) environment[parts[0]] = parts[1]; }
                else if (fields[0] == "BENCH" && fields.Length == 11)
                    rows.Add(new BenchRow(fields[1], fields[2], long.Parse(fields[3], CultureInfo.InvariantCulture), double.Parse(fields[4], CultureInfo.InvariantCulture), double.Parse(fields[5], CultureInfo.InvariantCulture),
                        double.Parse(fields[6], CultureInfo.InvariantCulture), double.Parse(fields[7], CultureInfo.InvariantCulture), Optional(fields[8]), Optional(fields[9]), fields[10]));
                else if (fields[0] == "BENCH") { error = "malformed BENCH line: " + line; return null; }
            }
            catch (FormatException) { error = "malformed BENCH line: " + line; return null; }
        }
        if (rows.Count == 0) { error = "no BENCH line in the output"; return null; }
        if (rows.Select(r => r.Name).Distinct(StringComparer.Ordinal).Count() != rows.Count) { error = "duplicate workload names"; return null; }
        return new BenchRun(environment, rows);
    }

    // Two runs of the same build, interleaved with the other build to spread host noise: per workload the best minimum and the lower median; bytes are exact and already a minimum.
    internal static BenchRun Merge(IReadOnlyList<BenchRun> runs)
    {
        var first = runs[0];
        var rows = first.Rows.Select(row =>
        {
            var same = runs.Select(r => r.Rows.First(x => x.Name == row.Name)).ToList();
            return row with { NsMin = same.Min(x => x.NsMin), NsMedian = same.Min(x => x.NsMedian), Bytes = same.Min(x => x.Bytes), WindowMs = same.Min(x => x.WindowMs), Instructions = same.Where(x => x.Instructions != null).Select(x => x.Instructions).DefaultIfEmpty(null).Min(), Cycles = same.Where(x => x.Cycles != null).Select(x => x.Cycles).DefaultIfEmpty(null).Min() };
        }).ToList();
        return new BenchRun(first.Environment, rows);
    }

    // The failing check: exact allocation of the library build must not exceed the plain build (the same rule as the efficiency fixtures of Verify.cs), and every workload must print the same checksum.
    internal static List<string> Gate(BenchRun library, BenchRun plain)
    {
        var failures = new List<string>();
        if (!library.Rows.Select(r => r.Name).SequenceEqual(plain.Rows.Select(r => r.Name))) { failures.Add("the two builds report different workloads"); return failures; }
        for (var i = 0; i < library.Rows.Count; i++)
        {
            var lib = library.Rows[i]; var bcl = plain.Rows[i];
            if (lib.Check != bcl.Check) failures.Add($"{lib.Name}: result differs (library {lib.Check}, plain {bcl.Check})");
            if (lib.Bytes > bcl.Bytes + 0.0005) failures.Add($"{lib.Name}: generated code allocates more than plain LINQ ({lib.Bytes.ToString("F3", CultureInfo.InvariantCulture)} > {bcl.Bytes.ToString("F3", CultureInfo.InvariantCulture)} bytes/op)");
        }
        return failures;
    }

    // What the build report says about each workload. A workload is one `new("name", ...` line of the demo source; the report lists every site by `<path>/Program.cs:<line>` (an absolute path in the build container). A line with a Fallback site is kept on the BCL
    // (the row then compares the BCL with itself and must not be read as a result); a line with no site at all is reported as such.
    internal sealed record SiteStatus(string Status, string Reason, bool Intentional = false, string? Tracks = null);
    internal sealed class StatusMap : Dictionary<string, SiteStatus> { }

    internal static Dictionary<string, SiteStatus> Statuses(string demoSource, string reportJson)
    {
        var lineOf = new Dictionary<string, int>(StringComparer.Ordinal);
        var intentional = new HashSet<string>(StringComparer.Ordinal);
        var handWritten = new HashSet<string>(StringComparer.Ordinal);
        var tracks = new Dictionary<string, string>(StringComparer.Ordinal);
        var lines = demoSource.Replace("\r", string.Empty).Split('\n');
        for (var i = 0; i < lines.Length; i++)
            if (Regex.Match(lines[i], "^\\s*new\\(\"([a-z0-9-]+)\",") is { Success: true } m)
            {
                lineOf[m.Groups[1].Value] = i + 1;
                // A workload that stays on the BCL on purpose says so in its own declaration (a trailing comment); nothing else, no list and no count, states it.
                if (lines[i].TrimEnd().EndsWith(IntentionalMarker, StringComparison.Ordinal)) intentional.Add(m.Groups[1].Value);
                // A workload that is no query at all, the code of one consumer shape written by hand, says so the same way: it runs the same code in both builds.
                if (lines[i].TrimEnd().EndsWith(HandWrittenMarker, StringComparison.Ordinal)) handWritten.Add(m.Groups[1].Value);
                // A compiled workload that is the query of a hand-written shape says which one: the instruction gate
                // then holds it to that row as well as to plain LINQ.
                if (Regex.Match(lines[i].TrimEnd(), "// tracks ([a-z0-9-]+)$") is { Success: true } t)
                    tracks[m.Groups[1].Value] = t.Groups[1].Value;
            }
        var sites = new Dictionary<int, List<(string Status, string Reason)>>();
        using var document = JsonDocument.Parse(reportJson);
        foreach (var query in document.RootElement.GetProperty("queries").EnumerateArray())
        {
            var location = query.GetProperty("location").GetString() ?? string.Empty;
            var colon = location.LastIndexOf(':');
            if (colon < 0 || !(location[..colon] == "Program.cs" || location[..colon].EndsWith("/Program.cs", StringComparison.Ordinal)) || !int.TryParse(location[(colon + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var line)) continue;
            if (!sites.TryGetValue(line, out var list)) sites[line] = list = [];
            list.Add((query.GetProperty("status").GetString() ?? "?", query.TryGetProperty("reason", out var reason) ? reason.GetString() ?? string.Empty : string.Empty));
        }
        var result = new Dictionary<string, SiteStatus>(StringComparer.Ordinal);
        foreach (var (name, line) in lineOf)
        {
            // A hand-written shape has no query on its line: a site there would be measured as if it were one, so it is an ambiguity, not a result.
            if (handWritten.Contains(name))
            {
                result[name] = sites.TryGetValue(line, out var written) ? new SiteStatus("ambiguous", $"{written.Count} site(s) on a line declared as a hand-written shape") : new SiteStatus("Hand-written", "no query: the same code in both builds", true);
                continue;
            }
            // One workload is one line with one query: a line with two sites cannot say which one a measurement belongs to, so it is reported as ambiguous (a failure of the evidence gate), never as a mixture.
            if (!sites.TryGetValue(line, out var list)) { result[name] = new SiteStatus("not reported", "the build report has no site on this line"); continue; }
            if (list.Count != 1) { result[name] = new SiteStatus("ambiguous", $"{list.Count} sites on this line: one workload must be exactly one query"); continue; }
            result[name] = list[0].Status == "Compiled"
                ? new SiteStatus("Compiled", list[0].Reason, intentional.Contains(name), tracks.GetValueOrDefault(name))
                : new SiteStatus("Fallback", list[0].Reason, intentional.Contains(name));
        }
        return result;
    }

    // The trailing comment of a workload declaration in the demo source that keeps that workload on the BCL on purpose (nothing to fuse: the BCL is not beaten there).
    internal const string IntentionalMarker = "// kept on the BCL by design";

    // The trailing comment of a workload declaration whose body is the code of one consumer shape of docs/design-stage-composition.md, 3.3, written by hand (no LINQ call): both builds run it as it is, the rows are read against each other and against the compiled workload they imitate.
    internal const string HandWrittenMarker = "// hand-written consumer shape";

    // Fails closed: the build report must have been read, every measured workload must have exactly one site and be Compiled unless its own declaration marks it as kept on the BCL by design, and every workload the demo
    // source declares must be measured.
    internal static List<string> StatusGate(BenchRun library, IReadOnlyDictionary<string, SiteStatus>? statuses)
    {
        var failures = new List<string>();
        if (statuses == null) { failures.Add("the build report of the library image was not read: the status of every workload is required evidence"); return failures; }
        foreach (var row in library.Rows)
        {
            if (!statuses.TryGetValue(row.Name, out var status)) { failures.Add($"{row.Name}: no `new(\"{row.Name}\", ...` line in the demo source, so no build status is attributable"); continue; }
            if (status.Status is "ambiguous" or "not reported") failures.Add($"{row.Name}: {status.Status} ({status.Reason})");
            else if (status.Status == "Fallback" && !status.Intentional) failures.Add($"{row.Name}: stays on the BCL ({status.Reason}) but its declaration does not say `{IntentionalMarker}`");
        }
        // The other direction: every workload the demo source declares must be measured. If both builds drop the same workloads (a shared filter or reporting regression) nothing else would compare them.
        foreach (var name in statuses.Keys.OrderBy(n => n, StringComparer.Ordinal)) if (library.Rows.All(r => r.Name != name)) failures.Add($"{name}: declared in the demo source but not measured (both builds are missing it)");
        return failures;
    }

    // ---- the previous report: the change since the last published measurement ----------------------------------------------------------------------------------------------

    internal sealed record PreviousRow(double? Speedup, double? BytesLibrary, double? IrRatio);
    internal sealed record Previous(string Commit, string Run, Dictionary<string, PreviousRow> Rows);

    private static double? Number(string cell) => double.TryParse(cell.Trim().TrimEnd('x'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value) ? value : null;

    // Reads the numbers the next report compares against from the Markdown of the last one (the time table and the instruction table both by their header names). Anything unreadable gives null: the delta section then
    // says there is no previous report, it never guesses. The text comes from outside this run, so every value is validated before it can reach the Markdown of this report: a workload name must look like one
    // (lower case letters, digits, hyphens), the commit and the run must look like ids, numbers must be finite. The section is informational and feeds no gate.
    internal static Previous? ParsePrevious(string markdown)
    {
        var lines = markdown.Replace("\r", string.Empty).Split('\n');
        var facts = lines.Select(l => Regex.Match(l, @"^- (commit|run): (.*)$")).Where(m => m.Success).GroupBy(m => m.Groups[1].Value).ToDictionary(g => g.Key, g => g.First().Groups[2].Value.Trim());
        string Fact(string key, string pattern) => facts.TryGetValue(key, out var value) && Regex.IsMatch(value, pattern) ? value : "unknown";
        var rows = new Dictionary<string, PreviousRow>(StringComparer.Ordinal);
        var header = Array.FindIndex(lines, l => l.StartsWith("| workload | family |", StringComparison.Ordinal));
        if (header < 0) return null;
        var names = lines[header].Split('|').Select(c => c.Trim()).ToArray();
        int speed = Array.IndexOf(names, "speedup (median)"), bytes = Array.IndexOf(names, "bytes/op (lib)");
        if (speed < 0 || bytes < 0) return null;
        static bool WorkloadName(string name) => Regex.IsMatch(name, "^[a-z0-9-]{1,64}$");
        for (var i = header + 2; i < lines.Length && lines[i].StartsWith("| ", StringComparison.Ordinal); i++)
        {
            var cells = lines[i].Split('|').Select(c => c.Trim()).ToArray();
            if (cells.Length <= Math.Max(speed, bytes) || !WorkloadName(cells[1])) continue;
            rows[cells[1]] = new PreviousRow(Number(cells[speed]), Number(cells[bytes]), null);
        }
        var irHeader = Array.FindIndex(lines, l => l.StartsWith("| workload |", StringComparison.Ordinal) && l.Contains("| Ir/op (lib) |", StringComparison.Ordinal) && l.Contains("| ratio (plain / lib) |", StringComparison.Ordinal));
        if (irHeader >= 0)
        {
            var irNames = lines[irHeader].Split('|').Select(c => c.Trim()).ToArray();
            var ratio = Array.IndexOf(irNames, "ratio (plain / lib)");
            if (ratio > 0)
                for (var i = irHeader + 2; i < lines.Length && lines[i].StartsWith("| ", StringComparison.Ordinal); i++)
                {
                    var cells = lines[i].Split('|').Select(c => c.Trim()).ToArray();
                    if (cells.Length > ratio && rows.TryGetValue(cells[1], out var row)) rows[cells[1]] = row with { IrRatio = Number(cells[ratio]) };
                }
        }
        return rows.Count == 0 ? null : new Previous(Fact(nameof(Previous.Commit).ToLowerInvariant(), "^[0-9a-f]{6,64}$"), Fact(nameof(Previous.Run).ToLowerInvariant(), @"^[0-9]{1,20}( \(attempt [0-9]{1,3}\))?$"), rows);
    }

    private static string Delta(double? before, double? now, string suffix, int digits) => (before is { } b ? F(b, digits) + suffix : "-") + " -> " + (now is { } n ? F(n, digits) + suffix : "-");

    // The rows of the change section: per workload what the previous report said and what this one says (speed-up by median time, instruction ratio plain / library, library bytes per operation).
    internal static List<string> DeltaRows(BenchRun library, BenchRun plain, Counts dynamic, Previous previous)
    {
        var result = new List<string>();
        for (var i = 0; i < library.Rows.Count; i++)
        {
            var lib = library.Rows[i]; var bcl = plain.Rows[i];
            double? speed = lib.NsMedian > 0 ? bcl.NsMedian / lib.NsMedian : null;
            double? ir = dynamic.Library.TryGetValue(lib.Name, out var l) && dynamic.Plain.TryGetValue(lib.Name, out var p) && l > 0 ? p / l : null;
            if (!previous.Rows.TryGetValue(lib.Name, out var before)) { result.Add($"| {lib.Name} | new row | {Delta(null, ir, "x", 2)} | {Delta(null, lib.Bytes, "", 3)} |"); continue; }
            result.Add($"| {lib.Name} | {Delta(before.Speedup, speed, "x", 2)} | {Delta(before.IrRatio, ir, "x", 2)} | {Delta(before.BytesLibrary, lib.Bytes, "", 3)} |");
        }
        var current = library.Rows.Select(r => r.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var gone in previous.Rows.Keys.Where(name => !current.Contains(name))) result.Add($"| {gone} | removed since the previous report | - | - |");
        return result;
    }

    // The deterministic speed check, failing closed: a COMPILED workload must have a build status and a positive, finite instruction count for both builds, and must not execute more instructions than the plain
    // build (callgrind Ir, no timing noise). A missing, zero or non-finite count is a failure, never a pass: a rewrite that does more work than the BCL should stay on the BCL, and the proof must exist.
    internal const double InstructionTolerance = 1.05;
    internal static List<string> InstructionGate(BenchRun library, Counts dynamic, IReadOnlyDictionary<string, SiteStatus>? statuses)
    {
        var failures = new List<string>();
        if (dynamic.Failures != null) failures.AddRange(dynamic.Failures);
        foreach (var row in library.Rows)
        {
            if (statuses == null || !statuses.TryGetValue(row.Name, out var status)) { failures.Add($"{row.Name}: no build status, so the instruction gate cannot tell whether it applies"); continue; }
            if (status.Status != "Compiled") continue;
            if (!dynamic.Library.TryGetValue(row.Name, out var lib) || !dynamic.Plain.TryGetValue(row.Name, out var bcl)) { failures.Add($"{row.Name}: compiled but an instruction count is missing (library {(dynamic.Library.ContainsKey(row.Name) ? "present" : "missing")}, plain {(dynamic.Plain.ContainsKey(row.Name) ? "present" : "missing")})"); continue; }
            if (!double.IsFinite(lib) || !double.IsFinite(bcl) || lib <= 0 || bcl <= 0) { failures.Add($"{row.Name}: compiled but an instruction count is not positive and finite (library {F(lib, 0)}, plain {F(bcl, 0)})"); continue; }
            if (lib > bcl * InstructionTolerance)
                failures.Add($"{row.Name}: compiled but executes more instructions than plain LINQ ({F(lib, 0)} > {F(bcl, 0)} Ir/op, tolerance {F((InstructionTolerance - 1) * 100, 0)}%): the shape should stay on the BCL");
            // A compiled row that tracks a hand-written shape (the shape the design chose for it) runs about as many
            // instructions as that shape: the same tolerance, against the library build of the hand-written row.
            if (status.Tracks is { } twin)
            {
                if (!statuses.TryGetValue(twin, out var tracked) || tracked.Status != "Hand-written")
                    failures.Add($"{row.Name}: tracks {twin}, which is no hand-written consumer shape");
                else if (!dynamic.Library.TryGetValue(twin, out var written)
                    || !double.IsFinite(written) || written <= 0)
                    failures.Add($"{row.Name}: tracks {twin} but the instruction count of {twin} is missing");
                else if (lib > written * InstructionTolerance)
                    failures.Add($"{row.Name}: executes more instructions than {twin}, "
                        + $"the hand-written shape it tracks ({F(lib, 0)} > {F(written, 0)} Ir/op, "
                        + $"tolerance {F((InstructionTolerance - 1) * 100, 0)}%)");
            }
        }
        return failures;
    }

    // Every piece of evidence the verdict needs, in one place so the self-check can plant each way it can go missing: the build report could not be obtained or read, the measurement image did not build, the
    // statuses do not match the designed fallbacks, a count is missing. Only the static disassembly is optional and is not part of it.
    internal static List<string> Evidence(BenchRun library, IReadOnlyDictionary<string, SiteStatus>? statuses, string? statusError, bool instrumented, Counts? dynamic)
    {
        var failures = new List<string>();
        if (statusError != null) failures.Add(statusError);
        failures.AddRange(StatusGate(library, statuses));
        if (!instrumented || dynamic == null) failures.Add("the measurement image (valgrind) did not build: the instruction counts of every compiled workload are required evidence");
        else failures.AddRange(InstructionGate(library, dynamic, statuses));
        return failures;
    }

    private static string F(double value, int digits = 1) => value.ToString("F" + digits, CultureInfo.InvariantCulture);
    private static string Ratio(double top, double bottom) => bottom <= 0 ? "-" : F(top / bottom, 2) + "x";

    internal sealed record Counts(string Status, Dictionary<string, double> Library, Dictionary<string, double> Plain, IReadOnlyList<string>? Failures = null, IReadOnlyList<string>? Readings = null);
    internal sealed record StaticCounts(string Status, long LibraryInstructions, int LibrarySymbols, long PlainInstructions, int PlainSymbols, List<(string Name, long Instructions)> Helpers);

    internal static string Report(BenchRun library, BenchRun plain, Counts dynamic, StaticCounts stat, IReadOnlyDictionary<string, string> facts, IReadOnlyList<string> failures, IReadOnlyDictionary<string, SiteStatus>? statuses = null, IReadOnlyList<string>? evidenceFailures = null, Previous? previous = null, bool previousRequested = false)
    {
        var text = new StringBuilder();
        text.AppendLine("# Linq.Lite measurements (NativeAOT, static, FROM scratch)");
        text.AppendLine();
        text.AppendLine("Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.");
        text.AppendLine();
        foreach (var fact in facts) text.AppendLine($"- {fact.Key}: {fact.Value}");
        text.AppendLine();
        text.AppendLine($"Gate (exact allocation, library <= plain, equal results): {(failures.Count == 0 ? "PASS" : "FAIL")}");
        foreach (var failure in failures) text.AppendLine($"- FAIL: {failure}");
        if (evidenceFailures != null)
        {
            text.AppendLine($"Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): {(evidenceFailures.Count == 0 ? "PASS" : "FAIL")}");
            foreach (var failure in evidenceFailures) text.AppendLine($"- FAIL: {failure}");
        }
        text.AppendLine();
        text.AppendLine("## Time and allocation per operation");
        text.AppendLine();
        text.AppendLine($"Each workload is warmed up, calibrated so one window lasts at least the target, then measured over {library.Environment.GetValueOrDefault("windows", "?")} windows (window target {library.Environment.GetValueOrDefault("targetMs", "?")} ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.");
        text.AppendLine();
        string StatusOf(string name) => statuses != null && statuses.TryGetValue(name, out var s) ? s.Status : statuses == null ? "unknown" : "not reported";
        text.AppendLine("| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |");
        text.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
        for (var i = 0; i < library.Rows.Count; i++)
        {
            var lib = library.Rows[i]; var bcl = plain.Rows[i];
            text.AppendLine($"| {lib.Name} | {lib.Family} | {StatusOf(lib.Name)} | {F(lib.NsMin)} | {F(bcl.NsMin)} | {F(lib.NsMedian)} | {F(bcl.NsMedian)} | {Ratio(bcl.NsMedian, lib.NsMedian)} | {F(lib.Bytes, 3)} | {F(bcl.Bytes, 3)} | {F(lib.WindowMs, 0)} / {F(bcl.WindowMs, 0)} | {lib.Iterations} / {bcl.Iterations} |");
        }
        text.AppendLine();
        text.AppendLine("## Change since the previous report");
        text.AppendLine();
        if (previous == null) text.AppendLine(previousRequested ? "No previous report could be read (the `benchmarks` branch has none yet, or it could not be fetched): there is no change to show." : "No previous report was supplied: there is no change to show.");
        else
        {
            text.AppendLine($"Previous report: commit {previous.Commit}, run {previous.Run}. Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.");
            text.AppendLine();
            text.AppendLine("| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |");
            text.AppendLine("|---|---|---|---|");
            foreach (var row in DeltaRows(library, plain, dynamic, previous)) text.AppendLine(row);
        }
        text.AppendLine();
        text.AppendLine("## Where the library is not faster");
        text.AppendLine();
        text.AppendLine("Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.");
        text.AppendLine();
        var weak = new List<string>();
        for (var i = 0; i < library.Rows.Count; i++)
        {
            var lib = library.Rows[i]; var bcl = plain.Rows[i];
            var status = StatusOf(lib.Name);
            if (status == "Hand-written") continue;
            if (status is "Fallback" or "not reported" or "ambiguous") weak.Add($"- {lib.Name}: {status}{(statuses != null && statuses.TryGetValue(lib.Name, out var why) ? " (" + why.Reason + ")" : string.Empty)}; speed-up {Ratio(bcl.NsMedian, lib.NsMedian)}, bytes {F(lib.Bytes, 3)} against {F(bcl.Bytes, 3)}");
            else if (lib.NsMedian > 0 && bcl.NsMedian / lib.NsMedian < 1.05) weak.Add($"- {lib.Name}: {(status == "Compiled" ? "compiled" : status)}, speed-up {Ratio(bcl.NsMedian, lib.NsMedian)}, bytes {F(lib.Bytes, 3)} against {F(bcl.Bytes, 3)}");
        }
        // The rows kept on the BCL run the same framework code in both builds: their spread is the noise floor of this host and of binary layout, and the yardstick for every other row.
        var floor = Enumerable.Range(0, library.Rows.Count).Where(i => StatusOf(library.Rows[i].Name) is "Fallback" or "Hand-written" && library.Rows[i].NsMedian > 0).Select(i => plain.Rows[i].NsMedian / library.Rows[i].NsMedian).ToList();
        if (floor.Count >= 2) text.AppendLine($"Noise floor of this run: the {floor.Count} rows kept on the BCL or written by hand (identical code in both builds) differ by {F(floor.Min(), 2)}x to {F(floor.Max(), 2)}x; a compiled row inside that band is not distinguishable from the BCL by time.\n");
        if (weak.Count == 0) text.AppendLine("None.");
        foreach (var line in weak) text.AppendLine(line);
        text.AppendLine();
        text.AppendLine("## CPU work per operation");
        text.AppendLine();
        text.AppendLine($"Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `{library.Environment.GetValueOrDefault("perf", "?")}`, plain `{plain.Environment.GetValueOrDefault("perf", "?")}`.");
        var anyHardware = library.Rows.Any(r => r.Instructions != null) && plain.Rows.Any(r => r.Instructions != null);
        if (!anyHardware) text.AppendLine("A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.");
        else
        {
            text.AppendLine();
            text.AppendLine("| workload | instructions/op (lib) | instructions/op (plain) | ratio | cycles/op (lib) | cycles/op (plain) | ratio |");
            text.AppendLine("|---|---|---|---|---|---|---|");
            for (var i = 0; i < library.Rows.Count; i++)
            {
                var lib = library.Rows[i]; var bcl = plain.Rows[i];
                text.AppendLine($"| {lib.Name} | {(lib.Instructions is { } a ? F(a, 0) : "-")} | {(bcl.Instructions is { } b ? F(b, 0) : "-")} | {(lib.Instructions is { } c && bcl.Instructions is { } d ? Ratio(d, c) : "-")} | {(lib.Cycles is { } e ? F(e, 0) : "-")} | {(bcl.Cycles is { } f ? F(f, 0) : "-")} | {(lib.Cycles is { } g && bcl.Cycles is { } h ? Ratio(h, g) : "-")} |");
            }
        }
        text.AppendLine();
        text.AppendLine($"Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): {dynamic.Status}");
        if (dynamic.Library.Count != 0)
        {
            text.AppendLine();
            text.AppendLine("| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |");
            text.AppendLine("|---|---|---|---|");
            foreach (var row in library.Rows.Where(r => dynamic.Library.ContainsKey(r.Name) && dynamic.Plain.ContainsKey(r.Name)))
                text.AppendLine($"| {row.Name} | {F(dynamic.Library[row.Name], 0)} | {F(dynamic.Plain[row.Name], 0)} | {Ratio(dynamic.Plain[row.Name], dynamic.Library[row.Name])} |");
            foreach (var reading in dynamic.Readings ?? [])
                text.AppendLine().AppendLine("Raw reading clamped: " + reading);
        }
        text.AppendLine();
        text.AppendLine($"Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): {stat.Status}");
        if (stat.LibrarySymbols + stat.PlainSymbols != 0)
        {
            text.AppendLine();
            text.AppendLine($"- Library build: {stat.LibraryInstructions} instructions in {stat.LibrarySymbols} Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).");
            text.AppendLine($"- Plain build: {stat.PlainInstructions} instructions in {stat.PlainSymbols} System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).");
            text.AppendLine("- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):");
            text.AppendLine();
            text.AppendLine("| helper | instructions |");
            text.AppendLine("|---|---|");
            foreach (var helper in stat.Helpers) text.AppendLine($"| {helper.Name} | {helper.Instructions} |");
        }
        text.AppendLine();
        text.AppendLine("Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.");
        return text.ToString();
    }
}
