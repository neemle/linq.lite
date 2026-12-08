using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LinqRunner;

// LINQ-98: the machine code of the hot path of every workload, library build against plain build. The pure part (no process, no disk): the callgrind profile per instruction address, the per-operation
// difference of two profiles, the symbol table, the disassembly of the hot symbols, the classification of an instruction (call, indirect call, allocation call, branch, vector), the verdict per workload
// and the Markdown section. Aot.cs runs the tools in the measurement image and feeds the texts to this file; the self-check asserts it with planted inputs.
//
// What is the hot method: the symbols that hold an instruction which one extra operation executes (callgrind, `--dump-instr=yes`, the profiles of a few and of more iterations, the difference divided by the
// extra operations, so the start-up of the runtime cancels). The method is located from the execution, not guessed from a name; the same rule finds the generated helper in the library build and the closure
// plus the System.Linq iterators in the plain build. Nothing here is a threshold on a count: a verdict compares the two sides of one workload in one run, and the report states the counts of that run.
internal static class Instr
{
    // ---- the profile ----------------------------------------------------------------------------------------------------------------------------------------------------

    internal sealed record Profile(Dictionary<ulong, long> Executed, long Total);

    private static bool TryNumber(string token, out ulong value)
    {
        if (token.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) return ulong.TryParse(token.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
        return ulong.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    // The callgrind output file (format of the Valgrind manual: header, `positions:`, `events:`, `fn=` blocks of cost lines, `calls=` lines whose next line is the inclusive cost of the call). Only the `instr` position and
    // the `Ir` event are read. The self cost of every instruction address is summed; the cost line that follows a `calls=` line is the cost of the callee and is not self cost. The sum must equal the total the file states.
    internal static (Profile? Profile, string Error) ParseProfile(string text)
    {
        var positions = Array.Empty<string>();
        var events = Array.Empty<string>();
        var previous = new ulong[8];
        long declared = -1;
        var executed = new Dictionary<ulong, long>();
        var afterCalls = false;
        long sum = 0;
        var number = 0;
        foreach (var raw in text.Split('\n'))
        {
            number++;
            var line = raw.TrimEnd('\r');
            if (line.Length == 0 || line[0] == '#') continue;
            if (line.StartsWith("positions:", StringComparison.Ordinal)) { positions = line[10..].Split(' ', StringSplitOptions.RemoveEmptyEntries); if (positions.Length is 0 or > 8) return (null, $"line {number}: unexpected positions"); continue; }
            if (line.StartsWith("events:", StringComparison.Ordinal)) { events = line[7..].Split(' ', StringSplitOptions.RemoveEmptyEntries); continue; }
            if (line.StartsWith("summary:", StringComparison.Ordinal) || line.StartsWith("totals:", StringComparison.Ordinal))
            {
                var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length >= 2 && long.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out var total)) declared = total;
                continue;
            }
            if (line.StartsWith("calls=", StringComparison.Ordinal)) { afterCalls = true; continue; }
            var first = line[0];
            if (!(char.IsDigit(first) || first is '+' or '-' or '*')) continue; // fn=, cfn=, ob=, fl=, version:, cmd: ... carry no cost
            if (positions.Length == 0 || events.Length == 0) return (null, $"line {number}: a cost line before the positions and events header");
            var instrColumn = Array.IndexOf(positions, "instr");
            var irColumn = Array.IndexOf(events, "Ir");
            if (instrColumn < 0) return (null, "the profile has no instr position (--dump-instr=yes was not applied)");
            if (irColumn < 0) return (null, "the profile has no Ir event");
            var tokens = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < positions.Length + events.Length) return (null, $"line {number}: too few fields");
            for (var i = 0; i < positions.Length; i++)
            {
                var token = tokens[i];
                if (token == "*") continue;
                if (token[0] is '+' or '-')
                {
                    if (!TryNumber(token[1..], out var delta)) return (null, $"line {number}: unreadable position {token}");
                    previous[i] = token[0] == '+' ? previous[i] + delta : previous[i] - delta;
                }
                else if (TryNumber(token, out var absolute)) previous[i] = absolute;
                else return (null, $"line {number}: unreadable position {token}");
            }
            if (afterCalls) { afterCalls = false; continue; }
            if (!long.TryParse(tokens[positions.Length + irColumn], NumberStyles.None, CultureInfo.InvariantCulture, out var cost)) return (null, $"line {number}: unreadable cost");
            executed[previous[instrColumn]] = executed.GetValueOrDefault(previous[instrColumn]) + cost;
            sum += cost;
        }
        if (declared < 0) return (null, "the profile states no total");
        if (sum != declared) return (null, $"the self costs sum to {sum} but the profile states {declared}");
        return (new Profile(executed, declared), string.Empty);
    }

    // The instructions that one extra operation executes, and how often: the difference of the two profiles over the extra iterations. An address that is executed less than half a time per operation is the noise of the
    // process (a collection, a lazily initialised type), not the loop.
    internal static Dictionary<ulong, double> PerOperation(Profile few, Profile more, int fewIterations, int moreIterations)
    {
        var result = new Dictionary<ulong, double>();
        var extra = (double)(moreIterations - fewIterations);
        foreach (var (address, count) in more.Executed)
        {
            var difference = (count - few.Executed.GetValueOrDefault(address)) / extra;
            if (difference >= 0.5) result[address] = difference;
        }
        return result;
    }

    // ---- symbols and disassembly ----------------------------------------------------------------------------------------------------------------------------------------

    internal sealed record Symbol(ulong Start, ulong End, string Name);

    // `nm -S -n --defined-only` of the debug file: address, size, type, name. Code symbols only (t, T, w, W) with a size.
    internal static List<Symbol> ParseSymbols(string nm)
    {
        var symbols = new List<Symbol>();
        foreach (var line in nm.Split('\n'))
        {
            var fields = line.Split(' ', 4, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length < 4 || fields[2] is not ("t" or "T" or "w" or "W")) continue;
            if (ulong.TryParse(fields[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var start) && ulong.TryParse(fields[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var size) && size != 0)
                symbols.Add(new Symbol(start, start + size, fields[3].Trim()));
        }
        symbols.Sort((a, b) => a.Start.CompareTo(b.Start));
        return symbols;
    }

    internal static Symbol? Find(IReadOnlyList<Symbol> sorted, ulong address)
    {
        int low = 0, high = sorted.Count - 1;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            if (address < sorted[middle].Start) high = middle - 1;
            else if (address >= sorted[middle].End) low = middle + 1;
            else return sorted[middle];
        }
        return null;
    }

    internal sealed record Ins(string Mnemonic, string Operands);

    private static readonly HashSet<string> Prefixes = new(StringComparer.Ordinal) { "rep", "repz", "repnz", "repe", "repne", "lock", "notrack", "bnd", "data16", "cs", "ds", "es", "ss", "fs", "gs" };

    // The address at the start of one line of `objdump -d --no-show-raw-insn` (`  401000:<tab>mnemonic operands`), and where the instruction text begins; false for every other line.
    internal static bool TryAddress(ReadOnlySpan<char> line, out ulong address, out int textStart)
    {
        address = 0; textStart = 0;
        var colon = line.IndexOf(":\t", StringComparison.Ordinal);
        if (colon <= 0 || !ulong.TryParse(line[..colon].Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out address)) return false;
        textStart = colon + 2;
        return true;
    }

    // The instruction text: prefixes are skipped, a trailing comment is cut off.
    internal static Ins? ParseInstruction(ReadOnlySpan<char> text)
    {
        var rest = text.Trim().ToString();
        if (rest.Length == 0) return null;
        var parts = rest.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var mnemonic = parts[0];
        var operands = parts.Length > 1 ? parts[1] : string.Empty;
        while (Prefixes.Contains(mnemonic) && operands.Length != 0)
        {
            var next = operands.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            mnemonic = next[0];
            operands = next.Length > 1 ? next[1] : string.Empty;
        }
        var hash = operands.IndexOf('#', StringComparison.Ordinal);
        if (hash >= 0) operands = operands[..hash].TrimEnd();
        return new Ins(mnemonic.ToLowerInvariant(), operands);
    }

    // The instructions of the given symbols, read from the whole-binary listing line by line (the listing of a NativeAOT binary is large: it is scanned, not split, and only the lines inside a wanted symbol are parsed).
    internal static Dictionary<Symbol, List<(ulong Address, Ins Instruction)>> Disassemble(string objdump, IReadOnlyList<Symbol> wanted)
    {
        var ordered = wanted.OrderBy(s => s.Start).ToList();
        var result = ordered.ToDictionary(s => s, _ => new List<(ulong, Ins)>());
        foreach (var line in objdump.AsSpan().EnumerateLines())
        {
            if (!TryAddress(line, out var address, out var start)) continue;
            var symbol = Find(ordered, address);
            if (symbol == null) continue;
            if (ParseInstruction(line[start..]) is { } instruction) result[symbol].Add((address, instruction));
        }
        return result;
    }

    // ---- the classification ---------------------------------------------------------------------------------------------------------------------------------------------

    [Flags]
    internal enum Kind { None = 0, Call = 1, Indirect = 2, Allocation = 4, Branch = 8, Vector = 16, IndirectJump = 32 }

    // The allocation helpers of the NativeAOT runtime that managed code calls to get an object or an array (RhpNewFast, RhpNewArray, RhpNewObject, RhpNewFinalizable, the aligned and the variable-size forms, RhpGcAlloc ...).
    // The report prints the call targets that were counted as allocations, so a helper missing from this rule shows up as a named target of an ordinary call.
    private static readonly Regex AllocationName = new(@"^(Rhp(New|Alloc|GcAlloc)[A-Za-z0-9_]*|RhpNewArray|__alloc\w*|S_P_CoreLib_System_Runtime_.*(AllocateArray|AllocateObject)\w*)$", RegexOptions.Compiled);

    private static readonly Regex VectorRegister = new(@"%[xyz]mm\d+|\bv\d{1,2}\.\d+[bhsd]\b", RegexOptions.Compiled);
    private static readonly Regex ScalarFloat = new(@"^(movd|movq|cvtt?s[sd]2si|cvtsi2s[sd]|cvts[sd]2s[sd]|[a-z0-9]*(ss|sd))$", RegexOptions.Compiled);

    // The kind of one instruction. x86-64 (AT&T syntax, the hosted machine) and AArch64 (a local run). The target of a direct call is resolved through the symbol table to name allocation helpers.
    internal static Kind Classify(Ins instruction, IReadOnlyList<Symbol> symbols, out string? target)
    {
        target = null;
        var m = instruction.Mnemonic;
        var o = instruction.Operands;
        var kind = Kind.None;
        if (m is "call" or "callq" or "bl" or "blr")
        {
            kind |= Kind.Call;
            if (o.StartsWith('*') || m == "blr") kind |= Kind.Indirect;
            else
            {
                var token = o.Split(' ', 2)[0];
                if (ulong.TryParse(token, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var address) && Find(symbols, address) is { } symbol)
                {
                    target = symbol.Name;
                    if (AllocationName.IsMatch(symbol.Name)) kind |= Kind.Allocation;
                }
            }
        }
        else if (m is "jmp" or "jmpq" or "br") { if (o.StartsWith('*') || m == "br") kind |= Kind.IndirectJump; }
        else if (m.StartsWith('j') || m is "loop" or "loope" or "loopne" or "cbz" or "cbnz" or "tbz" or "tbnz" || m.StartsWith("b.", StringComparison.Ordinal)) kind |= Kind.Branch;
        if (VectorRegister.IsMatch(o))
        {
            var name = m.StartsWith('v') ? m[1..] : m;
            if (name.StartsWith('p') || !ScalarFloat.IsMatch(name)) kind |= Kind.Vector;
        }
        return kind;
    }

    internal sealed record Mix(double Instructions, double Calls, double Indirect, double Allocation, double Branches, double Vector);

    private static Mix Tally(IEnumerable<(double Weight, Kind Kind)> items)
    {
        double all = 0, calls = 0, indirect = 0, allocation = 0, branches = 0, vector = 0;
        foreach (var (weight, kind) in items)
        {
            all += weight;
            if (kind.HasFlag(Kind.Call)) calls += weight;
            if (kind.HasFlag(Kind.Call) && kind.HasFlag(Kind.Indirect)) indirect += weight;
            if (kind.HasFlag(Kind.Allocation)) allocation += weight;
            if (kind.HasFlag(Kind.Branch)) branches += weight;
            if (kind.HasFlag(Kind.Vector)) vector += weight;
        }
        return new Mix(all, calls, indirect, allocation, branches, vector);
    }

    // ---- one side of one workload ---------------------------------------------------------------------------------------------------------------------------------------

    internal sealed record Hot(string Name, double PerOperation, int StaticInstructions);

    internal sealed record Side(string Status, double PerOperation, IReadOnlyList<Hot> Symbols, int StaticInstructions, Mix Dynamic, Mix Static, IReadOnlyList<string> AllocationTargets, IReadOnlyList<string> CallTargets)
    {
        internal bool Available => Status.Length == 0;
    }

    internal static Side Unavailable(string reason) => new(reason, 0, [], 0, new Mix(0, 0, 0, 0, 0, 0), new Mix(0, 0, 0, 0, 0, 0), [], []);

    // The share of the per-operation instructions that must land on an instruction of the listing for a load bias to be trusted.
    internal const double MinimumCoverage = 0.95;
    internal const double HotShare = 0.95;
    internal const int MaxHotSymbols = 8;
    private const int BiasSample = 64;

    // The addresses of the instructions of a listing (objdump of the stripped binary), in the order of the listing (ascending); the instruction starts that the load address is found against.
    internal static ulong[] InstructionAddresses(string listing)
    {
        var starts = new List<ulong>();
        foreach (var line in listing.AsSpan().EnumerateLines())
            if (TryAddress(line, out var address, out _)) starts.Add(address);
        starts.Sort();
        return starts.ToArray();
    }

    // The addresses of a profile are those of the process: a position-independent executable is loaded at an address of valgrind's choosing, a fixed one at its link address. The load bias is found from the data: it is page
    // aligned, so it is the difference between the most executed address and an instruction start with the same low twelve bits; the candidate under which the executed instructions (the most executed few dozen)
    // all land on instruction starts of the listing is the bias. None that does is a missing result, never a guess.
    internal static (ulong Bias, double Coverage) EstimateBias(IReadOnlyDictionary<ulong, double> perOperation, ulong[] starts)
    {
        if (perOperation.Count == 0 || starts.Length == 0) return (0, 0);
        var sample = perOperation.OrderByDescending(p => p.Value).ThenBy(p => p.Key).Take(BiasSample).ToList();
        var weight = sample.Sum(p => p.Value);
        var anchor = sample[0].Key;
        var best = (Bias: 0UL, Coverage: -1.0);
        foreach (var start in starts)
        {
            if (start > anchor || ((anchor - start) & 0xFFF) != 0) continue;
            var bias = anchor - start;
            double covered = 0;
            foreach (var (address, count) in sample)
                if (address >= bias && Array.BinarySearch(starts, address - bias) >= 0) covered += count;
            var coverage = covered / weight;
            if (coverage > best.Coverage) best = (bias, coverage);
        }
        return best;
    }

    // The hot symbols of the per-operation profile, their disassembly and the mixes. `listing` is the objdump of the whole stripped binary.
    internal static Side Analyze(IReadOnlyDictionary<ulong, double>? perOperation, IReadOnlyList<Symbol> symbols, string listing, ulong[] starts)
    {
        if (perOperation == null || perOperation.Count == 0) return Unavailable("no instruction is executed per operation in the profile");
        var (bias, coverage) = EstimateBias(perOperation, starts);
        if (coverage < MinimumCoverage)
            return Unavailable($"no load address puts the executed instructions on instruction starts of the binary (best {coverage.ToString("P0", CultureInfo.InvariantCulture)}; executed addresses 0x{perOperation.Keys.Min():x} to 0x{perOperation.Keys.Max():x}, code of the binary 0x{(starts.Length == 0 ? 0 : starts[0]):x} to 0x{(starts.Length == 0 ? 0 : starts[^1]):x})");
        var perSymbol = new Dictionary<Symbol, double>();
        foreach (var (address, count) in perOperation)
        {
            if (address < bias || Find(symbols, address - bias) is not { } symbol) continue;
            perSymbol[symbol] = perSymbol.GetValueOrDefault(symbol) + count;
        }
        var total = perSymbol.Values.Sum();
        if (total < MinimumCoverage * perOperation.Values.Sum()) return Unavailable($"the executed instructions are not inside the symbols of the debug file ({(total / perOperation.Values.Sum()).ToString("P0", CultureInfo.InvariantCulture)} are)");
        var hot = new List<Symbol>();
        double running = 0;
        foreach (var (symbol, count) in perSymbol.OrderByDescending(p => p.Value).ThenBy(p => p.Key.Start))
        {
            if (hot.Count >= MaxHotSymbols || running >= HotShare * total) break;
            hot.Add(symbol);
            running += count;
        }
        var disassembly = Disassemble(listing, hot);
        var instructionAt = new Dictionary<ulong, Ins>();
        foreach (var list in disassembly.Values) foreach (var (address, instruction) in list) instructionAt[address] = instruction;
        var allocations = new Dictionary<string, double>(StringComparer.Ordinal);
        var calls = new Dictionary<string, double>(StringComparer.Ordinal);
        var dynamic = new List<(double, Kind)>();
        foreach (var (address, count) in perOperation)
        {
            if (address < bias || !instructionAt.TryGetValue(address - bias, out var instruction)) continue;
            var kind = Classify(instruction, symbols, out var target);
            dynamic.Add((count, kind));
            if (target != null && kind.HasFlag(Kind.Allocation)) allocations[target] = allocations.GetValueOrDefault(target) + count;
            else if (target != null) calls[target] = calls.GetValueOrDefault(target) + count;
        }
        var statics = new List<(double, Kind)>();
        foreach (var list in disassembly.Values) foreach (var (_, instruction) in list) statics.Add((1, Classify(instruction, symbols, out _)));
        var hotRows = hot.Select(s => new Hot(s.Name, perSymbol[s], disassembly[s].Count)).ToList();
        return new Side(string.Empty, total, hotRows, hotRows.Sum(h => h.StaticInstructions), Tally(dynamic), Tally(statics),
            allocations.OrderByDescending(p => p.Value).Take(4).Select(p => p.Key).ToList(), calls.OrderByDescending(p => p.Value).Take(4).Select(p => p.Key).ToList());
    }

    // ---- the verdict ----------------------------------------------------------------------------------------------------------------------------------------------------

    // Per workload, from the two sides of the same run: the library side is leaner when it executes fewer instructions per operation and no more calls, indirect calls or allocation calls than the plain side; equal code is
    // said to be equal. Nothing is compared with a number written down in advance: the two sides are measured together.
    internal static (string Verdict, IReadOnlyList<string> Reasons) Judge(Side library, Side plain)
    {
        if (!library.Available) return ("no verdict", [$"library side: {library.Status}"]);
        if (!plain.Available) return ("no verdict", [$"plain side: {plain.Status}"]);
        var reasons = new List<string>();
        const double Epsilon = 0.01;
        if (library.PerOperation >= plain.PerOperation * 0.98) reasons.Add($"it executes {Number(library.PerOperation)} instructions per operation against {Number(plain.PerOperation)}");
        if (library.Dynamic.Calls > plain.Dynamic.Calls + Epsilon) reasons.Add($"it makes {Number(library.Dynamic.Calls)} calls per operation against {Number(plain.Dynamic.Calls)}");
        if (library.Dynamic.Indirect > plain.Dynamic.Indirect + Epsilon) reasons.Add($"it makes {Number(library.Dynamic.Indirect)} indirect calls per operation against {Number(plain.Dynamic.Indirect)}");
        if (library.Dynamic.Allocation > plain.Dynamic.Allocation + Epsilon) reasons.Add($"it makes {Number(library.Dynamic.Allocation)} allocation calls per operation against {Number(plain.Dynamic.Allocation)}");
        if (reasons.Count == 0) return ("leaner", []);
        var same = Math.Abs(library.PerOperation - plain.PerOperation) <= 0.02 * Math.Max(plain.PerOperation, 1) && library.Dynamic.Calls <= plain.Dynamic.Calls + Epsilon && library.Dynamic.Indirect <= plain.Dynamic.Indirect + Epsilon && library.Dynamic.Allocation <= plain.Dynamic.Allocation + Epsilon;
        return (same ? "same" : "not leaner", reasons);
    }

    private static string Number(double value) => value >= 100 ? value.ToString("F0", CultureInfo.InvariantCulture) : value.ToString("F1", CultureInfo.InvariantCulture);

    // ---- the report section ---------------------------------------------------------------------------------------------------------------------------------------------

    internal sealed record Row(string Name, string Status, Side Library, Side Plain);

    private static string Names(IEnumerable<Hot> symbols) => string.Join(", ", symbols.Take(3).Select(s => "`" + (s.Name.Length > 60 ? s.Name[..60] + "..." : s.Name) + "`"));

    internal static string Section(IReadOnlyList<Row> rows, string status)
    {
        var text = new StringBuilder();
        text.AppendLine("## Machine code of the hot path (NativeAOT without the library against NativeAOT with it)");
        text.AppendLine();
        text.AppendLine($"Hot code of each workload and build: {status}");
        text.AppendLine();
        text.AppendLine("The hot method is located from the execution: callgrind profiles each workload per instruction address with a few and with more iterations, and the instructions that the extra iterations execute (the difference divided by the extra operations, so the start-up of the runtime cancels) are mapped onto the symbols of the build's debug file; the symbols that hold 95% of them (at most 8) are the hot set. The dynamic columns weigh each executed instruction by how often one operation executes it (from the profile and the disassembly of the stripped binary, objdump). The static columns count the instructions of the hot symbols themselves. Both are of this run; no number here is a limit or a pin.");
        text.AppendLine();
        text.AppendLine("- calls: `call` instructions (direct and indirect); indirect: calls through a register or memory (a delegate invocation, an interface or virtual dispatch); allocation: calls whose target is a NativeAOT allocation helper (`RhpNew*`, `RhpGcAlloc*`, by symbol name; the targets counted are listed under the table); branches: conditional jumps; vector: instructions on SIMD registers that are not scalar floating point (a mnemonic heuristic, `movd`/`movq`/`*ss`/`*sd` excluded).");
        text.AppendLine();
        if (rows.Count == 0) { text.AppendLine("No workload has a profile in this run."); return text.ToString(); }
        text.AppendLine("| workload | build | hot symbols (largest first) | Ir/op | static instructions (hot set) | calls/op | indirect calls/op | allocation calls/op | branches/op | vector/op | static calls | static indirect | static vector |");
        text.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var row in rows)
            foreach (var (label, side) in new[] { ("library", row.Library), ("plain", row.Plain) })
            {
                if (!side.Available) { text.AppendLine($"| {row.Name} | {label} | unavailable: {side.Status} | | | | | | | | | | |"); continue; }
                text.AppendLine($"| {row.Name} | {label} | {Names(side.Symbols)} | {Number(side.PerOperation)} | {side.StaticInstructions} | {Number(side.Dynamic.Calls)} | {Number(side.Dynamic.Indirect)} | {Number(side.Dynamic.Allocation)} | {Number(side.Dynamic.Branches)} | {Number(side.Dynamic.Vector)} | {Number(side.Static.Calls)} | {Number(side.Static.Indirect)} | {Number(side.Static.Vector)} |");
            }
        text.AppendLine();
        text.AppendLine("### Verdict per workload (library against plain, same run)");
        text.AppendLine();
        text.AppendLine("`leaner`: fewer instructions per operation and no more calls, indirect calls or allocation calls; `same`: the same instructions per operation within 2% and no more of the three kinds of call; `not leaner`: the reasons are listed; `no verdict`: a side has no usable profile.");
        text.AppendLine();
        text.AppendLine("| workload | library status | verdict | reasons |");
        text.AppendLine("|---|---|---|---|");
        var verdicts = rows.Select(r => (Row: r, Result: Judge(r.Library, r.Plain))).ToList();
        foreach (var (row, result) in verdicts) text.AppendLine($"| {row.Name} | {row.Status} | {result.Verdict} | {string.Join("; ", result.Reasons)} |");
        text.AppendLine();
        text.AppendLine("### Workloads where the library side is not leaner");
        text.AppendLine();
        var weak = verdicts.Where(v => v.Result.Verdict is "not leaner" or "same").ToList();
        if (weak.Count == 0) text.AppendLine("None.");
        foreach (var (row, result) in weak) text.AppendLine($"- {row.Name} ({row.Status}): {result.Verdict}; {string.Join("; ", result.Reasons)}");
        var missing = verdicts.Where(v => v.Result.Verdict == "no verdict").ToList();
        if (missing.Count != 0)
        {
            text.AppendLine();
            text.AppendLine("Without a verdict: " + string.Join(", ", missing.Select(v => v.Row.Name)) + " (the reason is in the table).");
        }
        var allocationTargets = rows.SelectMany(r => new[] { r.Library, r.Plain }).SelectMany(s => s.AllocationTargets).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList();
        var callTargets = rows.SelectMany(r => new[] { r.Library, r.Plain }).SelectMany(s => s.CallTargets).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).Take(40).ToList();
        text.AppendLine();
        text.AppendLine("Call targets counted as allocations: " + (allocationTargets.Count == 0 ? "none executed per operation." : string.Join(", ", allocationTargets.Select(t => "`" + t + "`"))));
        text.AppendLine();
        text.AppendLine("Other direct call targets of the hot paths (the most executed ones of each row, to check that no allocation helper is missing from the rule above): " + (callTargets.Count == 0 ? "none." : string.Join(", ", callTargets.Select(t => "`" + (t.Length > 70 ? t[..70] + "..." : t) + "`"))));
        return text.ToString();
    }
}
