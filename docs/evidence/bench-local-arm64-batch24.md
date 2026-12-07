<!-- Raw output of one local run: artifacts/runner/linq-runner bench on an arm64 Docker Desktop host (8 logical processors), working tree of batch 24 (lambda inlining) on top of commit d5e4bc8, 2026-12-07, with docs/evidence/bench-local-arm64-batch23.md as the previous report. Not a hosted measurement; the instruction counts (callgrind Ir) are deterministic, the timings are one shared machine at one time. -->
# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: unknown
- run: unknown (attempt 1)
- event: unknown unknown
- date (UTC): 2026-12-07 17:12:29
- runner: unknown unknown, image unknown unknown
- cpu: unknown, 8 logical processors
- docker host architecture: Arm64
- runtime identifier: linux-musl-arm64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, exactly the designed fallbacks, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 590.1 | 6968.2 | 590.6 | 6984.8 | 11.83x | 0.000 | 144.000 | 75 / 75 | 121286 / 10732 |
| where-captured-count | filter/project/aggregate | Compiled | 797.8 | 1381.8 | 805.9 | 1382.7 | 1.72x | 0.000 | 0.000 | 76 / 75 | 91922 / 54259 |
| select-captured-sum | filter/project/aggregate | Compiled | 277.6 | 6956.7 | 278.1 | 6963.0 | 25.04x | 0.000 | 88.000 | 74 / 73 | 259075 / 10777 |
| where-select-toarray | filter/project/aggregate | Compiled | 1047.0 | 9414.5 | 1048.0 | 9425.5 | 8.99x | 2024.000 | 2168.000 | 70 / 75 | 68359 / 7927 |
| orderby-toarray | sort | Compiled | 14851.3 | 23827.0 | 14909.5 | 23873.9 | 1.60x | 8096.000 | 16288.000 | 41 / 75 | 2595 / 3146 |
| orderby-first | sort | Compiled | 540.4 | 19596.2 | 540.6 | 19610.6 | 36.27x | 0.000 | 12264.000 | 69 / 75 | 123663 / 3819 |
| distinct-toarray | set operators | Compiled | 3711.8 | 13845.0 | 3747.3 | 13857.0 | 3.70x | 21792.000 | 62680.000 | 72 / 75 | 18560 / 5421 |
| intersect-toarray | set operators | Compiled | 6594.3 | 13089.7 | 6634.7 | 13116.5 | 1.98x | 10512.000 | 10640.000 | 73 / 74 | 10802 / 5726 |
| except-count | set operators | Compiled | 7296.6 | 12368.0 | 7302.4 | 12394.1 | 1.70x | 26192.000 | 26320.000 | 73 / 75 | 9592 / 6045 |
| union-toarray | set operators | Compiled | 8157.2 | 18727.9 | 8166.1 | 18741.7 | 2.30x | 62688.000 | 62720.000 | 75 / 75 | 9018 / 4001 |
| join-toarray | join | Compiled | 12932.9 | 24031.8 | 12953.8 | 24068.7 | 1.86x | 56312.000 | 56536.000 | 71 / 75 | 4835 / 3113 |
| join-count | join | Compiled | 11547.2 | 19939.4 | 11555.9 | 20100.1 | 1.74x | 52288.000 | 52512.000 | 73 / 75 | 6099 / 3746 |
| groupby-select-key | group-by | Compiled | 9947.8 | 15698.1 | 9984.0 | 15756.3 | 1.58x | 32016.000 | 32176.000 | 73 / 75 | 6939 / 4769 |
| groupby-count | group-by | Compiled | 2895.5 | 14245.9 | 2909.4 | 14619.1 | 5.02x | 6000.000 | 31704.000 | 74 / 75 | 25618 / 5185 |
| todictionary | ToDictionary | Compiled | 3211.0 | 4419.5 | 3218.8 | 4426.0 | 1.38x | 22192.000 | 22192.000 | 75 / 76 | 23384 / 17153 |
| sum-selector | numeric terminals | Compiled | 277.8 | 3485.3 | 277.9 | 3491.3 | 12.56x | 0.000 | 32.000 | 75 / 73 | 269093 / 21034 |
| average-selector | numeric terminals | Compiled | 404.0 | 3481.4 | 404.1 | 3491.5 | 8.64x | 0.000 | 32.000 | 75 / 73 | 185305 / 20809 |
| max-selector | numeric terminals | Compiled | 628.7 | 3790.7 | 630.8 | 3798.1 | 6.02x | 0.000 | 32.000 | 74 / 75 | 118386 / 19650 |
| any-predicate | search terminals | Compiled | 96.8 | 408.5 | 96.8 | 408.7 | 4.22x | 0.000 | 0.000 | 75 / 75 | 773964 / 182620 |
| first-predicate | search terminals | Compiled | 76.9 | 264.8 | 77.0 | 265.9 | 3.45x | 0.000 | 0.000 | 75 / 75 | 975015 / 285409 |
| count-predicate | search terminals | Compiled | 778.0 | 1380.7 | 779.1 | 1381.3 | 1.77x | 0.000 | 0.000 | 75 / 75 | 96274 / 54198 |
| aggregate-seed | search terminals | Compiled | 505.9 | 1289.7 | 506.4 | 1290.5 | 2.55x | 0.000 | 0.000 | 75 / 75 | 148216 / 58087 |
| append-sum | kept on the BCL | Fallback | 8938.7 | 7725.1 | 8958.1 | 7730.1 | 0.86x | 88.000 | 88.000 | 74 / 75 | 8376 / 9692 |
| union-sum | kept on the BCL | Fallback | 16705.9 | 18084.5 | 16721.3 | 18138.5 | 1.08x | 58696.000 | 58696.000 | 75 / 72 | 4459 / 3942 |
| sequenceequal | kept on the BCL | Fallback | 45.1 | 45.4 | 45.1 | 45.8 | 1.01x | 120.000 | 120.000 | 74 / 75 | 1645957 / 1640457 |
| tolookup-count | kept on the BCL | Fallback | 7049.8 | 7037.5 | 7054.2 | 7077.0 | 1.00x | 13024.000 | 13024.000 | 74 / 75 | 10645 / 10591 |
| chunk-count | kept on the BCL | Fallback | 687.8 | 702.6 | 688.8 | 705.1 | 1.02x | 6464.000 | 6464.000 | 75 / 75 | 108535 / 105536 |

