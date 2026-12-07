# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 7c34276a472fa048db8a4a254565ff82114f30dc
- run: 47877615663 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-07 17:30:44
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: Intel(R) Xeon(R) 6975P-C, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, exactly the designed fallbacks, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 1891.5 | 8334.4 | 1893.3 | 8346.1 | 4.41x | 0.000 | 144.000 | 74 / 75 | 35367 / 8949 |
| where-select-toarray | filter/project/aggregate | Compiled | 2274.3 | 10493.3 | 2279.3 | 10543.2 | 4.63x | 2024.000 | 2168.000 | 60 / 74 | 26406 / 7051 |
| orderby-toarray | sort | Compiled | 20623.6 | 26890.8 | 20724.1 | 27065.7 | 1.31x | 8096.000 | 16288.000 | 74 / 74 | 3549 / 2746 |
| orderby-first | sort | Compiled | 1568.4 | 21428.5 | 1569.8 | 21498.0 | 13.69x | 0.000 | 12264.000 | 75 / 75 | 47844 / 3507 |
| distinct-toarray | set operators | Compiled | 6202.2 | 20344.6 | 6228.4 | 20510.9 | 3.29x | 21792.000 | 62680.000 | 74 / 74 | 11849 / 3627 |
| intersect-toarray | set operators | Compiled | 7467.0 | 14560.7 | 7491.1 | 14610.8 | 1.95x | 10512.000 | 10640.000 | 75 / 75 | 9980 / 5063 |
| except-count | set operators | Compiled | 9941.2 | 14037.1 | 10056.3 | 14126.3 | 1.40x | 26192.000 | 26320.000 | 75 / 74 | 7475 / 5271 |
| union-toarray | set operators | Compiled | 15780.0 | 25565.8 | 15875.3 | 25612.4 | 1.61x | 62688.000 | 62720.000 | 75 / 74 | 4713 / 2863 |
| join-toarray | join | Compiled | 20148.5 | 34201.1 | 20249.8 | 34232.5 | 1.69x | 56312.000 | 56536.000 | 75 / 75 | 3669 / 2184 |
| join-count | join | Compiled | 18565.0 | 28740.9 | 18612.1 | 28796.0 | 1.55x | 52288.000 | 52512.000 | 74 / 74 | 3941 / 2580 |
| groupby-select-key | group-by | Compiled | 12922.0 | 20049.5 | 12971.2 | 20302.7 | 1.57x | 32016.000 | 32176.000 | 73 / 71 | 5549 / 3505 |
| groupby-count | group-by | Compiled | 4212.1 | 18260.8 | 4224.4 | 18381.2 | 4.35x | 6000.000 | 31704.000 | 75 / 75 | 17676 / 4077 |
| todictionary | ToDictionary | Compiled | 6582.5 | 7750.1 | 6605.1 | 7822.7 | 1.18x | 22192.000 | 22192.000 | 74 / 74 | 11289 / 9521 |
| sum-selector | numeric terminals | Compiled | 1042.8 | 4438.0 | 1043.5 | 4439.7 | 4.25x | 0.000 | 32.000 | 75 / 75 | 71708 / 16901 |
| average-selector | numeric terminals | Compiled | 1301.7 | 4436.8 | 1302.0 | 4441.9 | 3.41x | 0.000 | 32.000 | 75 / 75 | 57342 / 16887 |
| max-selector | numeric terminals | Compiled | 1573.4 | 4773.1 | 1574.2 | 4779.5 | 3.04x | 0.000 | 32.000 | 75 / 73 | 47507 / 15705 |
| any-predicate | search terminals | Compiled | 346.1 | 426.1 | 346.5 | 426.2 | 1.23x | 0.000 | 0.000 | 75 / 75 | 216650 / 176085 |
| first-predicate | search terminals | Compiled | 266.3 | 270.4 | 266.6 | 270.6 | 1.02x | 0.000 | 0.000 | 75 / 75 | 281679 / 277257 |
| count-predicate | search terminals | Compiled | 1434.2 | 1436.2 | 1436.0 | 1439.4 | 1.00x | 0.000 | 0.000 | 75 / 74 | 51172 / 51679 |
| aggregate-seed | search terminals | Compiled | 1044.3 | 1299.0 | 1044.7 | 1302.1 | 1.25x | 0.000 | 0.000 | 75 / 74 | 71653 / 57591 |
| append-sum | kept on the BCL | Fallback | 8100.1 | 9168.5 | 8109.2 | 9172.6 | 1.13x | 88.000 | 88.000 | 75 / 75 | 9251 / 8176 |
| union-sum | kept on the BCL | Fallback | 22738.5 | 23524.9 | 22832.7 | 23734.0 | 1.04x | 58696.000 | 58696.000 | 73 / 75 | 3238 / 3119 |
| sequenceequal | kept on the BCL | Fallback | 56.8 | 58.9 | 57.1 | 59.2 | 1.04x | 120.000 | 120.000 | 73 / 74 | 1273392 / 1272317 |
| tolookup-count | kept on the BCL | Fallback | 9586.9 | 9738.7 | 9609.3 | 9763.1 | 1.02x | 13024.000 | 13024.000 | 69 / 73 | 7106 / 7452 |
| chunk-count | kept on the BCL | Fallback | 1268.4 | 1241.2 | 1278.4 | 1258.0 | 0.98x | 6464.000 | 6464.000 | 74 / 73 | 57245 / 57898 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 5 rows kept on the BCL (identical framework code in both builds) differ by 0.98x to 1.13x; a compiled row inside that band is not distinguishable from the BCL by time.

