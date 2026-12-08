# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 1c9cc77b931ef2a3cdcbb121993b64816f407fa0
- run: 47956787267 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 00:58:29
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
| where-select-sum | filter/project/aggregate | Compiled | 1135.0 | 9517.3 | 1147.8 | 9537.8 | 8.31x | 0.000 | 144.000 | 73 / 75 | 63520 / 7875 |
| where-captured-count | filter/project/aggregate | Compiled | 663.8 | 1432.0 | 666.0 | 1433.9 | 2.15x | 0.000 | 0.000 | 75 / 69 | 112832 / 52338 |
| select-captured-sum | filter/project/aggregate | Compiled | 421.9 | 9165.7 | 422.4 | 9188.2 | 21.75x | 0.000 | 88.000 | 75 / 75 | 176514 / 8185 |
| where-select-toarray | filter/project/aggregate | Compiled | 1181.1 | 12019.7 | 1192.4 | 12032.5 | 10.09x | 2024.000 | 2168.000 | 53 / 74 | 44839 / 6131 |
| orderby-toarray | sort | Compiled | 20340.5 | 29100.6 | 20477.1 | 29265.7 | 1.43x | 8096.000 | 16288.000 | 74 / 73 | 3612 / 2513 |
| orderby-first | sort | Compiled | 791.0 | 22970.7 | 791.2 | 23069.4 | 29.16x | 0.000 | 12264.000 | 75 / 75 | 94271 / 3241 |
| distinct-toarray | set operators | Compiled | 6156.7 | 21387.1 | 6175.8 | 21590.2 | 3.50x | 21792.000 | 62680.000 | 75 / 75 | 12093 / 3478 |
| intersect-toarray | set operators | Compiled | 7664.8 | 15045.0 | 7693.7 | 15130.1 | 1.97x | 10512.000 | 10640.000 | 75 / 74 | 9829 / 4990 |
| except-count | set operators | Compiled | 9997.5 | 14869.9 | 10097.5 | 14922.3 | 1.48x | 26192.000 | 26320.000 | 76 / 75 | 7492 / 5032 |
| union-toarray | set operators | Compiled | 15480.1 | 26507.7 | 15520.3 | 26723.0 | 1.72x | 62688.000 | 62720.000 | 75 / 75 | 4795 / 2787 |
| join-toarray | join | Compiled | 18944.0 | 33811.1 | 19002.2 | 34330.8 | 1.81x | 56312.000 | 56536.000 | 75 / 75 | 3917 / 2167 |
| join-count | join | Compiled | 16902.5 | 28300.0 | 16989.2 | 28441.1 | 1.67x | 52288.000 | 52512.000 | 75 / 75 | 4345 / 2646 |
| groupby-select-key | group-by | Compiled | 12745.0 | 20405.2 | 12780.3 | 20495.7 | 1.60x | 32016.000 | 32176.000 | 75 / 75 | 5851 / 3672 |
| groupby-count | group-by | Compiled | 4085.2 | 18178.3 | 4101.8 | 18238.7 | 4.45x | 6000.000 | 31704.000 | 74 / 75 | 18238 / 4119 |
| todictionary | ToDictionary | Compiled | 5512.9 | 6579.9 | 5539.1 | 6618.1 | 1.19x | 22192.000 | 22192.000 | 73 / 74 | 13416 / 11204 |
| sum-selector | numeric terminals | Compiled | 277.9 | 4696.7 | 278.0 | 4701.4 | 16.91x | 0.000 | 32.000 | 75 / 73 | 269606 / 15950 |
| average-selector | numeric terminals | Compiled | 430.1 | 4957.0 | 430.7 | 4960.5 | 11.52x | 0.000 | 32.000 | 75 / 75 | 174185 / 15123 |
| max-selector | numeric terminals | Compiled | 921.5 | 5032.8 | 922.0 | 5033.9 | 5.46x | 0.000 | 32.000 | 75 / 75 | 81323 / 14882 |
| any-predicate | search terminals | Compiled | 97.5 | 346.9 | 97.6 | 347.0 | 3.56x | 0.000 | 0.000 | 75 / 75 | 769042 / 216131 |
| first-predicate | search terminals | Compiled | 75.4 | 328.9 | 75.5 | 330.8 | 4.38x | 0.000 | 0.000 | 75 / 75 | 989581 / 226403 |
| count-predicate | search terminals | Compiled | 639.5 | 1436.3 | 691.5 | 1437.0 | 2.08x | 0.000 | 0.000 | 75 / 75 | 101837 / 52164 |
| aggregate-seed | search terminals | Compiled | 275.1 | 1045.9 | 275.2 | 1046.2 | 3.80x | 0.000 | 0.000 | 75 / 75 | 272457 / 71770 |
| append-sum | kept on the BCL | Compiled | 4667.6 | 9683.0 | 4700.3 | 9688.3 | 2.06x | 32.000 | 88.000 | 75 / 73 | 15992 / 7539 |
| union-sum | kept on the BCL | Fallback | 23831.1 | 25953.2 | 24006.0 | 26339.6 | 1.10x | 58696.000 | 58696.000 | 75 / 74 | 3157 / 2965 |
| sequenceequal | kept on the BCL | Compiled | 2.7 | 58.0 | 3.1 | 58.6 | 19.18x | 0.000 | 120.000 | 75 / 76 | 24435021 / 1289600 |
| tolookup-count | kept on the BCL | Compiled | 6597.7 | 10120.4 | 6618.7 | 10145.3 | 1.53x | 12992.000 | 13024.000 | 75 / 75 | 11352 / 7411 |
| chunk-count | kept on the BCL | Fallback | 1147.5 | 1176.0 | 1171.2 | 1183.6 | 1.01x | 6464.000 | 6464.000 | 74 / 73 | 62909 / 60719 |