## Change since the previous report

Previous report: commit unknown, run unknown (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 5.67x -> 11.83x | 4.10x -> 8.43x | 0.000 -> 0.000 |
| where-captured-count | new row | - -> 2.39x | - -> 0.000 |
| select-captured-sum | new row | - -> 17.12x | - -> 0.000 |
| where-select-toarray | 4.28x -> 8.99x | 3.97x -> 7.42x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.40x -> 1.60x | 1.51x -> 1.57x | 8096.000 -> 8096.000 |
| orderby-first | 15.80x -> 36.27x | 17.66x -> 27.07x | 0.000 -> 0.000 |
| distinct-toarray | 3.61x -> 3.70x | 2.49x -> 2.49x | 21792.000 -> 21792.000 |
| intersect-toarray | 1.98x -> 1.98x | 1.51x -> 1.51x | 10512.000 -> 10512.000 |
| except-count | 1.63x -> 1.70x | 1.43x -> 1.43x | 26192.000 -> 26192.000 |
| union-toarray | 2.16x -> 2.30x | 1.63x -> 1.63x | 62688.000 -> 62688.000 |
| join-toarray | 1.51x -> 1.86x | 1.44x -> 1.59x | 56312.000 -> 56312.000 |
| join-count | 1.51x -> 1.74x | 1.44x -> 1.63x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.32x -> 1.58x | 1.32x -> 1.40x | 32016.000 -> 32016.000 |
| groupby-count | 3.19x -> 5.02x | 2.40x -> 2.75x | 6000.000 -> 6000.000 |
| todictionary | 0.71x -> 1.38x | 1.00x -> 1.25x | 22192.000 -> 22192.000 |
| sum-selector | 2.62x -> 12.56x | 4.46x -> 9.65x | 0.000 -> 0.000 |
| average-selector | 2.96x -> 8.64x | 3.46x -> 6.56x | 0.000 -> 0.000 |
| max-selector | 2.61x -> 6.02x | 2.81x -> 3.82x | 0.000 -> 0.000 |
| any-predicate | 0.85x -> 4.22x | 1.01x -> 2.31x | 0.000 -> 0.000 |
| first-predicate | 0.80x -> 3.45x | 1.08x -> 2.98x | 0.000 -> 0.000 |
| count-predicate | 0.85x -> 1.77x | 1.00x -> 2.23x | 0.000 -> 0.000 |
| aggregate-seed | 0.96x -> 2.55x | 1.17x -> 3.49x | 0.000 -> 0.000 |
| append-sum | 0.80x -> 0.86x | 1.00x -> 1.00x | 88.000 -> 88.000 |
| union-sum | 0.95x -> 1.08x | 1.00x -> 1.00x | 58696.000 -> 58696.000 |
| sequenceequal | 1.00x -> 1.01x | 1.04x -> 1.01x | 120.000 -> 120.000 |
| tolookup-count | 1.01x -> 1.00x | 1.00x -> 1.00x | 13024.000 -> 13024.000 |
| chunk-count | 0.99x -> 1.02x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 5 rows kept on the BCL (identical framework code in both builds) differ by 0.86x to 1.08x; a compiled row inside that band is not distinguishable from the BCL by time.

- append-sum: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.86x, bytes 88.000 against 88.000
- union-sum: Fallback (Union is compiled only as the first step over an array with an array second operand, ToArray or ToList (Concat also before a terminal that only consumes), and no Take (BCL fallback)); speed-up 1.08x, bytes 58696.000 against 58696.000
- sequenceequal: Fallback (escaping deferred sequence may expose LINQ terminal optimizations); speed-up 1.01x, bytes 120.000 against 120.000
- tolookup-count: Fallback (ToLookup returns the lookup itself: its groups are held by user code, which can observe the BCL's grouping type (BCL fallback)); speed-up 1.00x, bytes 13024.000 against 13024.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.02x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 2, cycles errno 2)`, plain `unavailable(instructions errno 2, cycles errno 2)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 12036 | 101479 | 8.43x |
| where-captured-count | 6499 | 15550 | 2.39x |
| select-captured-sum | 6040 | 103426 | 17.12x |
| where-select-toarray | 15602 | 115722 | 7.42x |
| orderby-toarray | 303291 | 476984 | 1.57x |
| orderby-first | 15036 | 407028 | 27.07x |
| distinct-toarray | 100283 | 249508 | 2.49x |
| intersect-toarray | 133277 | 201169 | 1.51x |
| except-count | 152853 | 218916 | 1.43x |
| union-toarray | 195333 | 319270 | 1.63x |
| join-toarray | 277200 | 440678 | 1.59x |
| join-count | 255096 | 416470 | 1.63x |
| groupby-select-key | 164821 | 230153 | 1.40x |
| groupby-count | 77711 | 213957 | 2.75x |
| todictionary | 82032 | 102163 | 1.25x |
| sum-selector | 6028 | 58149 | 9.65x |
| average-selector | 9034 | 59247 | 6.56x |
| max-selector | 17042 | 65160 | 3.82x |
| any-predicate | 1961 | 4530 | 2.31x |
| first-predicate | 1269 | 3776 | 2.98x |
| count-predicate | 6528 | 14585 | 2.23x |
| aggregate-seed | 4029 | 14051 | 3.49x |
| append-sum | 109415 | 109449 | 1.00x |
| union-sum | 312071 | 312040 | 1.00x |
| sequenceequal | 760 | 764 | 1.01x |
| tolookup-count | 152286 | 152255 | 1.00x |
| chunk-count | 15334 | 15362 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 4815 instructions in 113 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7260 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_Program__Workloads | 633 |
| LinqLiteDemo_Program__Bench | 610 |
| LinqLiteDemo_Program__Main | 392 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 245 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 242 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 171 |
| LinqLiteDemo_HardwareCounters__TryOpen | 148 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 131 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 131 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 115 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 106 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 92 |
| LinqLiteDemo_Program_Workload__GetHashCode | 90 |
| LinqLiteDemo_HardwareCounters__PerfEventOpen | 70 |
| LinqLiteDemo__Module___StartupCodeMain | 69 |
| LinqLiteDemo_HardwareCounters__Read | 59 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 54 |
| LinqLiteDemo_Program_Workload__PrintMembers | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 52 |
| LinqLiteDemo_HardwareCounters__Open | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 47 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 47 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_Program_Workload__ToString | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 42 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 42 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 42 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 42 |
| LinqLiteDemo_Program_Workload__Equals_0 | 38 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__25 | 37 |
| LinqLiteDemo_LinqLiteGrouping_2__GetEnumerator_d__10<Int32__Int32>__MoveNext | 36 |
| LinqLiteDemo_HardwareCounters__Dispose | 35 |
| LinqLiteDemo_Program___c__DisplayClass1_0___Workloads_b__24 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 34 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 32 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 31 |
| S_P_CoreLib_System_Runtime_InteropServices_Marshal__SizeOf_2<LinqLiteDemo_HardwareCounters_PerfEventAttr> | 26 |
| LinqLiteDemo_Program__Num | 25 |
| LinqLiteDemo_LinqLiteLookup_2_Enumerator<Int32__Int32>__MoveNext | 25 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
