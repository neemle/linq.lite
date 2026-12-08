# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: c9b76abc81b9a77ce13b63d682e7b0c7db835bd5
- run: 47986353501 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 04:43:25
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
| where-select-sum | filter/project/aggregate | Compiled | 1134.2 | 9493.6 | 1141.6 | 9503.9 | 8.32x | 0.000 | 144.000 | 74 / 75 | 65323 / 7864 |
| where-captured-count | filter/project/aggregate | Compiled | 659.2 | 1428.6 | 660.8 | 1429.3 | 2.16x | 0.000 | 0.000 | 75 / 75 | 114328 / 52422 |
| select-captured-sum | filter/project/aggregate | Compiled | 420.7 | 9153.3 | 421.0 | 9159.7 | 21.76x | 0.000 | 88.000 | 75 / 75 | 178246 / 8187 |
| where-select-toarray | filter/project/aggregate | Compiled | 1110.3 | 11968.5 | 1134.6 | 11983.0 | 10.56x | 2024.000 | 2168.000 | 52 / 75 | 45185 / 6266 |
| orderby-toarray | sort | Compiled | 3686.0 | 28051.5 | 3728.7 | 28398.8 | 7.62x | 4024.000 | 16288.000 | 73 / 74 | 19829 / 2564 |
| orderby-first | sort | Compiled | 789.6 | 22175.4 | 790.3 | 22710.5 | 28.74x | 0.000 | 12264.000 | 75 / 75 | 94923 / 3291 |
| distinct-toarray | set operators | Compiled | 2657.9 | 19121.9 | 2681.9 | 19325.2 | 7.21x | 4216.000 | 62680.000 | 74 / 71 | 27524 / 3632 |
| intersect-toarray | set operators | Compiled | 2412.1 | 14451.0 | 2439.0 | 14561.3 | 5.97x | 2216.000 | 10640.000 | 76 / 76 | 30989 / 5186 |
| except-count | set operators | Compiled | 2396.3 | 13904.4 | 2402.5 | 14142.4 | 5.89x | 192.000 | 26320.000 | 74 / 74 | 30886 / 5218 |
| union-toarray | set operators | Compiled | 3758.5 | 24273.6 | 3806.5 | 24608.8 | 6.46x | 4216.000 | 62720.000 | 74 / 73 | 19344 / 3130 |
| join-toarray | join | Compiled | 18315.9 | 32469.5 | 18604.3 | 32727.9 | 1.76x | 56312.000 | 56536.000 | 75 / 74 | 4013 / 2244 |
| join-count | join | Compiled | 16632.0 | 27120.2 | 16764.3 | 27203.2 | 1.62x | 52288.000 | 52512.000 | 74 / 72 | 4399 / 2636 |
| groupby-select-key | group-by | Compiled | 12171.0 | 19552.5 | 12265.1 | 19678.2 | 1.60x | 32016.000 | 32176.000 | 76 / 73 | 6260 / 3703 |
| groupby-count | group-by | Compiled | 3894.3 | 17080.4 | 3943.7 | 17210.1 | 4.36x | 6000.000 | 31704.000 | 74 / 75 | 18865 / 4305 |
| todictionary | ToDictionary | Compiled | 4652.4 | 5998.5 | 4747.1 | 6065.2 | 1.28x | 22192.000 | 22192.000 | 74 / 74 | 15813 / 11926 |
| sum-selector | numeric terminals | Compiled | 277.3 | 4680.9 | 277.5 | 4685.8 | 16.89x | 0.000 | 32.000 | 75 / 75 | 270550 / 15988 |
| average-selector | numeric terminals | Compiled | 428.9 | 4934.0 | 429.6 | 4938.5 | 11.50x | 0.000 | 32.000 | 75 / 75 | 174758 / 15129 |
| max-selector | numeric terminals | Compiled | 919.1 | 5018.4 | 920.0 | 5024.0 | 5.46x | 0.000 | 32.000 | 75 / 75 | 81557 / 14936 |
| any-predicate | search terminals | Compiled | 97.0 | 345.9 | 97.2 | 346.1 | 3.56x | 0.000 | 0.000 | 75 / 75 | 775258 / 216719 |
| first-predicate | search terminals | Compiled | 75.7 | 328.9 | 75.8 | 330.4 | 4.36x | 0.000 | 0.000 | 75 / 75 | 990792 / 227077 |
| count-predicate | search terminals | Compiled | 639.5 | 1432.1 | 645.2 | 1432.5 | 2.22x | 0.000 | 0.000 | 74 / 75 | 100807 / 52369 |
| aggregate-seed | search terminals | Compiled | 274.8 | 1042.7 | 275.0 | 1043.2 | 3.79x | 0.000 | 0.000 | 75 / 75 | 273381 / 71994 |
| append-sum | kept on the BCL | Compiled | 4671.5 | 9645.3 | 4679.7 | 9653.8 | 2.06x | 32.000 | 88.000 | 75 / 75 | 16015 / 7777 |
| union-sum | kept on the BCL | Compiled | 17794.4 | 23715.0 | 18192.0 | 24116.2 | 1.33x | 58688.000 | 58696.000 | 68 / 70 | 3758 / 2910 |
| sequenceequal | kept on the BCL | Compiled | 3.2 | 55.5 | 3.2 | 55.9 | 17.52x | 0.000 | 120.000 | 71 / 74 | 22574213 / 1343946 |
| tolookup-count | kept on the BCL | Compiled | 6237.3 | 9604.8 | 6279.5 | 9755.5 | 1.55x | 12992.000 | 13024.000 | 74 / 75 | 11768 / 7674 |
| chunk-count | kept on the BCL | Fallback | 1068.7 | 1038.3 | 1082.2 | 1042.8 | 0.96x | 6464.000 | 6464.000 | 74 / 75 | 66845 / 69098 |