- first-predicate: compiled, speed-up 1.02x, bytes 0.000 against 0.000
- count-predicate: compiled, speed-up 1.00x, bytes 0.000 against 0.000
- append-sum: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.13x, bytes 88.000 against 88.000
- union-sum: Fallback (Union is compiled only as the first step over an array with an array second operand, ToArray or ToList (Concat also before a terminal that only consumes), and no Take (BCL fallback)); speed-up 1.04x, bytes 58696.000 against 58696.000
- sequenceequal: Fallback (escaping deferred sequence may expose LINQ terminal optimizations); speed-up 1.04x, bytes 120.000 against 120.000
- tolookup-count: Fallback (ToLookup returns the lookup itself: its groups are held by user code, which can observe the BCL's grouping type (BCL fallback)); speed-up 1.02x, bytes 13024.000 against 13024.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.98x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 23364 | 83727 | 3.58x |
| where-select-toarray | 25143 | 94590 | 3.76x |
| orderby-toarray | 339080 | 548119 | 1.62x |
| orderby-first | 26054 | 483520 | 18.56x |
| distinct-toarray | 100738 | 232225 | 2.31x |
| intersect-toarray | 130102 | 185820 | 1.43x |
| except-count | 151908 | 208421 | 1.37x |
| union-toarray | 200250 | 297948 | 1.49x |
| join-toarray | 285383 | 389350 | 1.36x |
| join-count | 270653 | 370355 | 1.37x |
| groupby-select-key | 173644 | 218018 | 1.26x |
| groupby-count | 85593 | 204237 | 2.39x |
| todictionary | 101547 | 101668 | 1.00x |
| sum-selector | 10043 | 46126 | 4.59x |
| average-selector | 13059 | 47137 | 3.61x |
| max-selector | 23059 | 55135 | 2.39x |
| any-predicate | 3908 | 3920 | 1.00x |
| first-predicate | 3266 | 3532 | 1.08x |
| count-predicate | 12547 | 12556 | 1.00x |
| aggregate-seed | 10048 | 11059 | 1.10x |
| append-sum | 96409 | 96409 | 1.00x |
| union-sum | 290316 | 290314 | 1.00x |
| sequenceequal | 658 | 662 | 1.01x |
| tolookup-count | 147088 | 147086 | 1.00x |
| chunk-count | 16042 | 16068 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 5431 instructions in 155 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_Program__Bench | 635 |
| LinqLiteDemo_Program__Workloads | 574 |
| LinqLiteDemo_Program__Main | 361 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 224 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 214 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 178 |
| LinqLiteDemo_HardwareCounters__TryOpen | 144 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 135 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 130 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 106 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 101 |
| LinqLiteDemo_Program_Workload__GetHashCode | 95 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 73 |
| LinqLiteDemo_HardwareCounters__PerfEventOpen | 68 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__8 | 64 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__9 | 64 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 59 |
| LinqLiteDemo_Program_Workload__PrintMembers | 58 |
| LinqLiteDemo__Module___StartupCodeMain | 58 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 57 |
| LinqLiteDemo_HardwareCounters__Read | 56 |
| LinqLiteDemo_HardwareCounters__Open | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 51 |
| LinqLiteDemo_Program_Workload__Equals_0 | 49 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 46 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 45 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__12 | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__0 | 43 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__1 | 43 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__10 | 43 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 42 |
| LinqLiteDemo_Program_Workload__ToString | 41 |
| LinqLiteDemo_HardwareCounters__Dispose | 40 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__2 | 39 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