## Change since the previous report

Previous report: commit df22cdf53d8d8408810ba0bb47dc7e5f162a1aed, run 47950229287 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 11.90x -> 8.31x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 2.10x -> 2.15x | 2.26x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 23.16x -> 21.75x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 11.38x -> 10.09x | 6.04x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.49x -> 1.43x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 23.07x -> 29.16x | 25.45x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 4.07x -> 3.50x | 2.30x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 2.01x -> 1.97x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.64x -> 1.48x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 2.10x -> 1.72x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 2.00x -> 1.81x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.82x -> 1.67x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.70x -> 1.60x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.85x -> 4.45x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.36x -> 1.19x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 17.52x -> 16.91x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 9.87x -> 11.52x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 6.11x -> 5.46x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 3.33x -> 3.56x | 2.35x -> 2.39x | 0.000 -> 0.000 |
| first-predicate | 3.89x -> 4.38x | 2.35x -> 2.33x | 0.000 -> 0.000 |
| count-predicate | 1.97x -> 2.08x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 3.76x -> 3.80x | 2.22x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 1.13x -> 2.06x | 1.00x -> 2.09x | 88.000 -> 32.000 |
| union-sum | 1.16x -> 1.10x | 1.00x -> 1.00x | 58696.000 -> 58696.000 |
| sequenceequal | 17.37x -> 19.18x | 24.09x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.52x -> 1.53x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 1.24x -> 1.01x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 2 rows kept on the BCL (identical framework code in both builds) differ by 1.01x to 1.10x; a compiled row inside that band is not distinguishable from the BCL by time.

- union-sum: Fallback (Union is compiled only as the first step over an array with an array second operand, ToArray or ToList (Concat also before a terminal that only consumes), and no Take (BCL fallback)); speed-up 1.10x, bytes 58696.000 against 58696.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.01x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 5530 | 12557 | 2.27x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15619 | 94604 | 6.06x |
| orderby-toarray | 332068 | 548126 | 1.65x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 100739 | 232223 | 2.31x |
| intersect-toarray | 130103 | 185860 | 1.43x |
| except-count | 151942 | 208422 | 1.37x |
| union-toarray | 200250 | 297938 | 1.49x |
| join-toarray | 271353 | 389187 | 1.43x |
| join-count | 245596 | 370360 | 1.51x |
| groupby-select-key | 168152 | 217990 | 1.30x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 7028 | 46127 | 6.56x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55168 | 2.90x |
| any-predicate | 1638 | 3920 | 2.39x |
| first-predicate | 1518 | 3535 | 2.33x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 5026 | 11056 | 2.20x |
| append-sum | 46152 | 96404 | 2.09x |
| union-sum | 290234 | 290234 | 1.00x |
| sequenceequal | 63 | 661 | 10.44x |
| tolookup-count | 105960 | 147087 | 1.39x |
| chunk-count | 16021 | 16030 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2280 instructions in 38 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query14 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 222 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 176 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 130 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 106 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 78 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 51 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__14<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 35 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 25 |
| LinqLiteDemo_LinqLiteLookup_2_Enumerator<Int32__Int32>__MoveNext | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__14<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
