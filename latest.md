# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: eabe232fbc5858d5f687517afd1beb5eabf8e52e
- run: 47906299030 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-07 20:11:18
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: AMD EPYC 9V74 80-Core Processor, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 880.8 | 11337.4 | 882.4 | 11371.1 | 12.89x | 0.000 | 144.000 | 75 / 75 | 84988 / 5659 |
| where-captured-count | filter/project/aggregate | Compiled | 495.0 | 1535.7 | 507.8 | 1538.2 | 3.03x | 0.000 | 0.000 | 73 / 75 | 144564 / 48845 |
| select-captured-sum | filter/project/aggregate | Compiled | 443.2 | 13204.5 | 443.6 | 13412.2 | 30.24x | 0.000 | 88.000 | 75 / 76 | 169151 / 5564 |
| where-select-toarray | filter/project/aggregate | Compiled | 1016.2 | 14884.3 | 1033.5 | 15028.8 | 14.54x | 2024.000 | 2168.000 | 75 / 75 | 73381 / 4971 |
| orderby-toarray | sort | Compiled | 27174.7 | 33663.2 | 27772.7 | 33990.9 | 1.22x | 8096.000 | 16288.000 | 76 / 74 | 2743 / 2163 |
| orderby-first | sort | Compiled | 1004.8 | 27425.3 | 1005.9 | 27503.0 | 27.34x | 0.000 | 12264.000 | 75 / 75 | 74638 / 2737 |
| distinct-toarray | set operators | Compiled | 5869.0 | 20278.6 | 5932.0 | 20904.5 | 3.52x | 21792.000 | 62680.000 | 73 / 72 | 12274 / 3487 |
| intersect-toarray | set operators | Compiled | 8027.0 | 16992.8 | 8128.7 | 17181.3 | 2.11x | 10512.000 | 10640.000 | 72 / 64 | 8932 / 3733 |
| except-count | set operators | Compiled | 9171.6 | 16261.9 | 9262.8 | 16300.0 | 1.76x | 26192.000 | 26320.000 | 75 / 74 | 7735 / 4596 |
| union-toarray | set operators | Compiled | 12108.3 | 26513.8 | 12174.6 | 26564.3 | 2.18x | 62688.000 | 62720.000 | 75 / 73 | 6199 / 2828 |
| join-toarray | join | Compiled | 20419.6 | 38273.4 | 20795.7 | 39107.4 | 1.88x | 56312.000 | 56536.000 | 75 / 75 | 3506 / 1914 |
| join-count | join | Compiled | 18148.5 | 34151.4 | 18258.1 | 34888.0 | 1.91x | 52288.000 | 52512.000 | 75 / 74 | 4007 / 2121 |
| groupby-select-key | group-by | Compiled | 13919.6 | 21191.0 | 13956.0 | 21469.9 | 1.54x | 32016.000 | 32176.000 | 75 / 73 | 5321 / 3420 |
| groupby-count | group-by | Compiled | 4259.3 | 19109.9 | 4276.5 | 19240.3 | 4.50x | 6000.000 | 31704.000 | 75 / 75 | 17551 / 3905 |
| todictionary | ToDictionary | Compiled | 6225.8 | 6631.5 | 6260.6 | 6710.1 | 1.07x | 22192.000 | 22192.000 | 75 / 75 | 11337 / 11369 |
| sum-selector | numeric terminals | Compiled | 425.8 | 6570.3 | 426.2 | 6577.9 | 15.43x | 0.000 | 32.000 | 77 / 75 | 179924 / 11362 |
| average-selector | numeric terminals | Compiled | 520.3 | 6569.9 | 520.5 | 6577.2 | 12.64x | 0.000 | 32.000 | 75 / 75 | 143390 / 11417 |
| max-selector | numeric terminals | Compiled | 1220.5 | 6858.5 | 1221.5 | 6864.4 | 5.62x | 0.000 | 32.000 | 75 / 75 | 61375 / 10938 |
| any-predicate | search terminals | Compiled | 100.9 | 447.8 | 102.0 | 448.2 | 4.39x | 0.000 | 0.000 | 74 / 75 | 725520 / 167396 |
| first-predicate | search terminals | Compiled | 71.9 | 414.2 | 72.1 | 414.7 | 5.75x | 0.000 | 0.000 | 75 / 75 | 1044437 / 180691 |
| count-predicate | search terminals | Compiled | 498.9 | 1535.1 | 506.9 | 1536.6 | 3.03x | 0.000 | 0.000 | 75 / 75 | 146188 / 48886 |
| aggregate-seed | search terminals | Compiled | 313.8 | 1369.4 | 317.1 | 1370.9 | 4.32x | 0.000 | 0.000 | 84 / 75 | 263827 / 54737 |
| append-sum | kept on the BCL | Fallback | 15750.9 | 15062.3 | 15888.2 | 15084.9 | 0.95x | 88.000 | 88.000 | 74 / 75 | 4526 / 4965 |
| union-sum | kept on the BCL | Fallback | 24565.2 | 24551.3 | 24663.4 | 24739.8 | 1.00x | 58696.000 | 58696.000 | 71 / 73 | 2729 / 2883 |
| sequenceequal | kept on the BCL | Fallback | 74.5 | 72.7 | 75.4 | 73.4 | 0.97x | 120.000 | 120.000 | 64 / 74 | 824317 / 987751 |
| tolookup-count | kept on the BCL | Fallback | 12815.2 | 12559.1 | 13619.6 | 12678.9 | 0.93x | 13024.000 | 13024.000 | 73 / 76 | 5375 / 5794 |
| chunk-count | kept on the BCL | Fallback | 1169.2 | 1179.1 | 1196.1 | 1200.2 | 1.00x | 6464.000 | 6464.000 | 74 / 72 | 58541 / 60749 |

