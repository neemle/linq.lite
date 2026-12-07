# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: c416c4deb47f8fe5368dd98444c8ac21426c5d9e
- run: 47922342218 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-07 21:33:55
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: Intel(R) Xeon(R) 6975P-C, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 1056.1 | 9488.9 | 1062.8 | 9506.6 | 8.94x | 0.000 | 144.000 | 73 / 74 | 69488 / 7731 |
| where-captured-count | filter/project/aggregate | Compiled | 662.3 | 1428.8 | 662.6 | 1430.3 | 2.16x | 0.000 | 0.000 | 74 / 75 | 112073 / 52339 |
| select-captured-sum | filter/project/aggregate | Compiled | 422.1 | 9149.9 | 422.2 | 9165.8 | 21.71x | 0.000 | 88.000 | 75 / 75 | 177221 / 8155 |
| where-select-toarray | filter/project/aggregate | Compiled | 1158.3 | 11997.7 | 1172.1 | 12024.4 | 10.26x | 2024.000 | 2168.000 | 52 / 74 | 44159 / 6166 |
| orderby-toarray | sort | Compiled | 22779.5 | 28538.0 | 22881.9 | 28676.6 | 1.25x | 8096.000 | 16288.000 | 72 / 73 | 3130 / 2554 |
| orderby-first | sort | Compiled | 791.2 | 22963.8 | 791.8 | 23051.6 | 29.11x | 0.000 | 12264.000 | 74 / 75 | 92796 / 3258 |
| distinct-toarray | set operators | Compiled | 6073.4 | 21262.5 | 6104.8 | 21525.5 | 3.53x | 21792.000 | 62680.000 | 74 / 75 | 12004 / 3425 |
| intersect-toarray | set operators | Compiled | 7800.6 | 14900.6 | 7826.0 | 14929.4 | 1.91x | 10512.000 | 10640.000 | 74 / 75 | 9484 / 4996 |
| except-count | set operators | Compiled | 9830.3 | 14789.3 | 10178.5 | 14827.8 | 1.46x | 26192.000 | 26320.000 | 76 / 75 | 7320 / 5003 |
| union-toarray | set operators | Compiled | 13658.1 | 26092.1 | 13705.3 | 26221.2 | 1.91x | 62688.000 | 62720.000 | 72 / 74 | 4831 / 2853 |
| join-toarray | join | Compiled | 18630.2 | 33620.6 | 18886.4 | 33787.9 | 1.79x | 56312.000 | 56536.000 | 74 / 74 | 3761 / 2166 |
| join-count | join | Compiled | 16934.8 | 28226.7 | 17024.2 | 28338.0 | 1.66x | 52288.000 | 52512.000 | 75 / 75 | 4212 / 2631 |
| groupby-select-key | group-by | Compiled | 12210.5 | 20286.2 | 12303.5 | 20375.3 | 1.66x | 32016.000 | 32176.000 | 74 / 72 | 5789 / 3671 |
| groupby-count | group-by | Compiled | 3972.7 | 18005.1 | 4028.9 | 18081.2 | 4.49x | 6000.000 | 31704.000 | 75 / 75 | 18304 / 4112 |
| todictionary | ToDictionary | Compiled | 4896.3 | 6415.6 | 5038.1 | 6486.0 | 1.29x | 22192.000 | 22192.000 | 70 / 73 | 13439 / 11007 |
| sum-selector | numeric terminals | Compiled | 278.1 | 4685.4 | 278.2 | 4688.6 | 16.85x | 0.000 | 32.000 | 75 / 75 | 269264 / 15941 |
| average-selector | numeric terminals | Compiled | 430.7 | 4914.0 | 430.9 | 4945.2 | 11.48x | 0.000 | 32.000 | 75 / 75 | 173244 / 15154 |
| max-selector | numeric terminals | Compiled | 917.0 | 5020.7 | 918.1 | 5025.6 | 5.47x | 0.000 | 32.000 | 75 / 75 | 81512 / 14869 |
| any-predicate | search terminals | Compiled | 97.5 | 346.1 | 97.6 | 346.4 | 3.55x | 0.000 | 0.000 | 75 / 75 | 765237 / 216439 |
| first-predicate | search terminals | Compiled | 75.4 | 329.3 | 75.4 | 331.5 | 4.40x | 0.000 | 0.000 | 75 / 75 | 991507 / 226311 |
| count-predicate | search terminals | Compiled | 732.4 | 1434.9 | 733.0 | 1436.2 | 1.96x | 0.000 | 0.000 | 75 / 74 | 102280 / 52159 |
| aggregate-seed | search terminals | Compiled | 275.2 | 1043.5 | 275.5 | 1044.2 | 3.79x | 0.000 | 0.000 | 75 / 74 | 272595 / 71863 |
| append-sum | kept on the BCL | Fallback | 9114.6 | 9662.6 | 9120.0 | 9671.6 | 1.06x | 88.000 | 88.000 | 75 / 75 | 8205 / 7740 |
| union-sum | kept on the BCL | Fallback | 22968.5 | 25016.5 | 23201.5 | 25319.1 | 1.09x | 58696.000 | 58696.000 | 74 / 73 | 3171 / 2853 |
| sequenceequal | kept on the BCL | Fallback | 55.9 | 57.8 | 56.1 | 58.0 | 1.03x | 120.000 | 120.000 | 74 / 75 | 1315935 / 1277542 |
| tolookup-count | kept on the BCL | Fallback | 10042.0 | 10063.9 | 10076.8 | 10100.3 | 1.00x | 13024.000 | 13024.000 | 75 / 75 | 7403 / 7462 |
| chunk-count | kept on the BCL | Fallback | 1231.8 | 1135.2 | 1246.1 | 1149.9 | 0.92x | 6464.000 | 6464.000 | 74 / 71 | 57139 / 59457 |

