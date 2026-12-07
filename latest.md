# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 62246c06fd8f85effb6ecf1f07c258c18f91c0c5
- run: 47937576627 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-07 22:56:29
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
| where-select-sum | filter/project/aggregate | Compiled | 1142.0 | 9555.0 | 1146.6 | 9576.6 | 8.35x | 0.000 | 144.000 | 73 / 75 | 63276 / 7768 |
| where-captured-count | filter/project/aggregate | Compiled | 660.0 | 1436.2 | 668.0 | 1437.9 | 2.15x | 0.000 | 0.000 | 75 / 75 | 113697 / 52108 |
| select-captured-sum | filter/project/aggregate | Compiled | 422.1 | 9202.5 | 422.9 | 9214.4 | 21.79x | 0.000 | 88.000 | 75 / 75 | 176695 / 8131 |
| where-select-toarray | filter/project/aggregate | Compiled | 1175.6 | 12083.2 | 1184.3 | 12125.6 | 10.24x | 2024.000 | 2168.000 | 52 / 74 | 43968 / 6160 |
| orderby-toarray | sort | Compiled | 20325.9 | 29105.8 | 20452.9 | 29307.1 | 1.43x | 8096.000 | 16288.000 | 74 / 73 | 3598 / 2486 |
| orderby-first | sort | Compiled | 791.2 | 23082.2 | 793.5 | 23148.0 | 29.17x | 0.000 | 12264.000 | 75 / 74 | 93752 / 3202 |
| distinct-toarray | set operators | Compiled | 6090.9 | 21986.8 | 6147.7 | 22191.5 | 3.61x | 21792.000 | 62680.000 | 75 / 74 | 11964 / 3374 |
| intersect-toarray | set operators | Compiled | 7612.0 | 15104.6 | 7629.5 | 15187.7 | 1.99x | 10512.000 | 10640.000 | 74 / 75 | 9633 / 4900 |
| except-count | set operators | Compiled | 10034.3 | 14962.8 | 10096.8 | 15024.3 | 1.49x | 26192.000 | 26320.000 | 75 / 74 | 7481 / 4879 |
| union-toarray | set operators | Compiled | 15218.4 | 26577.0 | 15462.9 | 26710.8 | 1.73x | 62688.000 | 62720.000 | 74 / 74 | 4669 / 2727 |
| join-toarray | join | Compiled | 18852.0 | 34413.4 | 18941.0 | 34529.8 | 1.82x | 56312.000 | 56536.000 | 76 / 74 | 3939 / 2150 |
| join-count | join | Compiled | 16740.9 | 28803.7 | 16876.1 | 28977.9 | 1.72x | 52288.000 | 52512.000 | 75 / 75 | 4363 / 2585 |
| groupby-select-key | group-by | Compiled | 12712.8 | 20343.0 | 12847.7 | 20400.5 | 1.59x | 32016.000 | 32176.000 | 75 / 75 | 5708 / 3678 |
| groupby-count | group-by | Compiled | 4052.4 | 18151.1 | 4058.4 | 18217.5 | 4.49x | 6000.000 | 31704.000 | 75 / 74 | 18203 / 4084 |
| todictionary | ToDictionary | Compiled | 5568.4 | 6630.7 | 5596.0 | 6664.8 | 1.19x | 22192.000 | 22192.000 | 75 / 75 | 13322 / 11224 |
| sum-selector | numeric terminals | Compiled | 278.3 | 4702.9 | 278.8 | 4708.5 | 16.89x | 0.000 | 32.000 | 75 / 75 | 268936 / 15940 |
| average-selector | numeric terminals | Compiled | 431.0 | 4947.1 | 432.3 | 4957.5 | 11.47x | 0.000 | 32.000 | 75 / 75 | 174102 / 15105 |
| max-selector | numeric terminals | Compiled | 919.8 | 5036.0 | 922.3 | 5041.7 | 5.47x | 0.000 | 32.000 | 75 / 75 | 81119 / 14833 |
| any-predicate | search terminals | Compiled | 97.4 | 347.1 | 97.6 | 347.8 | 3.56x | 0.000 | 0.000 | 75 / 75 | 772350 / 215181 |
| first-predicate | search terminals | Compiled | 75.5 | 329.2 | 75.6 | 333.1 | 4.41x | 0.000 | 0.000 | 75 / 75 | 986497 / 226924 |
| count-predicate | search terminals | Compiled | 735.0 | 1437.6 | 738.4 | 1440.0 | 1.95x | 0.000 | 0.000 | 75 / 75 | 101736 / 52069 |
| aggregate-seed | search terminals | Compiled | 275.9 | 1047.4 | 276.2 | 1049.5 | 3.80x | 0.000 | 0.000 | 75 / 75 | 271633 / 71502 |
| append-sum | kept on the BCL | Fallback | 9153.7 | 9688.9 | 9170.6 | 9701.4 | 1.06x | 88.000 | 88.000 | 73 / 75 | 7906 / 7697 |
| union-sum | kept on the BCL | Fallback | 22832.4 | 25882.7 | 22921.3 | 26603.8 | 1.16x | 58696.000 | 58696.000 | 75 / 76 | 3252 / 2769 |
| sequenceequal | kept on the BCL | Compiled | 2.9 | 59.0 | 3.0 | 59.3 | 19.55x | 0.000 | 120.000 | 73 / 74 | 25932064 / 1242341 |
| tolookup-count | kept on the BCL | Compiled | 6612.7 | 10147.7 | 6634.1 | 10200.2 | 1.54x | 12992.000 | 13024.000 | 75 / 75 | 11197 / 7348 |
| chunk-count | kept on the BCL | Fallback | 1177.7 | 1239.2 | 1181.0 | 1245.3 | 1.05x | 6464.000 | 6464.000 | 74 / 73 | 61374 / 56633 |

