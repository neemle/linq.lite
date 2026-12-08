using System.Globalization;

namespace LinqRunner;

// The self-check of the machine-code section of the benchmark report (LINQ-98, Instr.cs): planted callgrind profiles, symbol tables and listings, each negative with its positive control. No engine, no valgrind.
internal static partial class SelfCheck
{
    private const string ProfileHead = "# callgrind format\nversion: 1\ncreator: callgrind-3.25.1\ncmd: /measure/lib instr x 2\npositions: instr\nevents: Ir\n";

    private static string SampleProfile(string summary = "summary: 50") =>
        ProfileHead + summary + "\n\nob=(1) /measure/lib\nfl=(1) ???\nfn=(1) 0x0000000000401000\n0x401000 10\n+4 10\n+4 10\ncfn=(2) 0x0000000000402000\ncalls=1 0x402000\n+4 15\n+4 5\n\nfn=(2) 0x0000000000402000\n0x402000 10\n* 5\n";

    private static Instr.Side PlantedSide(double ir, double calls = 0, double indirect = 0, double allocation = 0, string status = "") =>
        new(status, ir, [new Instr.Hot("sym", ir, 10)], 10, new Instr.Mix(ir, calls, indirect, allocation, 0, 0), new Instr.Mix(10, 0, 0, 0, 0, 0), [], []);

