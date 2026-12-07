using System.Globalization;
using System.Text;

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

    private static string F(double value, int digits = 1) => value.ToString("F" + digits, CultureInfo.InvariantCulture);
    private static string Ratio(double top, double bottom) => bottom <= 0 ? "-" : F(top / bottom, 2) + "x";

    internal sealed record Counts(string Status, Dictionary<string, double> Library, Dictionary<string, double> Plain);
    internal sealed record StaticCounts(string Status, long LibraryInstructions, int LibrarySymbols, long PlainInstructions, int PlainSymbols, List<(string Name, long Instructions)> Helpers);

    internal static string Report(BenchRun library, BenchRun plain, Counts dynamic, StaticCounts stat, IReadOnlyDictionary<string, string> facts, IReadOnlyList<string> failures)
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
        text.AppendLine();
        text.AppendLine("## Time and allocation per operation");
        text.AppendLine();
        text.AppendLine($"Each workload is warmed up, calibrated so one window lasts at least the target, then measured over {library.Environment.GetValueOrDefault("windows", "?")} windows (window target {library.Environment.GetValueOrDefault("targetMs", "?")} ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.");
        text.AppendLine();
        text.AppendLine("| workload | family | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |");
        text.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
        for (var i = 0; i < library.Rows.Count; i++)
        {
            var lib = library.Rows[i]; var bcl = plain.Rows[i];
            text.AppendLine($"| {lib.Name} | {lib.Family} | {F(lib.NsMin)} | {F(bcl.NsMin)} | {F(lib.NsMedian)} | {F(bcl.NsMedian)} | {Ratio(bcl.NsMedian, lib.NsMedian)} | {F(lib.Bytes, 3)} | {F(bcl.Bytes, 3)} | {F(lib.WindowMs, 0)} / {F(bcl.WindowMs, 0)} | {lib.Iterations} / {bcl.Iterations} |");
        }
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
