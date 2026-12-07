<!-- Raw output of one local run: artifacts/runner/linq-runner bench on an arm64 Docker Desktop host (8 logical processors), working tree at commit 21717f7 plus the uncommitted join and gating edits of batch 23, 2026-12-07. Not a hosted measurement; the instruction counts (callgrind Ir) are deterministic, the timings are one shared machine at one time. -->
# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: unknown
- run: unknown (attempt 1)
- event: unknown unknown
- date (UTC): 2026-12-07 16:22:00
- runner: unknown unknown, image unknown unknown
- cpu: unknown, 8 logical processors
- docker host architecture: Arm64
- runtime identifier: linux-musl-arm64

Gate (exact allocation, library <= plain, equal results): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 1423.8 | 8096.6 | 1436.4 | 8144.2 | 5.67x | 0.000 | 144.000 | 75 / 73 | 47994 / 8937 |
| where-select-toarray | filter/project/aggregate | Compiled | 2300.2 | 9886.5 | 2319.8 | 9925.7 | 4.28x | 2024.000 | 2168.000 | 58 / 74 | 18660 / 7531 |
| orderby-toarray | sort | Compiled | 15800.4 | 22162.0 | 16027.7 | 22375.1 | 1.40x | 8096.000 | 16288.000 | 43 / 75 | 1814 / 3383 |
| orderby-first | sort | Compiled | 1111.6 | 17041.4 | 1118.8 | 17678.3 | 15.80x | 0.000 | 12264.000 | 43 / 68 | 27829 / 3543 |
| distinct-toarray | set operators | Compiled | 4274.6 | 14820.0 | 4313.0 | 15561.1 | 3.61x | 21792.000 | 62680.000 | 49 / 71 | 8001 / 4672 |
| intersect-toarray | set operators | Compiled | 7000.7 | 13900.5 | 7169.6 | 14211.8 | 1.98x | 10512.000 | 10640.000 | 65 / 53 | 6197 / 4000 |
| except-count | set operators | Compiled | 8161.5 | 13200.2 | 8231.2 | 13394.9 | 1.63x | 26192.000 | 26320.000 | 57 / 71 | 5140 / 5369 |
| union-toarray | set operators | Compiled | 9076.7 | 19525.3 | 9193.2 | 19899.5 | 2.16x | 62688.000 | 62720.000 | 75 / 69 | 8153 / 3656 |
| join-toarray | join | Compiled | 15662.7 | 25736.7 | 17458.5 | 26370.2 | 1.51x | 56312.000 | 56536.000 | 63 / 56 | 3619 / 1539 |
| join-count | join | Compiled | 13911.2 | 21391.6 | 14210.7 | 21503.1 | 1.51x | 52288.000 | 52512.000 | 74 / 69 | 5297 / 2971 |
| groupby-select-key | group-by | Compiled | 11530.9 | 15728.7 | 11939.4 | 15792.6 | 1.32x | 32016.000 | 32176.000 | 73 / 71 | 6153 / 3360 |
| groupby-count | group-by | Compiled | 3901.7 | 14440.6 | 4550.4 | 14529.9 | 3.19x | 6000.000 | 31704.000 | 38 / 69 | 7812 / 3771 |
| todictionary | ToDictionary | Compiled | 5292.9 | 4339.1 | 6155.6 | 4349.1 | 0.71x | 22192.000 | 22192.000 | 67 / 75 | 13956 / 16112 |
| sum-selector | numeric terminals | Compiled | 1351.1 | 3487.2 | 1359.5 | 3559.0 | 2.62x | 0.000 | 32.000 | 65 / 51 | 47707 / 9359 |
| average-selector | numeric terminals | Compiled | 1086.8 | 3508.8 | 1200.9 | 3557.4 | 2.96x | 0.000 | 32.000 | 61 / 76 | 81764 / 20471 |
| max-selector | numeric terminals | Compiled | 1166.0 | 3818.4 | 1461.3 | 3820.9 | 2.61x | 0.000 | 32.000 | 64 / 75 | 64615 / 15855 |
| any-predicate | search terminals | Compiled | 438.1 | 412.2 | 492.6 | 418.8 | 0.85x | 0.000 | 0.000 | 59 / 65 | 118884 / 96196 |
| first-predicate | search terminals | Compiled | 323.8 | 262.4 | 332.7 | 267.2 | 0.80x | 0.000 | 0.000 | 63 / 76 | 171475 / 204310 |
| count-predicate | search terminals | Compiled | 1466.8 | 1389.8 | 1653.6 | 1401.8 | 0.85x | 0.000 | 0.000 | 74 / 55 | 41737 / 30318 |
| aggregate-seed | search terminals | Compiled | 1329.9 | 1301.8 | 1353.2 | 1303.3 | 0.96x | 0.000 | 0.000 | 73 / 75 | 55171 / 55472 |
| append-sum | kept on the BCL | Fallback | 8991.6 | 7240.4 | 9080.0 | 7251.5 | 0.80x | 88.000 | 88.000 | 74 / 75 | 8245 / 7696 |
| union-sum | kept on the BCL | Fallback | 17463.6 | 16958.7 | 17891.0 | 17043.8 | 0.95x | 58696.000 | 58696.000 | 75 / 75 | 4190 / 3021 |
| sequenceequal | kept on the BCL | Fallback | 47.1 | 46.4 | 47.6 | 47.6 | 1.00x | 120.000 | 120.000 | 76 / 67 | 1597594 / 1403701 |
| tolookup-count | kept on the BCL | Fallback | 7409.7 | 7345.0 | 7451.2 | 7534.8 | 1.01x | 13024.000 | 13024.000 | 76 / 58 | 10101 / 7633 |
| chunk-count | kept on the BCL | Fallback | 733.8 | 719.2 | 738.8 | 729.7 | 0.99x | 6464.000 | 6464.000 | 72 / 73 | 97629 / 102438 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- todictionary: compiled, speed-up 0.71x, bytes 22192.000 against 22192.000
- any-predicate: compiled, speed-up 0.85x, bytes 0.000 against 0.000
- first-predicate: compiled, speed-up 0.80x, bytes 0.000 against 0.000
- count-predicate: compiled, speed-up 0.85x, bytes 0.000 against 0.000
- aggregate-seed: compiled, speed-up 0.96x, bytes 0.000 against 0.000
- append-sum: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.80x, bytes 88.000 against 88.000
- union-sum: Fallback (Union is compiled only as the first step over an array with an array second operand, ToArray or ToList (Concat also before a terminal that only consumes), and no Take (BCL fallback)); speed-up 0.95x, bytes 58696.000 against 58696.000
- sequenceequal: Fallback (escaping deferred sequence may expose LINQ terminal optimizations); speed-up 1.00x, bytes 120.000 against 120.000
- tolookup-count: Fallback (ToLookup returns the lookup itself: its groups are held by user code, which can observe the BCL's grouping type (BCL fallback)); speed-up 1.01x, bytes 13024.000 against 13024.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.99x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 2, cycles errno 2)`, plain `unavailable(instructions errno 2, cycles errno 2)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 24726 | 101478 | 4.10x |
| where-select-toarray | 29178 | 115742 | 3.97x |
| orderby-toarray | 316207 | 476977 | 1.51x |
| orderby-first | 23052 | 407025 | 17.66x |
| distinct-toarray | 100280 | 249511 | 2.49x |
| intersect-toarray | 133278 | 201199 | 1.51x |
| except-count | 152821 | 218914 | 1.43x |
| union-toarray | 195351 | 319270 | 1.63x |
| join-toarray | 305251 | 440763 | 1.44x |
| join-count | 289157 | 416463 | 1.44x |
| groupby-select-key | 174696 | 230213 | 1.32x |
| groupby-count | 89108 | 213976 | 2.40x |
| todictionary | 102051 | 102168 | 1.00x |
| sum-selector | 13040 | 58152 | 4.46x |
| average-selector | 17076 | 59121 | 3.46x |
| max-selector | 23148 | 65157 | 2.81x |
| any-predicate | 4522 | 4561 | 1.01x |
| first-predicate | 3510 | 3806 | 1.08x |
| count-predicate | 14539 | 14555 | 1.00x |
| aggregate-seed | 12045 | 14052 | 1.17x |
| append-sum | 109451 | 109420 | 1.00x |
| union-sum | 312107 | 312113 | 1.00x |
| sequenceequal | 762 | 796 | 1.04x |
| tolookup-count | 152285 | 152285 | 1.00x |
| chunk-count | 15335 | 15359 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 5601 instructions in 155 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7260 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_Program__Bench | 610 |
| LinqLiteDemo_Program__Workloads | 590 |
| LinqLiteDemo_Program__Main | 392 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 313 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 246 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 184 |
| LinqLiteDemo_HardwareCounters__TryOpen | 148 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 137 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 131 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 115 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 106 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 105 |
| LinqLiteDemo_Program_Workload__GetHashCode | 90 |
| LinqLiteDemo_HardwareCounters__PerfEventOpen | 70 |
| LinqLiteDemo__Module___StartupCodeMain | 69 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 65 |
| LinqLiteDemo_HardwareCounters__Read | 59 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__8 | 57 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__9 | 57 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 53 |
| LinqLiteDemo_Program_Workload__PrintMembers | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 51 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 50 |
| LinqLiteDemo_HardwareCounters__Open | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__12 | 44 |
| LinqLiteDemo_Program_Workload__ToString | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 42 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 42 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__0 | 41 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__1 | 41 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__10 | 41 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 39 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 38 |
| LinqLiteDemo_Program_Workload__Equals_0 | 38 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__2 | 38 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__23 | 37 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