    private static void InstrChecks()
    {
        // The profile: self cost per instruction address; the line after calls= is the cost of the callee and not self cost; `*` repeats the address; the sum must equal the stated total.
        var (profile, error) = Instr.ParseProfile(SampleProfile());
        Require(profile != null && profile.Total == 50 && profile.Executed[0x401000] == 10 && profile.Executed[0x401004] == 10 && profile.Executed[0x401008] == 10 && !profile.Executed.ContainsKey(0x40100c) && profile.Executed[0x401010] == 5 && profile.Executed[0x402000] == 15, "positive control: the planted profile was not read: " + error);
        Require(Instr.ParseProfile(SampleProfile("summary: 51")).Profile == null, "a profile whose self costs differ from its total was accepted");
        Require(Instr.ParseProfile(SampleProfile("summary: 50").Replace("summary: 50\n", string.Empty)).Profile == null, "a profile without a total was accepted");
        Require(Instr.ParseProfile(SampleProfile().Replace("positions: instr", "positions: line")).Profile == null, "a profile without instr positions was accepted");
        Require(Instr.ParseProfile(SampleProfile().Replace("events: Ir", "events: Dr")).Profile == null, "a profile without the Ir event was accepted");
        Require(Instr.ParseProfile(SampleProfile().Replace("+4 10", "+zz 10")).Profile == null, "an unreadable position was accepted");
        Require(Instr.ParseProfile(SampleProfile().Replace("0x401000 10", "0x401000")).Profile == null, "a cost line without a cost was accepted");
        var withLines = Instr.ParseProfile(ProfileHead.Replace("positions: instr", "positions: instr line") + "totals: 7\nfn=(1) f\n0x10 3 4\n+2 * 3\n").Profile;
        Require(withLines != null && withLines.Executed[0x10] == 4 && withLines.Executed[0x12] == 3, "a profile with instr and line positions was not read");
        Pass("callgrind profile: self cost per instruction address (call costs, relative and repeated positions), the sum checked against the stated total, five malformed profiles refused");

        // Per operation: the difference of two profiles over the extra iterations; the start-up and the noise below half an execution drop out.
        var few = new Instr.Profile(new Dictionary<ulong, long> { [0x1000] = 20, [0x2000] = 500, [0x3000] = 7 }, 527);
        var more = new Instr.Profile(new Dictionary<ulong, long> { [0x1000] = 120, [0x2000] = 500, [0x3000] = 9, [0x4000] = 10 }, 639);
        var perOperation = Instr.PerOperation(few, more, 2, 12);
        Require(perOperation.Count == 2 && perOperation[0x1000] == 10 && perOperation[0x4000] == 1, "per-operation difference: " + string.Join(", ", perOperation.Select(p => $"{p.Key:x}={p.Value}")));
        Pass("per-operation profile: the loop is kept (10 per operation), start-up (equal in both runs) and noise (0.2 per operation) are dropped");

        // Symbols, the listing and the hot set.
        const string Nm = "0000000000401000 0000000000000040 T LinqLiteGenerated__Query1\n0000000000402000 0000000000000020 t helper_fn\n0000000000403000 0000000000000010 T RhpNewArray\n0000000000404000 0000000000000030 T S_P_CoreLib_System_Linq_Enumerable__Count\n0000000000500000 0000000000000008 d some_data\n0000000000501000 0000000000000000 T empty\n";
        var symbols = Instr.ParseSymbols(Nm);
        Require(symbols.Count == 4 && Instr.Find(symbols, 0x401000)?.Name == "LinqLiteGenerated__Query1" && Instr.Find(symbols, 0x40103f)?.Name == "LinqLiteGenerated__Query1" && Instr.Find(symbols, 0x401040) == null && Instr.Find(symbols, 0x500000) == null, "symbol table");
        const string Listing = "\nDisassembly of section .text:\n\n0000000000401000 <LinqLiteGenerated__Query1>:\n  401000:\tpush   %rbp\n  401001:\txor    %eax,%eax\n  401003:\tadd    (%rdi,%rcx,4),%eax\n  401006:\tcmp    %esi,%ecx\n  401008:\tjl     401003 <x+0x3>\n  40100a:\tcall   403000 <RhpNewArray>\n  40100f:\tcall   *%rax\n  401011:\tcall   402000 <helper_fn>\n  401016:\tvpaddd %ymm0,%ymm1,%ymm1\n  40101b:\taddss  %xmm0,%xmm1\n  40101f:\tmovdqu (%rdi),%xmm0\n  401023:\tret\n\n0000000000402000 <helper_fn>:\n  402000:\tret\n\n0000000000403000 <RhpNewArray>:\n  403000:\tret\n";
        var hot = new Dictionary<ulong, double> { [0x401003] = 100, [0x401006] = 100, [0x401008] = 100, [0x40100a] = 1, [0x40100f] = 1, [0x401011] = 1, [0x401016] = 100, [0x401023] = 1, [0x402000] = 1, [0x403000] = 1 };
        var starts = Instr.InstructionAddresses(Listing);
        Require(starts.Length == 14 && starts[0] == 0x401000 && starts[^1] == 0x403000, "instruction starts of the listing: " + starts.Length);
        var side = Instr.Analyze(hot, symbols, Listing, starts);
        Require(side.Available && side.Symbols.Count == 1 && side.Symbols[0].Name == "LinqLiteGenerated__Query1" && side.Symbols[0].StaticInstructions == 12 && side.StaticInstructions == 12, "hot set: " + side.Status + " " + string.Join(",", side.Symbols.Select(h => h.Name + ":" + h.StaticInstructions)));
        Require(side.Dynamic.Calls == 3 && side.Dynamic.Indirect == 1 && side.Dynamic.Allocation == 1 && side.Dynamic.Branches == 100 && side.Dynamic.Vector == 100 && side.PerOperation == 406, $"dynamic mix: {side.Dynamic} {side.PerOperation}");
        Require(side.Static.Calls == 3 && side.Static.Indirect == 1 && side.Static.Allocation == 1 && side.Static.Branches == 1 && side.Static.Vector == 2, $"static mix: {side.Static}");
        Require(side.AllocationTargets.SequenceEqual(["RhpNewArray"]) && side.CallTargets.SequenceEqual(["helper_fn"]), "call targets");
        var shifted = Instr.Analyze(hot.ToDictionary(p => p.Key + 0x7f2a000, p => p.Value), symbols, Listing, starts);
        Require(shifted.Available && shifted.StaticInstructions == 12 && shifted.Dynamic.Calls == 3, "an executable loaded at the base of a position-independent executable was not mapped: " + shifted.Status);
        var lost = Instr.Analyze(hot.ToDictionary(p => p.Key * 7 + 3, p => p.Value), symbols, Listing, starts);
        Require(!lost.Available && lost.Status.Contains("no load address", StringComparison.Ordinal), "addresses that are not the instructions of the binary under any load address gave a result: " + lost.Status);
        Require(!Instr.Analyze(new Dictionary<ulong, double>(), symbols, Listing, starts).Available && !Instr.Analyze(null, symbols, Listing, starts).Available, "no profile gave a result");
        Pass("hot code: symbols located by execution, instructions counted per symbol (12 static), dynamic and static mixes (calls, indirect, allocation by symbol name, branches, vector), a page-aligned load address found from the data (0 and 0x7f2a000), addresses that fit no load address and an empty profile refused");

        // The classification, instruction by instruction.
        (string Mnemonic, string Operands, Instr.Kind Expected)[] table =
        [
            ("call", "*%rax", Instr.Kind.Call | Instr.Kind.Indirect), ("callq", "*0x8(%rax)", Instr.Kind.Call | Instr.Kind.Indirect), ("call", "402000 <helper_fn>", Instr.Kind.Call), ("call", "403000 <RhpNewArray>", Instr.Kind.Call | Instr.Kind.Allocation),
            ("jmp", "*%rax", Instr.Kind.IndirectJump), ("jmp", "401200 <x>", Instr.Kind.None), ("je", "401200", Instr.Kind.Branch), ("jne", "401200", Instr.Kind.Branch), ("jae", "401200", Instr.Kind.Branch),
            ("bl", "402000", Instr.Kind.Call), ("blr", "x8", Instr.Kind.Call | Instr.Kind.Indirect), ("br", "x16", Instr.Kind.IndirectJump), ("b.eq", "401200", Instr.Kind.Branch), ("cbz", "x0, 401200", Instr.Kind.Branch),
            ("vpaddd", "%ymm0,%ymm1,%ymm2", Instr.Kind.Vector), ("pxor", "%xmm0,%xmm0", Instr.Kind.Vector), ("movdqu", "(%rdi),%xmm0", Instr.Kind.Vector), ("vmovdqu", "(%rdi),%ymm0", Instr.Kind.Vector), ("vpabsd", "%ymm0,%ymm1", Instr.Kind.Vector),
            ("addps", "%xmm0,%xmm1", Instr.Kind.Vector), ("addss", "%xmm0,%xmm1", Instr.Kind.None), ("movsd", "(%rax),%xmm0", Instr.Kind.None), ("cvtsi2sd", "%rax,%xmm0", Instr.Kind.None), ("movd", "%xmm0,%eax", Instr.Kind.None), ("ucomisd", "%xmm1,%xmm0", Instr.Kind.None),
            ("mov", "%rax,%rbx", Instr.Kind.None), ("push", "%rbp", Instr.Kind.None), ("ret", "", Instr.Kind.None), ("lea", "0x8(%rax),%rcx", Instr.Kind.None),
        ];
        foreach (var (mnemonic, operands, expected) in table)
            Require(Instr.Classify(new Instr.Ins(mnemonic, operands), symbols, out _) == expected, $"classification of [{mnemonic} {operands}]: {Instr.Classify(new Instr.Ins(mnemonic, operands), symbols, out _)} instead of {expected}");
        const string Prefixed = "  401000:\tnotrack jmp *%rax";
        Require(Instr.TryAddress(Prefixed, out var address, out var start) && address == 0x401000 && Instr.ParseInstruction(Prefixed.AsSpan(start)) is { Mnemonic: "jmp", Operands: "*%rax" }, "prefix handling");
        Require(Instr.ParseInstruction("lock cmpxchg %rcx,(%rdx)") is { Mnemonic: "cmpxchg" } && Instr.ParseInstruction("call   401000 <foo>   # 5 <bar>") is { Mnemonic: "call", Operands: "401000 <foo>" } && !Instr.TryAddress("0000000000401000 <foo>:", out _, out _) && !Instr.TryAddress("Disassembly of section .text:", out _, out _), "instruction text parsing");
        Pass($"instruction classification: {table.Length} instructions (x86-64 and AArch64: direct, indirect and allocation calls, indirect jumps, branches, packed against scalar vector instructions), prefixes and comments");

        // The verdict: one planted pair for each outcome and for each reason.
        Require(Instr.Judge(PlantedSide(100, 1), PlantedSide(500, 20, 10, 1)).Verdict == "leaner", "leaner pair");
        var notLess = Instr.Judge(PlantedSide(400, 1), PlantedSide(300, 1));
        Require(notLess.Verdict == "not leaner" && notLess.Reasons.Any(r => r.Contains("instructions per operation", StringComparison.Ordinal)), "more instructions");
        var moreCalls = Instr.Judge(PlantedSide(100, 9), PlantedSide(500, 2));
        Require(moreCalls.Verdict == "not leaner" && moreCalls.Reasons.Count == 1 && moreCalls.Reasons[0].Contains("calls per operation", StringComparison.Ordinal), "more calls");
        Require(Instr.Judge(PlantedSide(100, 1, 5), PlantedSide(500, 1, 0)).Reasons.Any(r => r.Contains("indirect", StringComparison.Ordinal)), "more indirect calls");
        Require(Instr.Judge(PlantedSide(100, 1, 0, 2), PlantedSide(500, 1, 0, 1)).Reasons.Any(r => r.Contains("allocation", StringComparison.Ordinal)), "more allocation calls");
        Require(Instr.Judge(PlantedSide(300, 1), PlantedSide(300, 1)).Verdict == "same" && Instr.Judge(PlantedSide(299, 1), PlantedSide(300, 1)).Verdict == "same", "equal code");
        Require(Instr.Judge(PlantedSide(0, status: "no profile"), PlantedSide(5)).Verdict == "no verdict" && Instr.Judge(PlantedSide(5), PlantedSide(0, status: "x")).Verdict == "no verdict", "no verdict");
        Pass("verdict per workload: leaner, same, and not leaner by instructions, calls, indirect calls and allocation calls, each with its reason; a side without a profile gives no verdict");

        // The section lists the workloads where the library side is not leaner, both sides of every workload, and states the call targets counted as allocations.
        var rows = new List<Instr.Row>
        {
            new("good-row", "Compiled", PlantedSide(100, 1), PlantedSide(500, 20, 10, 1)),
            new("bad-row", "Compiled", PlantedSide(400, 3), PlantedSide(300, 1)),
            new("equal-row", "Fallback", PlantedSide(300, 1), PlantedSide(300, 1)),
            new("lost-row", "Compiled", PlantedSide(0, status: "the callgrind profile was refused: x"), PlantedSide(5)),
        };
        var section = Instr.Section(rows, "measured for 3 of 4 workloads");
        Require(section.Contains("### Workloads where the library side is not leaner", StringComparison.Ordinal) && section.Contains("- bad-row (Compiled): not leaner;", StringComparison.Ordinal) && section.Contains("- equal-row (Fallback): same;", StringComparison.Ordinal) && !section.Contains("- good-row", StringComparison.Ordinal)
            && section.Contains("| bad-row | library |", StringComparison.Ordinal) && section.Contains("| bad-row | plain |", StringComparison.Ordinal) && section.Contains("Without a verdict: lost-row", StringComparison.Ordinal) && section.Contains("| lost-row | library | unavailable:", StringComparison.Ordinal), "the section: " + section);
        Require(Instr.Section(rows.Take(1).ToList(), "x").Contains("None.", StringComparison.Ordinal) && Instr.Section([], "unavailable: x").Contains("No workload has a profile", StringComparison.Ordinal), "section without a weak row or without rows");
        Pass("machine-code section: both sides of every workload, the workloads where the library is not leaner listed by name with the reasons, 'None.' when there are none, rows without a profile named");
    }
}
