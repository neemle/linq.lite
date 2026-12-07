# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: f34d46ffeff15e400a25a438f0eeb267d2d4baae
- run: 47853458557 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-07 15:27:07
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: Intel(R) Xeon(R) 6975P-C, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | 1893.0 | 8447.6 | 1901.4 | 8475.7 | 4.46x | 0.000 | 144.000 | 75 / 74 | 39298 / 8592 |
| where-select-toarray | filter/project/aggregate | 2289.4 | 10900.3 | 2303.2 | 10977.6 | 4.77x | 2024.000 | 2168.000 | 61 / 74 | 26782 / 6643 |
| orderby-toarray | sort | 28565.9 | 28595.1 | 29058.8 | 28875.5 | 0.99x | 8128.000 | 16288.000 | 72 / 73 | 2478 / 2547 |
| orderby-first | sort | 1568.7 | 23076.5 | 1571.3 | 23114.0 | 14.71x | 0.000 | 12264.000 | 75 / 75 | 47720 / 3228 |
| distinct-toarray | set operators | 6179.5 | 20713.3 | 6216.5 | 20949.8 | 3.37x | 21792.000 | 62680.000 | 75 / 74 | 11986 / 3475 |
| intersect-toarray | set operators | 7759.2 | 14198.1 | 7801.9 | 14230.6 | 1.82x | 10512.000 | 10640.000 | 74 / 75 | 9545 / 5257 |
| except-count | set operators | 10234.9 | 13903.5 | 10307.3 | 13981.1 | 1.36x | 26192.000 | 26320.000 | 75 / 75 | 7340 / 5321 |
| join-toarray | join | 23358.5 | 32322.9 | 23439.2 | 32493.4 | 1.39x | 56344.000 | 56536.000 | 74 / 75 | 3104 / 2281 |
| join-count | join | 21886.0 | 26951.3 | 22015.2 | 27021.5 | 1.23x | 52320.000 | 52512.000 | 75 / 74 | 3410 / 2721 |
| groupby-select-key | group-by | 13068.5 | 19305.4 | 13180.8 | 19413.6 | 1.47x | 32016.000 | 32176.000 | 75 / 75 | 5668 / 3871 |
| groupby-count | group-by | 12862.8 | 17420.6 | 12895.1 | 17483.0 | 1.36x | 31600.000 | 31704.000 | 74 / 75 | 5733 / 4198 |
| todictionary | ToDictionary | 7608.3 | 6547.5 | 7701.1 | 6582.1 | 0.85x | 22192.000 | 22192.000 | 74 / 73 | 9565 / 11011 |
| sum-selector | numeric terminals | 1043.7 | 4429.8 | 1046.1 | 4434.6 | 4.24x | 0.000 | 32.000 | 75 / 75 | 71865 / 16920 |
| average-selector | numeric terminals | 1050.4 | 4435.2 | 1051.0 | 4438.1 | 4.22x | 0.000 | 32.000 | 75 / 75 | 71309 / 16836 |
| max-selector | numeric terminals | 1575.5 | 4772.7 | 1577.3 | 4782.6 | 3.03x | 0.000 | 32.000 | 74 / 75 | 47547 / 15668 |
| any-predicate | search terminals | 345.8 | 347.2 | 346.0 | 348.2 | 1.01x | 0.000 | 0.000 | 75 / 75 | 216955 / 215500 |
| first-predicate | search terminals | 266.1 | 271.1 | 266.4 | 272.1 | 1.02x | 0.000 | 0.000 | 75 / 75 | 282077 / 276199 |
| count-predicate | search terminals | 1652.5 | 1439.8 | 1657.3 | 1443.1 | 0.87x | 0.000 | 0.000 | 75 / 73 | 45130 / 50832 |
| aggregate-seed | search terminals | 1048.2 | 1291.4 | 1049.5 | 1305.5 | 1.24x | 0.000 | 0.000 | 75 / 75 | 71110 / 57683 |

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 23401 | 83728 | 3.58x |
| where-select-toarray | 25136 | 94582 | 3.76x |
| orderby-toarray | 555448 | 548112 | 0.99x |
| orderby-first | 26054 | 483476 | 18.56x |
| distinct-toarray | 100740 | 232238 | 2.31x |
| intersect-toarray | 130095 | 185858 | 1.43x |
| except-count | 152476 | 208424 | 1.37x |
| join-toarray | 300982 | 389294 | 1.29x |
| join-count | 286201 | 370364 | 1.29x |
| groupby-select-key | 173559 | 218031 | 1.26x |
| groupby-count | 170775 | 204053 | 1.19x |
| todictionary | 101538 | 101661 | 1.00x |
| sum-selector | 10042 | 46125 | 4.59x |
| average-selector | 13059 | 47136 | 3.61x |
| max-selector | 23059 | 55134 | 2.39x |
| any-predicate | 3908 | 3920 | 1.00x |
| first-predicate | 3265 | 3532 | 1.08x |
| count-predicate | 13046 | 12555 | 0.96x |
| aggregate-seed | 10049 | 11057 | 1.10x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 5060 instructions in 138 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 5317 instructions in 137 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_Program__Bench | 635 |
| LinqLiteDemo_Program__Workloads | 460 |
| LinqLiteDemo_Program__Main | 343 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 262 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 193 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 147 |
| LinqLiteDemo_HardwareCounters__TryOpen | 144 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 135 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 106 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 101 |
| LinqLiteDemo_Program_Workload__GetHashCode | 95 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 77 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 73 |
| LinqLiteDemo_HardwareCounters__PerfEventOpen | 68 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__7 | 64 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__8 | 64 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 59 |
| LinqLiteDemo_Program_Workload__PrintMembers | 58 |
| LinqLiteDemo__Module___StartupCodeMain | 58 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 57 |
| LinqLiteDemo_HardwareCounters__Read | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 54 |
| LinqLiteDemo_HardwareCounters__Open | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_Program_Workload__Equals_0 | 49 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 46 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__11 | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__0 | 43 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__1 | 43 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__9 | 43 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 42 |
| LinqLiteDemo_Program_Workload__ToString | 41 |
| LinqLiteDemo_HardwareCounters__Dispose | 40 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__2 | 39 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 38 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