## Change since the previous report

Previous report: commit 044c67f31da41a1e4ccec883fc472574ce08e574, run 47933388337 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.58x -> 8.35x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 2.15x -> 2.15x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 21.69x -> 21.79x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 9.50x -> 10.24x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.25x -> 1.43x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 29.09x -> 29.17x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.43x -> 3.61x | 2.31x -> 2.30x | 21792.000 -> 21792.000 |
| intersect-toarray | 1.99x -> 1.99x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.47x -> 1.49x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 1.72x -> 1.73x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.78x -> 1.82x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.66x -> 1.72x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.59x -> 1.59x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.52x -> 4.49x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.19x -> 1.19x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.87x -> 16.89x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 11.53x -> 11.47x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.37x -> 5.47x | 2.89x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 3.56x -> 3.56x | 2.35x -> 2.39x | 0.000 -> 0.000 |
| first-predicate | 4.42x -> 4.41x | 2.32x -> 2.39x | 0.000 -> 0.000 |
| count-predicate | 1.96x -> 1.95x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 3.80x -> 3.80x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 1.08x -> 1.06x | 1.00x -> 1.00x | 88.000 -> 88.000 |
| union-sum | 1.14x -> 1.16x | 1.00x -> 1.00x | 58696.000 -> 58696.000 |
| sequenceequal | 1.01x -> 19.55x | 1.01x -> 21.38x | 120.000 -> 0.000 |
| tolookup-count | 1.53x -> 1.54x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 0.98x -> 1.05x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 3 rows kept on the BCL (identical framework code in both builds) differ by 1.05x to 1.16x; a compiled row inside that band is not distinguishable from the BCL by time.

- append-sum: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.06x, bytes 88.000 against 88.000
- union-sum: Fallback (Union is compiled only as the first step over an array with an array second operand, ToArray or ToList (Concat also before a terminal that only consumes), and no Take (BCL fallback)); speed-up 1.16x, bytes 58696.000 against 58696.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.05x, bytes 6464.000 against 6464.000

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
| distinct-toarray | 100776 | 232223 | 2.30x |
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
| max-selector | 19045 | 55136 | 2.90x |
| any-predicate | 1638 | 3920 | 2.39x |
| first-predicate | 1481 | 3535 | 2.39x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 5026 | 11056 | 2.20x |
| append-sum | 96405 | 96404 | 1.00x |
| union-sum | 290230 | 290234 | 1.00x |
| sequenceequal | 31 | 661 | 21.38x |
| tolookup-count | 105960 | 147087 | 1.39x |
| chunk-count | 16021 | 16030 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2202 instructions in 37 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query13 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 222 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 176 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 130 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 106 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 51 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__14<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 35 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 25 |
| LinqLiteDemo_LinqLiteLookup_2_Enumerator<Int32__Int32>__MoveNext | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__14<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