## Change since the previous report

Previous report: commit eabe232fbc5858d5f687517afd1beb5eabf8e52e, run 47906299030 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 12.89x -> 8.94x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 3.03x -> 2.16x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 30.24x -> 21.71x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 14.54x -> 10.26x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.22x -> 1.25x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 27.34x -> 29.11x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.52x -> 3.53x | 2.31x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 2.11x -> 1.91x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.76x -> 1.46x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 2.18x -> 1.91x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.88x -> 1.79x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.91x -> 1.66x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.54x -> 1.66x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.50x -> 4.49x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.07x -> 1.29x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 15.43x -> 16.85x | 6.57x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 12.64x -> 11.48x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.62x -> 5.47x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 4.39x -> 3.55x | 2.40x -> 2.39x | 0.000 -> 0.000 |
| first-predicate | 5.75x -> 4.40x | 2.41x -> 2.33x | 0.000 -> 0.000 |
| count-predicate | 3.03x -> 1.96x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 4.32x -> 3.79x | 2.21x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 0.95x -> 1.06x | 1.00x -> 1.00x | 88.000 -> 88.000 |
| union-sum | 1.00x -> 1.09x | 1.00x -> 1.00x | 58696.000 -> 58696.000 |
| sequenceequal | 0.97x -> 1.03x | 1.05x -> 1.01x | 120.000 -> 120.000 |
| tolookup-count | 0.93x -> 1.00x | 1.00x -> 1.00x | 13024.000 -> 13024.000 |
| chunk-count | 1.00x -> 0.92x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 5 rows kept on the BCL (identical framework code in both builds) differ by 0.92x to 1.09x; a compiled row inside that band is not distinguishable from the BCL by time.

- append-sum: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.06x, bytes 88.000 against 88.000
- union-sum: Fallback (Union is compiled only as the first step over an array with an array second operand, ToArray or ToList (Concat also before a terminal that only consumes), and no Take (BCL fallback)); speed-up 1.09x, bytes 58696.000 against 58696.000
- sequenceequal: Fallback (escaping deferred sequence may expose LINQ terminal optimizations); speed-up 1.03x, bytes 120.000 against 120.000
- tolookup-count: Fallback (ToLookup returns the lookup itself: its groups are held by user code, which can observe the BCL's grouping type (BCL fallback)); speed-up 1.00x, bytes 13024.000 against 13024.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.92x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 5530 | 12557 | 2.27x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15614 | 94604 | 6.06x |
| orderby-toarray | 332051 | 548126 | 1.65x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 100739 | 232223 | 2.31x |
| intersect-toarray | 130100 | 185860 | 1.43x |
| except-count | 151942 | 208422 | 1.37x |
| union-toarray | 200263 | 297969 | 1.49x |
| join-toarray | 271362 | 389187 | 1.43x |
| join-count | 245605 | 370360 | 1.51x |
| groupby-select-key | 168155 | 217990 | 1.30x |
| groupby-count | 80591 | 204255 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 7028 | 46127 | 6.56x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55139 | 2.90x |
| any-predicate | 1638 | 3920 | 2.39x |
| first-predicate | 1518 | 3535 | 2.33x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 5026 | 11056 | 2.20x |
| append-sum | 96404 | 96441 | 1.00x |
| union-sum | 290235 | 290234 | 1.00x |
| sequenceequal | 656 | 661 | 1.01x |
| tolookup-count | 147087 | 147087 | 1.00x |
| chunk-count | 15969 | 16030 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2037 instructions in 33 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query11 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 222 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 176 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 130 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 106 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 51 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 35 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGrouping_2__GetEnumerator_d__10<Int32__Int32>__MoveNext | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 25 |
| LinqLiteDemo_LinqLiteLookup_2_Enumerator<Int32__Int32>__MoveNext | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteGrouping_2__GetEnumerator_d__10<Int32__Int32>__System_IDisposable_Dispose | 2 |
| LinqLiteDemo_LinqLiteGrouping_2__GetEnumerator_d__10<Int32__Int32>__System_Collections_Generic_IEnumerator_V__get_Current | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
