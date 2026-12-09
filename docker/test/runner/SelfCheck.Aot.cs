using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace LinqRunner;

// The self-check, part: the NativeAOT demo and benchmark gate checks. A leaf adds its cases in a partial file of its own and marks each entry method [Case(slice, order)] (SelfCheck.cs).
internal static partial class SelfCheck
{
    // A synthetic little-endian ELF64 file: the headers, optionally a PT_INTERP, a PT_DYNAMIC with the given number of DT_NEEDED entries, and a DT_NULL.
    private static byte[] FakeElf(bool interpreter, int needed)
    {
        var headers = 1 + (interpreter ? 1 : 0);
        var dynamicAt = 64 + 56 * headers;
        var image = new byte[dynamicAt + 16 * (needed + 1)];
        new byte[] { 0x7f, (byte)'E', (byte)'L', (byte)'F', 2, 1, 1 }.CopyTo(image, 0);
        BitConverter.TryWriteBytes(image.AsSpan(16), (ushort)3); BitConverter.TryWriteBytes(image.AsSpan(18), (ushort)0x3e);
        BitConverter.TryWriteBytes(image.AsSpan(0x20), 64UL); BitConverter.TryWriteBytes(image.AsSpan(0x36), (ushort)56); BitConverter.TryWriteBytes(image.AsSpan(0x38), (ushort)headers);
        var at = 64;
        if (interpreter) { BitConverter.TryWriteBytes(image.AsSpan(at), 3U); at += 56; }
        BitConverter.TryWriteBytes(image.AsSpan(at), 2U); BitConverter.TryWriteBytes(image.AsSpan(at + 8), (ulong)dynamicAt); BitConverter.TryWriteBytes(image.AsSpan(at + 32), (ulong)(16 * (needed + 1)));
        for (var i = 0; i < needed; i++) BitConverter.TryWriteBytes(image.AsSpan(dynamicAt + 16 * i), 1L);
        return image;
    }

    private static string BenchLines(string perf, params (string Name, double Bytes, string Check)[] rows) =>
        "BENCH-ENV|arch=X64|cpus=2|windows=9|targetMs=75.000|perf=" + perf + "\n" + string.Concat(rows.Select(r => $"BENCH|{r.Name}|family|1000|10.000|12.000|{r.Bytes.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}|75.000|-|-|{r.Check}\n"));