## Change since the previous report

Previous report: commit 7bf59c8962c864745fa16d21f18b13aaafb729e6, run 47894553945 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.95x -> 12.89x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 2.18x -> 3.03x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 21.72x -> 30.24x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.26x -> 14.54x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.25x -> 1.22x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 29.14x -> 27.34x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.57x -> 3.52x | 2.31x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 1.92x -> 2.11x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.45x -> 1.76x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 1.79x -> 2.18x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.76x -> 1.88x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.63x -> 1.91x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.59x -> 1.54x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.42x -> 4.50x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.20x -> 1.07x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.90x -> 15.43x | 6.56x -> 6.57x | 0.000 -> 0.000 |
| average-selector | 11.50x -> 12.64x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.46x -> 5.62x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 3.55x -> 4.39x | 2.39x -> 2.40x | 0.000 -> 0.000 |
| first-predicate | 4.40x -> 5.75x | 2.33x -> 2.41x | 0.000 -> 0.000 |
| count-predicate | 1.97x -> 3.03x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 3.80x -> 4.32x | 2.20x -> 2.21x | 0.000 -> 0.000 |
| append-sum | 1.06x -> 0.95x | 1.00x -> 1.00x | 88.000 -> 88.000 |
| union-sum | 1.12x -> 1.00x | 1.00x -> 1.00x | 58696.000 -> 58696.000 |
| sequenceequal | 1.05x -> 0.97x | 1.01x -> 1.05x | 120.000 -> 120.000 |
| tolookup-count | 1.01x -> 0.93x | 1.00x -> 1.00x | 13024.000 -> 13024.000 |
| chunk-count | 0.98x -> 1.00x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 5 rows kept on the BCL (identical framework code in both builds) differ by 0.93x to 1.00x; a compiled row inside that band is not distinguishable from the BCL by time.

- append-sum: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.95x, bytes 88.000 against 88.000
- union-sum: Fallback (Union is compiled only as the first step over an array with an array second operand, ToArray or ToList (Concat also before a terminal that only consumes), and no Take (BCL fallback)); speed-up 1.00x, bytes 58696.000 against 58696.000
- sequenceequal: Fallback (escaping deferred sequence may expose LINQ terminal optimizations); speed-up 0.97x, bytes 120.000 against 120.000
- tolookup-count: Fallback (ToLookup returns the lookup itself: its groups are held by user code, which can observe the BCL's grouping type (BCL fallback)); speed-up 0.93x, bytes 13024.000 against 13024.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.00x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83762 | 5.57x |
| where-captured-count | 5530 | 12557 | 2.27x |
| select-captured-sum | 8033 | 85387 | 10.63x |
| where-select-toarray | 15609 | 94609 | 6.06x |
| orderby-toarray | 332019 | 548157 | 1.65x |
| orderby-first | 19036 | 483481 | 25.40x |
| distinct-toarray | 100739 | 232223 | 2.31x |
| intersect-toarray | 130067 | 185897 | 1.43x |
| except-count | 151947 | 208428 | 1.37x |
| union-toarray | 200230 | 297933 | 1.49x |
| join-toarray | 271366 | 389187 | 1.43x |
| join-count | 245642 | 370397 | 1.51x |
| groupby-select-key | 168155 | 217992 | 1.30x |
| groupby-count | 80591 | 204250 | 2.53x |
| todictionary | 86522 | 101702 | 1.18x |
| sum-selector | 7028 | 46164 | 6.57x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19040 | 55136 | 2.90x |
| any-predicate | 1638 | 3926 | 2.40x |
| first-predicate | 1481 | 3571 | 2.41x |
| count-predicate | 5524 | 12551 | 2.27x |
| aggregate-seed | 5026 | 11093 | 2.21x |
| append-sum | 96404 | 96441 | 1.00x |
| union-sum | 290240 | 290229 | 1.00x |
| sequenceequal | 662 | 697 | 1.05x |
| tolookup-count | 147087 | 147087 | 1.00x |
| chunk-count | 15964 | 16030 | 1.00x |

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