## Change since the previous report

Previous report: commit 947b6618cbbc2a0417e47b185350af728948dbd1, run 47982066229 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.64x -> 8.32x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 2.15x -> 2.16x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 21.78x -> 21.76x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.49x -> 10.56x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.64x -> 7.62x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 28.55x -> 28.74x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.61x -> 7.21x | 2.31x -> 4.74x | 21792.000 -> 4216.000 |
| intersect-toarray | 2.05x -> 5.97x | 1.43x -> 3.80x | 10512.000 -> 2216.000 |
| except-count | 1.59x -> 5.89x | 1.37x -> 4.36x | 26192.000 -> 192.000 |
| union-toarray | 1.84x -> 6.46x | 1.49x -> 4.11x | 62688.000 -> 4216.000 |
| join-toarray | 1.78x -> 1.76x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.67x -> 1.62x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.59x -> 1.60x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.33x -> 4.36x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.25x -> 1.28x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.88x -> 16.89x | 6.53x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 11.49x -> 11.50x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.46x -> 5.46x | 2.89x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 3.56x -> 3.56x | 2.39x -> 2.39x | 0.000 -> 0.000 |
| first-predicate | 4.38x -> 4.36x | 2.33x -> 2.33x | 0.000 -> 0.000 |
| count-predicate | 1.98x -> 2.22x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 3.80x -> 3.79x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.18x -> 2.06x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.34x -> 1.33x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 19.59x -> 17.52x | 10.44x -> 9.86x | 0.000 -> 0.000 |
| tolookup-count | 1.55x -> 1.55x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 0.99x -> 0.96x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.96x, bytes 6464.000 against 6464.000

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
| orderby-toarray | 77283 | 548126 | 7.09x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 48946 | 232223 | 4.74x |
| intersect-toarray | 48879 | 185860 | 3.80x |
| except-count | 47771 | 208422 | 4.36x |
| union-toarray | 72482 | 297938 | 4.11x |
| join-toarray | 271353 | 389187 | 1.43x |
| join-count | 245596 | 370360 | 1.51x |
| groupby-select-key | 168152 | 217990 | 1.30x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 7028 | 46127 | 6.56x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55136 | 2.90x |
| any-predicate | 1638 | 3920 | 2.39x |
| first-predicate | 1518 | 3535 | 2.33x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 5026 | 11056 | 2.20x |
| append-sum | 46152 | 96404 | 2.09x |
| union-sum | 242457 | 290234 | 1.20x |
| sequenceequal | 63 | 624 | 9.86x |
| tolookup-count | 105960 | 147087 | 1.39x |
| chunk-count | 16021 | 16030 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2824 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query21 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 176 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 78 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 35 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 25 |
| LinqLiteDemo_LinqLiteLookup_2_Enumerator<Int32__Int32>__MoveNext | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