    // LINQ-97: the pure parts of aot-demo and bench with planted inputs, and the two commands against a docker stand-in whose build step lies.
    private static void AotChecks()
    {
        Require(Elf.Check(FakeElf(false, 0)).Static, "a static ELF file was rejected");
        Require(!Elf.Check(FakeElf(true, 0)).Static, "an ELF file with a program interpreter was accepted");
        Require(!Elf.Check(FakeElf(false, 2)).Static, "an ELF file with shared library dependencies was accepted");
        Require(!Elf.Check("#!/bin/sh\n"u8.ToArray()).Static && !Elf.Check(FakeElf(false, 0)[..40]).Static, "a non-ELF or truncated file was accepted");
        Pass("ELF check: a static file passes; a program interpreter, a DT_NEEDED entry, a script and a truncated file are refused (planted files)");

        var libText = BenchLines("unavailable(instructions errno 13, cycles errno 13)", ("a", 0, "5"), ("b", 120.5, "7"));
        var plainText = BenchLines("unavailable(instructions errno 13, cycles errno 13)", ("a", 24, "5"), ("b", 120.5, "7"));
        var library = Bench.Parse(libText, out _); var plain = Bench.Parse(plainText, out _);
        Require(library != null && plain != null && library.Rows.Count == 2 && library.Environment["perf"].StartsWith("unavailable"), "BENCH lines were not parsed");
        Require(Bench.Gate(library!, plain!).Count == 0, "the allocation gate failed on a library build that allocates less or equal");
        Require(Bench.Gate(Bench.Parse(BenchLines("x", ("a", 24.5, "5"), ("b", 120.5, "7")), out _)!, plain!).Count == 1, "the allocation gate accepted a library build that allocates more");
        Require(Bench.Gate(Bench.Parse(BenchLines("x", ("a", 0, "6"), ("b", 120.5, "7")), out _)!, plain!).Count == 1, "the gate accepted a different result");
        Require(Bench.Parse("BENCH|a|b", out var parseError) == null && parseError.Length != 0 && Bench.Parse("nothing", out _) == null, "malformed benchmark output was accepted");
        var noCounts = new Bench.Counts("unavailable: planted", new Dictionary<string, double>(), new Dictionary<string, double>());
        var noStatic = new Bench.StaticCounts("unavailable: planted", 0, 0, 0, 0, []);
        var report = Bench.Report(library!, plain!, noCounts, noStatic, new Dictionary<string, string> { ["commit"] = "abc" }, ["planted failure"]);
        Require(report.Contains("Gate (exact allocation, library <= plain, equal results): FAIL") && report.Contains("unavailable: planted") && report.Contains("errno 13") && report.Contains("dynamic") && report.Contains("Static count"), "the report hides a failed gate or an unavailable measurement: " + report);
        Require(Bench.Report(library!, plain!, noCounts, noStatic, new Dictionary<string, string>(), []).Contains(": PASS"), "the report of a passing gate does not say PASS");
        Pass("benchmark: parsing, the allocation gate (failing on more bytes or a different result) and a report that states unavailable counters and labels dynamic against static");

        // The build report decides which rows are compiled and which stay on the BCL; a compiled row that runs more instructions than plain LINQ fails the deterministic gate.
        var demoSource = "x\n            new(\"a\", \"f\", () => 1),\n            new(\"b\", \"f\", () => 2),\n            new(\"c\", \"f\", () => 3),\n";
        var reportJson = "{\"queries\":[{\"location\":\"Program.cs:2\",\"status\":\"Compiled\",\"reason\":\"fused\"},{\"location\":\"/src/samples/LinqLiteDemo/Program.cs:3\",\"status\":\"Fallback\",\"reason\":\"designed\"},{\"location\":\"/src/Other.cs:4\",\"status\":\"Compiled\",\"reason\":\"x\"}]}";
        var statuses = Bench.Statuses(demoSource, reportJson);
        Require(statuses["a"].Status == "Compiled" && statuses["b"].Status == "Fallback" && statuses["b"].Reason == "designed" && statuses["c"].Status == "not reported", "the build report was attributed to the wrong workloads");
        var ir = new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 1060, ["b"] = 5000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 });
        var irFailures = Bench.InstructionGate(library!, ir, statuses);
        Require(irFailures.Count == 1 && irFailures[0].StartsWith("a:", StringComparison.Ordinal), "the instruction gate must fail a compiled row above the tolerance and ignore a row kept on the BCL");
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 1040 }, new Dictionary<string, double> { ["a"] = 1000 }), statuses).Count == 0, "the instruction gate failed within the tolerance");
        // The instruction gate fails closed: a compiled row without a count, with a plain count of zero, or without a status is a failure, not a pass.
        var okStatuses = new Dictionary<string, Bench.SiteStatus> { ["a"] = new("Compiled", "fused"), ["b"] = new("Compiled", "fused") };
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 }), okStatuses).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "a compiled row without a library instruction count passed the gate");
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 900, ["b"] = 1000 }, new Dictionary<string, double> { ["b"] = 1000 }), okStatuses).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "a compiled row without a plain instruction count passed the gate");
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 900, ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 0, ["b"] = 1000 }), okStatuses).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "a plain instruction count of zero passed the gate");
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = double.NaN, ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 }), okStatuses).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "a non-finite instruction count passed the gate");
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 900, ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 }), new Dictionary<string, Bench.SiteStatus> { ["a"] = new("Compiled", "fused") }).Any(f => f.StartsWith("b:", StringComparison.Ordinal)), "a row without a build status passed the gate");
        Require(Bench.InstructionGate(library!, new Bench.Counts("incomplete", new Dictionary<string, double> { ["b"] = 1000 }, new Dictionary<string, double> { ["b"] = 1000 }, ["a: callgrind failed on /measure/lib with 2 iterations (exit 1): planted"]), okStatuses).Any(f => f.StartsWith("a: callgrind failed", StringComparison.Ordinal)), "a failed callgrind run of one workload was dropped instead of failing the gate");
        Require(Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 1049, ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 }), okStatuses).Count == 0 && Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 1060, ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 }), okStatuses).Count == 1, "the 5% tolerance is not exact on both sides");
        // Evidence as a whole: each way a piece goes missing fails, and the complete set passes.
        var goodCounts = new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 900, ["b"] = 1000 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000 });
        var designed = new Bench.StatusMap { ["a"] = new("Compiled", "fused"), ["b"] = new("Fallback", "designed", true) };
        Require(Bench.StatusGate(library!, designed).Count == 0 && Bench.Evidence(library!, designed, null, true, new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 900 }, new Dictionary<string, double> { ["a"] = 1000 })).Count == 0, "complete evidence was refused");
        Require(Bench.Evidence(library!, designed, null, false, null).Any(f => f.Contains("measurement image")), "an instrumented image that did not build passed (the counts are required evidence)");
        Require(Bench.Evidence(library!, null, "the report image did not build", true, goodCounts).Count >= 2, "a missing build report passed");
        Require(Bench.StatusGate(library!, new Bench.StatusMap { ["a"] = new("Compiled", "fused"), ["b"] = new("Fallback", "x") }).Any(f => f.StartsWith("b:", StringComparison.Ordinal) && f.Contains("by design")), "a fallback whose declaration does not mark it passed");
        Require(Bench.StatusGate(library!, new Bench.StatusMap { ["a"] = new("Compiled", "fused"), ["b"] = new("Compiled", "x", true) }).Count == 0, "a workload that is marked but compiles was refused (the marker allows a fallback, it does not require one)");
        Require(Bench.StatusGate(library!, new Bench.StatusMap { ["a"] = new("not reported", "no site"), ["b"] = new("Fallback", "x", true) }).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "an expected-compiled row that is not reported passed");
        Require(Bench.StatusGate(library!, new Bench.StatusMap { ["a"] = new("ambiguous", "2 sites"), ["b"] = new("Fallback", "x", true) }).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "an ambiguous attribution passed");
        Require(Bench.StatusGate(library!, new Bench.StatusMap { ["b"] = new("Fallback", "x", true) }).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "a measured workload with no marker line in the source passed");
        Require(Bench.StatusGate(library!, null).Count == 1, "a missing build report passed the status gate");
        Require(Bench.StatusGate(library!, new Bench.StatusMap { ["a"] = new("Compiled", "fused"), ["b"] = new("Fallback", "x", true), ["c"] = new("Compiled", "fused") }).Any(f => f.StartsWith("c:", StringComparison.Ordinal) && f.Contains("not measured")), "a workload declared in the demo source that neither build measured passed");
        var marked = Bench.Statuses("x\n  new(\"a\", \"f\", () => 1), // kept on the BCL by design\n  new(\"b\", \"f\", () => 2),\n", "{\"queries\":[{\"location\":\"/src/Program.cs:2\",\"status\":\"Fallback\",\"reason\":\"r\"},{\"location\":\"/src/Program.cs:3\",\"status\":\"Fallback\",\"reason\":\"s\"}]}");
        Require(marked["a"].Intentional && !marked["b"].Intentional && Bench.StatusGate(library!, marked).Any(f => f.StartsWith("b:", StringComparison.Ordinal)) && !Bench.StatusGate(library!, marked).Any(f => f.StartsWith("a:", StringComparison.Ordinal)), "the marker of a workload declaration was not read, or it does not allow exactly the marked fallback");
        var twoSites = Bench.Statuses("x\n  new(\"a\", \"f\", () => 1),\n  new(\"b\", \"f\", () => 2),\n", "{\"queries\":[{\"location\":\"/src/Program.cs:2\",\"status\":\"Compiled\",\"reason\":\"r\"},{\"location\":\"/src/Program.cs:2\",\"status\":\"Fallback\",\"reason\":\"r\"},{\"location\":\"/src/Program.cs:3\",\"status\":\"Fallback\",\"reason\":\"s\"}]}");
        Require(twoSites["a"].Status == "ambiguous" && twoSites["b"].Status == "Fallback", "a line with two sites was not reported as ambiguous");
        // A hand-written consumer shape has no query on its line and needs no instruction comparison; a query on its line is an ambiguity.
        var shapes = Bench.Statuses("x\n  new(\"a\", \"f\", () => 1), // hand-written consumer shape\n  new(\"b\", \"f\", () => 2), // hand-written consumer shape\n  new(\"c\", \"f\", () => 3),\n", "{\"queries\":[{\"location\":\"/src/Program.cs:3\",\"status\":\"Compiled\",\"reason\":\"r\"},{\"location\":\"/src/Program.cs:4\",\"status\":\"Compiled\",\"reason\":\"s\"}]}");
        Require(shapes["a"].Status == "Hand-written" && shapes["b"].Status == "ambiguous" && shapes["c"].Status == "Compiled", "the marker of a hand-written consumer shape was not read, or a query on its line was not refused");
        var written = new Bench.StatusMap { ["a"] = new("Hand-written", "x", true), ["b"] = new("Hand-written", "x", true) };
        Require(Bench.StatusGate(library!, written).Count == 0 && Bench.InstructionGate(library!, new Bench.Counts("measured", new Dictionary<string, double>(), new Dictionary<string, double>()), written).Count == 0, "a hand-written consumer shape was refused by the status gate or the instruction gate");
        // A compiled row that tracks a hand-written shape is held to that row's instruction count; a missing count is a
        // failure.
        var followed = Bench.Statuses(
            "x\n  new(\"a\", \"f\", () => 1), // tracks b\n"
                + "  new(\"b\", \"f\", () => 2), // hand-written consumer shape\n",
            "{\"queries\":[{\"location\":\"/src/Program.cs:2\",\"status\":\"Compiled\",\"reason\":\"r\"}]}");
        Require(followed["a"].Tracks == "b" && followed["b"].Status == "Hand-written",
            "the tracking marker of a compiled workload was not read");
        var plainCounts = new Dictionary<string, double> { ["a"] = 2000, ["b"] = 1000 };
        List<string> Held(double compiled) => Bench.InstructionGate(library!, new Bench.Counts("measured",
            new Dictionary<string, double> { ["a"] = compiled, ["b"] = 1000 }, plainCounts), followed);
        Require(Held(1040).Count == 0, "a tracking row within the tolerance of its hand-written shape failed");
        Require(Held(1060).Any(f => f.StartsWith("a:", StringComparison.Ordinal)
                && f.Contains("the hand-written shape it tracks")),
            "a tracking row above the tolerance of its hand-written shape passed");
        var untracked = new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 1000 },
            new Dictionary<string, double> { ["a"] = 2000 });
        Require(Bench.InstructionGate(library!, untracked, followed)
                .Any(f => f.StartsWith("a: tracks b", StringComparison.Ordinal)),
            "a tracking row whose hand-written shape has no instruction count passed");
        // The tracked row is a hand-written shape: a compiled row, the tracking row itself or a name that no workload
        // has is refused, whatever the counts say.
        var measured = new Bench.Counts("measured",
            new Dictionary<string, double> { ["a"] = 1000, ["b"] = 1000, ["c"] = 1000 },
            new Dictionary<string, double> { ["a"] = 2000, ["b"] = 2000, ["c"] = 2000 });
        foreach (var target in new[] { "c", "a", "nothing" })
        {
            var aimed = new Bench.StatusMap
            {
                ["a"] = new("Compiled", "r", false, target),
                ["b"] = new("Hand-written", "x", true),
                ["c"] = new("Compiled", "r"),
            };
            var refusal = $"a: tracks {target}, which is no hand-written consumer shape";
            Require(Bench.InstructionGate(library!, measured, aimed)
                    .Any(f => f.StartsWith(refusal, StringComparison.Ordinal)), $"a row that tracks {target} passed");
        }
        // The change since the previous report: parsed from the last report's Markdown, row by row; unreadable input gives no delta, never a guess.
        var previousMarkdown = "- commit: abc123\n- run: 77 (attempt 1)\n| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) |\n|---|---|---|---|---|---|---|---|---|---|\n| a | f | Compiled | 1.0 | 2.0 | 1.0 | 2.0 | 2.00x | 24.000 | 24.000 |\n| gone | f | Compiled | 1.0 | 2.0 | 1.0 | 2.0 | 3.00x | 0.000 | 0.000 |\n\n| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |\n|---|---|---|---|\n| a | 500 | 1000 | 2.00x |\n";
        var previousParsed = Bench.ParsePrevious(previousMarkdown);
        Require(previousParsed != null && previousParsed.Commit == "abc123" && previousParsed.Run == "77 (attempt 1)" && previousParsed.Rows["a"].Speedup == 2.0 && previousParsed.Rows["a"].IrRatio == 2.0 && previousParsed.Rows["a"].BytesLibrary == 24.0, "the previous report was not read");
        Require(Bench.ParsePrevious("nothing here") == null && Bench.ParsePrevious("| workload | family |\n|---|---|\n| a | f |\n") == null, "an unreadable previous report was accepted");
        var hostileMarkdown = previousMarkdown.Replace("- commit: abc123", "- commit: [x](https://example.invalid)").Replace("| gone | f |", "| **gone** | f |");
        var hostileParsed = Bench.ParsePrevious(hostileMarkdown);
        Require(hostileParsed != null && hostileParsed.Commit == "unknown" && !hostileParsed.Rows.ContainsKey("**gone**") && hostileParsed.Rows.ContainsKey("a"), "text of a previous report that is not a name, a commit or a run id reached the comparison");
        var shiftedIr = previousMarkdown.Replace("| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |", "| workload | note | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |").Replace("| a | 500 | 1000 | 2.00x |", "| a | x | 500 | 1000 | 2.00x |");
        Require(Bench.ParsePrevious(shiftedIr) is { } shiftedParsed && shiftedParsed.Rows["a"].IrRatio == 2.0, "the instruction table was read by a fixed column instead of by its header");
        Require(Aot.IsGeneratedSymbol("LinqLiteGenerated__Query12") && Aot.IsGeneratedSymbol("LinqLiteLookup_2__GetEnumerator") && Aot.IsGeneratedSymbol("LinqLiteArrayBuilder_1__ToArray") && !Aot.IsGeneratedSymbol("LinqLiteDemo_Program__Workloads") && !Aot.IsGeneratedSymbol("S_P_CoreLib_System_Linq_Enumerable__Where"), "the static helper selection counts the demo's own code or misses a generated symbol");
        var deltaCounts = new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 400, ["b"] = 100 }, new Dictionary<string, double> { ["a"] = 1000, ["b"] = 100 });
        var deltaRows = Bench.DeltaRows(library!, plain!, deltaCounts, previousParsed!);
        Require(deltaRows.Any(r => r.StartsWith("| a | 2.00x -> ", StringComparison.Ordinal) && r.Contains("| 2.00x -> 2.50x |") && r.Contains("24.000 -> 0.000")) && deltaRows.Any(r => r.StartsWith("| b | new row |", StringComparison.Ordinal)) && deltaRows.Any(r => r.StartsWith("| gone | removed", StringComparison.Ordinal)), "the change rows are wrong: " + string.Join(" / ", deltaRows));
        var deltaReport = Bench.Report(library!, plain!, deltaCounts, noStatic, new Dictionary<string, string>(), [], null, [], previousParsed, true);
        Require(deltaReport.Contains("## Change since the previous report") && deltaReport.Contains("commit abc123") && Bench.Report(library!, plain!, deltaCounts, noStatic, new Dictionary<string, string>(), [], null, [], null, true).Contains("No previous report could be read"), "the report does not carry the change section");
        var statusReport = Bench.Report(library!, plain!, noCounts, noStatic, new Dictionary<string, string>(), [], statuses);
        Require(statusReport.Contains("| library status |") && statusReport.Contains("- b: Fallback (designed)"), "the report does not show which workloads stay on the BCL");
        Pass("benchmark: the build report names compiled, fallback and unreported workloads, the instruction gate fails a compiled row above the tolerance and ignores fallback rows, and the report lists the rows that are not faster");

        var counted = Aot.CountInstructions("0000000000001000 0000000000000010 t LinqLiteGenerated__Query1\n0000000000002000 0000000000000008 t other\n0000000000003000 0000000000000020 T LinqLiteLookup_Add\n", "    1000:\tmov\n    1004:\tret\n    2000:\tnop\n    3000:\tnop\n    3004:\tnop\n    4000:\tnop\n", n => n.Contains("LinqLite"));
        Require(counted.Instructions == 4 && counted.Symbols == 2 && counted.PerSymbol.Count == 2, "static instruction counting attributed instructions to the wrong symbols");
        Pass("static counting attributes disassembled instructions to the selected symbols only");

        // The per-call instruction figure of a workload that costs next to nothing: the difference of two process runs can read below zero (chunk-count read -3). Within the noise floor it is reported as 1 with the raw reading kept; below the floor, or
        // with a missing, zero or non-finite figure, the gate still fails.
        var negative = Aot.PerCall(1000, 970, 2, 12);
        var zero = Aot.PerCall(1000, 1000, 2, 12);
        var ordinary = Aot.PerCall(1000, 17000, 2, 12);
        var broken = Aot.PerCall(10000, 9000, 2, 12);
        Require(negative == (1, -3) && zero == (1, 0) && ordinary == (1600, 1600), "the per-call figure is wrong: " + negative + " " + zero + " " + ordinary);
        Require(broken.Value == -100 && broken.Raw == -100, "a reading below the noise floor was clamped");
        var tinyLibrary = BenchLines("x", ("a", 0, "5"));
        var tinyRun = Bench.Parse(tinyLibrary, out _)!;
        var tinyStatuses = new Dictionary<string, Bench.SiteStatus> { ["a"] = new("Compiled", "planted") };
        Bench.Counts Counted(double lib, double plain) => new("measured", new Dictionary<string, double> { ["a"] = lib }, new Dictionary<string, double> { ["a"] = plain });
        Require(Bench.InstructionGate(tinyRun, Counted(negative.Value, 16035), tinyStatuses).Count == 0, "a clamped near-zero library figure failed the gate against a plain figure of 16035");
        Require(Bench.InstructionGate(tinyRun, Counted(broken.Value, 16035), tinyStatuses).Count == 1 && Bench.InstructionGate(tinyRun, Counted(-3, 16035), tinyStatuses).Count == 1, "the gate accepted a negative figure that was not clamped");
        Require(Bench.InstructionGate(tinyRun, Counted(double.NaN, 16035), tinyStatuses).Count == 1 && Bench.InstructionGate(tinyRun, Counted(0, 16035), tinyStatuses).Count == 1 && Bench.InstructionGate(tinyRun, Counted(1, double.PositiveInfinity), tinyStatuses).Count == 1, "the gate accepted a non-finite or zero figure");
        var clamped = new Bench.Counts("measured", new Dictionary<string, double> { ["a"] = 1 }, new Dictionary<string, double> { ["a"] = 16035 }, null, ["a (library): raw reading -3.00 Ir/op, within the noise floor of 50, reported as 1"]);
        Require(Bench.Report(tinyRun, tinyRun, clamped, new Bench.StaticCounts("unavailable: planted", 0, 0, 0, 0, []), new Dictionary<string, string>(), []).Contains("raw reading -3.00"), "the report does not carry the raw reading of a clamped figure");
        Pass("instruction figures: a near-zero workload reads below zero within the noise floor and is reported as 1 with its raw reading; a reading below the floor, a missing, zero or non-finite figure still fails the gate (planted)");

        Require(Aot.NegativeControl(0, "IL3050") != null && Aot.NegativeControl(1, "error NU1301") != null && Aot.NegativeControl(1, "error IL3050: x") == null, "the negative control verdict is wrong");
        var env = new Dictionary<string, string> { ["GITHUB_ACTIONS"] = "true", ["GITHUB_EVENT_NAME"] = "push", ["GITHUB_REF"] = "refs/heads/main", ["GITHUB_SHA"] = "0123456789abcdef", ["GITHUB_RUN_ID"] = "1" };
        string? Refusal(Action<Dictionary<string, string>> change) { var copy = new Dictionary<string, string>(env); change(copy); return Aot.PublishRefusal(k => copy.GetValueOrDefault(k)); }
        Require(Refusal(_ => { }) == null, "bench-publish refused a push to main");
        Require(Refusal(e => e["GITHUB_EVENT_NAME"] = "pull_request") != null && Refusal(e => e["GITHUB_REF"] = "refs/heads/berserk-run") != null && Refusal(e => e.Remove("GITHUB_ACTIONS")) != null
            && Refusal(e => e["GITHUB_REF"] = "refs/pull/9/merge") != null && Refusal(e => e["GITHUB_EVENT_NAME"] = "workflow_dispatch") != null && Refusal(e => e.Remove("GITHUB_SHA")) != null, "bench-publish accepted a pull request, another branch, a manual run or a run outside GitHub Actions");
        Pass("bench-publish writes only for a push to main inside GitHub Actions (positive control and five refusals); the negative-control verdict needs IL3050");

        var liar = MakeTree("aot-demo-lying-build");
        var accepted = RunRunner(liar, ["aot-demo"], MakeStub("stub-aot-accepts", "build=0"));
        Require(accepted.Code != 0 && accepted.Output.Contains("negative control was accepted"), "aot-demo did not fail when the AOT-unsafe program built: " + accepted.Output);
        var refused = MakeStub("stub-aot-fails", "build=1");
        var other = RunRunner(MakeTree("aot-demo-other-failure"), ["aot-demo"], refused);
        Require(other.Code != 0 && other.Output.Contains("not with IL3050") && !Calls(refused).Any(c => c.Count > 0 && c[0] == "run"), "aot-demo trusted a negative control that failed for another reason, or ran a container: " + other.Output);
        var published = RunRunner(MakeTree("bench-publish-refusal"), ["bench-publish"], MakeStub("stub-aot-publish", "build=0"), new Dictionary<string, string> { ["GITHUB_EVENT_NAME"] = "pull_request" });
        Require(published.Code != 0 && published.Output.Contains("bench-publish refused"), "bench-publish did not refuse outside a push to main: " + published.Output);
        Pass("aot-demo fails when the AOT-unsafe negative control builds or fails for another reason (docker stand-in); bench-publish refuses a pull request");
    }
}
