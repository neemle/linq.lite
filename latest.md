# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 1e23105e32d01e7658c2825394dbe717cc422506
- run: 48437892574 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-10 00:31:13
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
| where-select-sum | filter/project/aggregate | Compiled | 852.0 | 10404.8 | 853.8 | 10689.0 | 12.52x | 0.000 | 144.000 | 75 / 62 | 88045 / 5782 |
| where-captured-count | filter/project/aggregate | Compiled | 144.1 | 1535.6 | 144.2 | 1536.5 | 10.65x | 0.000 | 0.000 | 75 / 75 | 521974 / 48823 |
| select-captured-sum | filter/project/aggregate | Compiled | 565.0 | 12935.0 | 567.1 | 13246.6 | 23.36x | 0.000 | 88.000 | 75 / 75 | 132285 / 5683 |
| where-select-toarray | filter/project/aggregate | Compiled | 1024.4 | 13384.7 | 1038.2 | 13533.6 | 13.04x | 2024.000 | 2168.000 | 75 / 75 | 73465 / 5328 |
| orderby-toarray | sort | Compiled | 4465.0 | 33167.5 | 4540.3 | 33233.3 | 7.32x | 4024.000 | 16288.000 | 74 / 74 | 16207 / 2224 |
| orderby-first | sort | Compiled | 1005.6 | 27712.1 | 1007.2 | 27866.6 | 27.67x | 0.000 | 12264.000 | 75 / 74 | 74544 / 2644 |
| distinct-toarray | set operators | Compiled | 3111.6 | 19228.5 | 3152.7 | 19983.0 | 6.34x | 4216.000 | 62680.000 | 74 / 70 | 23750 / 3758 |
| intersect-toarray | set operators | Compiled | 2680.6 | 16269.7 | 2698.8 | 16675.8 | 6.18x | 2216.000 | 10640.000 | 74 / 73 | 28050 / 4265 |
| except-count | set operators | Compiled | 2910.5 | 15096.3 | 2916.3 | 15471.5 | 5.31x | 192.000 | 26320.000 | 75 / 76 | 25615 / 4919 |
| union-toarray | set operators | Compiled | 4551.5 | 25817.6 | 4621.5 | 25955.4 | 5.62x | 4216.000 | 62720.000 | 75 / 73 | 16282 / 2867 |
| join-toarray | join | Compiled | 6793.3 | 35584.5 | 6904.8 | 36092.9 | 5.23x | 10168.000 | 56536.000 | 73 / 72 | 10620 / 2006 |
| join-count | join | Compiled | 5084.8 | 30447.6 | 5100.1 | 31142.1 | 6.11x | 6144.000 | 52512.000 | 74 / 71 | 14556 / 2275 |
| groupby-select-key | group-by | Compiled | 3016.6 | 19477.9 | 3025.8 | 19777.2 | 6.54x | 496.000 | 32176.000 | 75 / 75 | 24847 / 3807 |
| groupby-count | group-by | Compiled | 2894.1 | 17793.5 | 2899.7 | 17899.2 | 6.17x | 80.000 | 31704.000 | 75 / 75 | 25883 / 4227 |
| todictionary | ToDictionary | Compiled | 7391.0 | 6552.4 | 7423.0 | 6576.6 | 0.89x | 22192.000 | 22192.000 | 75 / 75 | 10140 / 11459 |
| sum-selector | numeric terminals | Compiled | 444.3 | 6571.2 | 445.0 | 6844.5 | 15.38x | 0.000 | 32.000 | 74 / 78 | 165205 / 11413 |
| average-selector | numeric terminals | Compiled | 825.7 | 6025.6 | 826.5 | 6030.5 | 7.30x | 0.000 | 32.000 | 75 / 75 | 90909 / 12436 |
| max-selector | numeric terminals | Compiled | 1132.9 | 6308.2 | 1137.8 | 6312.1 | 5.55x | 0.000 | 32.000 | 75 / 75 | 66060 / 11879 |
| any-predicate | search terminals | Compiled | 47.8 | 447.9 | 51.0 | 448.2 | 8.79x | 0.000 | 0.000 | 81 / 75 | 1586565 / 167394 |
| first-predicate | search terminals | Compiled | 39.2 | 346.1 | 39.2 | 346.6 | 8.84x | 0.000 | 0.000 | 75 / 75 | 1912231 / 216182 |
| count-predicate | search terminals | Compiled | 77.5 | 1535.0 | 77.8 | 1536.2 | 19.74x | 0.000 | 0.000 | 76 / 75 | 975799 / 48868 |
| aggregate-seed | search terminals | Compiled | 444.2 | 1641.9 | 445.3 | 1643.0 | 3.69x | 0.000 | 0.000 | 74 / 75 | 165917 / 45661 |
| concat-count | concat | Compiled | 12.0 | 27.0 | 12.0 | 27.0 | 2.25x | 40.000 | 56.000 | 70 / 75 | 5860869 / 2799567 |
| concat-longcount | concat | Compiled | 7831.4 | 15632.9 | 7836.9 | 15647.5 | 2.00x | 104.000 | 120.000 | 65 / 75 | 8327 / 4792 |
| concat-last | concat | Compiled | 12.4 | 25.2 | 12.5 | 25.6 | 2.06x | 40.000 | 56.000 | 73 / 74 | 5824882 / 2792459 |
| concat-elementat | concat | Compiled | 13.8 | 31.8 | 14.8 | 31.9 | 2.15x | 40.000 | 56.000 | 75 / 75 | 5160602 / 2345541 |
| concat-toarray | concat | Compiled | 241.7 | 20733.8 | 242.8 | 21249.0 | 87.52x | 6064.000 | 6144.000 | 71 / 77 | 308764 / 3592 |
| concat-four-toarray | concat | Compiled | 526.2 | 55047.9 | 527.7 | 55155.9 | 104.52x | 14080.000 | 14336.000 | 75 / 75 | 142024 / 1362 |
| concat-three-tolist | concat | Compiled | 417.9 | 31487.0 | 420.6 | 33942.1 | 80.70x | 10104.000 | 33264.000 | 75 / 75 | 180037 / 2200 |
| concat-lists-toarray | concat | Compiled | 243.0 | 23990.0 | 244.9 | 24055.0 | 98.24x | 6024.000 | 6160.000 | 74 / 76 | 302415 / 3140 |
| concat-lists-any | concat | Compiled | 10.9 | 51.7 | 10.9 | 52.0 | 4.76x | 0.000 | 96.000 | 75 / 74 | 6868911 / 1429782 |
| append-prepend-count | append/prepend consumer shapes | Compiled | 1437.5 | 18449.6 | 1438.4 | 18884.8 | 13.13x | 0.000 | 408.000 | 75 / 75 | 52114 / 3970 |
| shape-old-emission | append/prepend consumer shapes | Hand-written | 1632.1 | 1634.2 | 1635.2 | 1636.7 | 1.00x | 0.000 | 0.000 | 75 / 75 | 45665 / 45831 |
| shape-state-machine | append/prepend consumer shapes | Hand-written | 7666.6 | 7651.0 | 7696.1 | 7656.5 | 0.99x | 32.000 | 32.000 | 75 / 75 | 9791 / 8797 |
| shape-inline-duplicate | append/prepend consumer shapes | Hand-written | 1441.4 | 1441.2 | 1442.9 | 1443.4 | 1.00x | 0.000 | 0.000 | 75 / 76 | 52372 / 52343 |
| shape-local-function | append/prepend consumer shapes | Hand-written | 1442.1 | 1441.8 | 1442.9 | 1442.8 | 1.00x | 0.000 | 0.000 | 76 / 75 | 52369 / 52282 |
| append-prepend-captured | append/prepend consumer shapes | Compiled | 3302.7 | 15994.1 | 3304.5 | 16033.6 | 4.85x | 0.000 | 408.000 | 75 / 75 | 22702 / 4683 |
| append-sum | kept on the BCL | Compiled | 284.4 | 13631.1 | 284.8 | 14521.9 | 50.99x | 0.000 | 88.000 | 74 / 79 | 261840 / 5165 |
| union-sum | kept on the BCL | Compiled | 10382.0 | 22642.6 | 10873.2 | 22769.4 | 2.09x | 256.000 | 58696.000 | 78 / 75 | 7177 / 3283 |
| sequenceequal | kept on the BCL | Compiled | 3.5 | 66.2 | 3.6 | 68.2 | 19.21x | 0.000 | 120.000 | 75 / 73 | 21140005 / 1062002 |
| tolookup-count | kept on the BCL | Compiled | 10249.1 | 12108.7 | 10264.5 | 12322.0 | 1.20x | 12992.000 | 13024.000 | 75 / 75 | 7288 / 6050 |
| chunk-count | kept on the BCL | Compiled | 3.0 | 1060.7 | 3.0 | 1091.1 | 363.20x | 0.000 | 6464.000 | 72 / 70 | 25011155 / 65501 |

## Change since the previous report

Previous report: commit 714cdd816f92f6e5504f1b55e568c429ade6cd1c, run 48394059327 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 12.40x -> 12.52x | 4.64x -> 4.65x | 0.000 -> 0.000 |
| where-captured-count | 10.82x -> 10.65x | 6.99x -> 6.99x | 0.000 -> 0.000 |
| select-captured-sum | 20.75x -> 23.36x | 8.51x -> 8.51x | 0.000 -> 0.000 |
| where-select-toarray | 9.92x -> 13.04x | 6.05x -> 6.04x | 2024.000 -> 2024.000 |
| orderby-toarray | 6.18x -> 7.32x | 7.08x -> 7.08x | 4024.000 -> 4024.000 |
| orderby-first | 27.00x -> 27.67x | 25.35x -> 25.35x | 0.000 -> 0.000 |
| distinct-toarray | 6.66x -> 6.34x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 5.74x -> 6.18x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.54x -> 5.31x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 5.79x -> 5.62x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.42x -> 5.23x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.31x -> 6.11x | 4.11x -> 4.11x | 6144.000 -> 6144.000 |
| groupby-select-key | 7.22x -> 6.54x | 4.30x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 6.76x -> 6.17x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.26x -> 0.89x | 1.14x -> 1.14x | 22192.000 -> 22192.000 |
| sum-selector | 13.53x -> 15.38x | 5.11x -> 5.08x | 0.000 -> 0.000 |
| average-selector | 7.28x -> 7.30x | 3.36x -> 3.35x | 0.000 -> 0.000 |
| max-selector | 4.88x -> 5.55x | 2.62x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 6.49x -> 8.79x | 4.09x -> 4.13x | 0.000 -> 0.000 |
| first-predicate | 8.79x -> 8.84x | 4.79x -> 4.94x | 0.000 -> 0.000 |
| count-predicate | 20.04x -> 19.74x | 7.14x -> 7.02x | 0.000 -> 0.000 |
| aggregate-seed | 3.68x -> 3.69x | 1.57x -> 1.58x | 0.000 -> 0.000 |
| concat-count | 2.30x -> 2.25x | 3.07x -> 3.06x | 40.000 -> 40.000 |
| concat-longcount | 1.68x -> 2.00x | 1.63x -> 1.63x | 104.000 -> 104.000 |
| concat-last | 2.04x -> 2.06x | 2.47x -> 2.47x | 40.000 -> 40.000 |
| concat-elementat | 2.58x -> 2.15x | 3.10x -> 3.10x | 40.000 -> 40.000 |
| concat-toarray | 73.95x -> 87.52x | 47.85x -> 47.67x | 6064.000 -> 6064.000 |
| concat-four-toarray | 82.15x -> 104.52x | 52.79x -> 52.84x | 14080.000 -> 14080.000 |
| concat-three-tolist | 57.76x -> 80.70x | 51.20x -> 51.71x | 10104.000 -> 10104.000 |
| concat-lists-toarray | 77.49x -> 98.24x | 51.67x -> 51.57x | 6024.000 -> 6024.000 |
| concat-lists-any | 6.07x -> 4.76x | 6.67x -> 6.61x | 0.000 -> 0.000 |
| append-prepend-count | 11.39x -> 13.13x | 5.52x -> 5.52x | 0.000 -> 0.000 |
| shape-old-emission | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-state-machine | 0.99x -> 0.99x | 1.00x -> 1.00x | 32.000 -> 32.000 |
| shape-inline-duplicate | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-local-function | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| append-prepend-captured | 4.73x -> 4.85x | 3.54x -> 3.54x | 0.000 -> 0.000 |
| append-sum | 46.46x -> 50.99x | 16.07x -> 15.97x | 0.000 -> 0.000 |
| union-sum | 2.64x -> 2.09x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 16.75x -> 19.21x | 11.51x -> 10.87x | 0.000 -> 0.000 |
| tolookup-count | 1.24x -> 1.20x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 425.89x -> 363.20x | 484.70x -> 480.43x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 4 rows kept on the BCL or written by hand (identical code in both builds) differ by 0.99x to 1.00x; a compiled row inside that band is not distinguishable from the BCL by time.

- todictionary: compiled, speed-up 0.89x, bytes 22192.000 against 22192.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 17996 | 83705 | 4.65x |
| where-captured-count | 1797 | 12558 | 6.99x |
| select-captured-sum | 10034 | 85388 | 8.51x |
| where-select-toarray | 15664 | 94572 | 6.04x |
| orderby-toarray | 77444 | 548107 | 7.08x |
| orderby-first | 19074 | 483439 | 25.35x |
| distinct-toarray | 48971 | 232244 | 4.74x |
| intersect-toarray | 48870 | 185816 | 3.80x |
| except-count | 47796 | 208390 | 4.36x |
| union-toarray | 72478 | 297948 | 4.11x |
| join-toarray | 115797 | 389169 | 3.36x |
| join-count | 90076 | 370356 | 4.11x |
| groupby-select-key | 50754 | 218186 | 4.30x |
| groupby-count | 48469 | 204260 | 4.21x |
| todictionary | 89525 | 101664 | 1.14x |
| sum-selector | 9067 | 46089 | 5.08x |
| average-selector | 14075 | 47135 | 3.35x |
| max-selector | 21052 | 55135 | 2.62x |
| any-predicate | 959 | 3958 | 4.13x |
| first-predicate | 716 | 3532 | 4.94x |
| count-predicate | 1790 | 12560 | 7.02x |
| aggregate-seed | 7026 | 11084 | 1.58x |
| concat-count | 135 | 412 | 3.06x |
| concat-longcount | 60300 | 98022 | 1.63x |
| concat-last | 146 | 361 | 2.47x |
| concat-elementat | 150 | 466 | 3.10x |
| concat-toarray | 2625 | 125129 | 47.67x |
| concat-four-toarray | 5461 | 288520 | 52.84x |
| concat-three-tolist | 4300 | 222331 | 51.71x |
| concat-lists-toarray | 2602 | 134193 | 51.57x |
| concat-lists-any | 84 | 555 | 6.61x |
| append-prepend-count | 21806 | 120392 | 5.52x |
| shape-old-emission | 32862 | 32825 | 1.00x |
| shape-state-machine | 68209 | 68241 | 1.00x |
| shape-inline-duplicate | 21795 | 21763 | 1.00x |
| shape-local-function | 21795 | 21801 | 1.00x |
| append-prepend-captured | 42261 | 149431 | 3.54x |
| append-sum | 6039 | 96418 | 15.97x |
| union-sum | 112962 | 290261 | 2.57x |
| sequenceequal | 60 | 653 | 10.87x |
| tolookup-count | 105975 | 147129 | 1.39x |
| chunk-count | 34 | 16258 | 480.43x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 4561 instructions in 56 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 10918 instructions in 248 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query24 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query32 | 306 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 276 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 195 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 189 |
| LinqLiteDemo_LinqLiteGenerated__Query31 | 180 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 162 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 158 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query36 | 129 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 113 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 105 |
| LinqLiteDemo_LinqLiteGenerated__Query33 | 90 |
| LinqLiteDemo_LinqLiteGenerated__Query35 | 90 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query34 | 80 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query30 | 66 |
| LinqLiteDemo_LinqLiteGenerated__Query37 | 64 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query27 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 57 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 54 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_ICollection_System_Linq_IGrouping_K_V___CopyTo | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query29 | 50 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.

## Machine code of the hot path (NativeAOT without the library against NativeAOT with it)

Hot code of each workload and build: measured for 9 of 42 workloads (the others are marked in the tables)

The hot method is located from the execution: callgrind profiles each workload per instruction address with a few and with more iterations, and the instructions that the extra iterations execute (the difference divided by the extra operations, so the start-up of the runtime cancels) are mapped onto the symbols of the build's debug file; the symbols that hold 95% of them (at most 8) are the hot set. The dynamic columns weigh each executed instruction by how often one operation executes it (from the profile and the disassembly of the stripped binary, objdump). The static columns count the instructions of the hot symbols themselves. Both are of this run; no number here is a limit or a pin.

- calls: `call` instructions (direct and indirect); indirect: calls through a register or memory (a delegate invocation, an interface or virtual dispatch); allocation: calls whose target is a NativeAOT allocation helper (`RhpNew*`, `RhpGcAlloc*`, by symbol name; the targets counted are listed under the table); branches: conditional jumps; vector: instructions on SIMD registers that are not scalar floating point (a mnemonic heuristic, `movd`/`movq`/`*ss`/`*sd` excluded).

| workload | build | hot symbols (largest first) | Ir/op | static instructions (hot set) | calls/op | indirect calls/op | allocation calls/op | branches/op | vector/op | static calls | static indirect | static vector |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query28` | 18027 | 37 | 0.0 | 0.0 | 0.0 | 2336 | 0.0 | 2.0 | 0.0 | 0.0 |
| where-select-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631c0 to 0x40e8c1e, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| where-captured-count | library | `LinqLiteDemo_LinqLiteGenerated__Query27` | 1793 | 60 | 0.0 | 0.0 | 0.0 | 254 | 758 | 2.0 | 0.0 | 11.0 |
| where-captured-count | plain | `System_Linq_System_Linq_Enumerable__Count_0<Int32>`, `LinqLiteDemoBaseline_Program___c__DisplayClass2_0___Workload...` | 12552 | 96 | 1000 | 1000 | 0.0 | 2004 | 0.0 | 11.0 | 7.0 | 0.0 |
| select-captured-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query26` | 10028 | 27 | 0.0 | 0.0 | 0.0 | 2002 | 0.0 | 2.0 | 0.0 | 0.0 |
| select-captured-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631c0 to 0x40e8c1e, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| where-select-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query25`, `S_P_CoreLib_System_SpanHelpers__Memmove`, `S_P_CoreLib_System_Buffers_SharedArrayPool_1<Int32>__Return` | 14931 | 375 | 11.0 | 0.0 | 0.0 | 3632 | 512 | 29.0 | 2.0 | 24.0 |
| where-select-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 30 %; executed addresses 0x1d341 to 0x40ee5f1, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| orderby-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6e20 to 0x40cd60a, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| orderby-toarray | plain | `System_Linq_System_Linq_Enumerable_EnumerableSorter_2<Int32_...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...` | 533315 | 509 | 14057 | 13771 | 2.0 | 56581 | 20.0 | 36.0 | 11.0 | 8.0 |
| orderby-first | library | `LinqLiteDemo_LinqLiteGenerated__Query23` | 19033 | 54 | 0.0 | 0.0 | 0.0 | 3002 | 0.0 | 4.0 | 0.0 | 0.0 |
| orderby-first | plain | `System_Linq_System_Linq_Enumerable_EnumerableSorter_2<Int32_...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...` | 479906 | 318 | 12037 | 11768 | 1.0 | 51563 | 0.0 | 16.0 | 6.0 | 0.0 |
| distinct-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query22`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 47302 | 140 | 8.0 | 0.0 | 0.0 | 11003 | 2.0 | 11.0 | 0.0 | 2.0 |
| distinct-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8160 to 0x40ee5f1, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| intersect-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query21`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 48122 | 248 | 11.0 | 0.0 | 0.0 | 10507 | 2.0 | 22.0 | 0.0 | 2.0 |
| intersect-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x8160 to 0x40ee5f1, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| except-count | library | `LinqLiteDemo_LinqLiteGenerated__Query20`, `LinqLiteDemo_LinqLiteIntSet__ForExcept`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 47740 | 212 | 6.0 | 0.0 | 0.0 | 12009 | 2.0 | 18.0 | 0.0 | 2.0 |
| except-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x8160 to 0x40e6d73, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| union-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query19`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 70850 | 171 | 8.0 | 0.0 | 0.0 | 15010 | 2.0 | 13.0 | 0.0 | 2.0 |
| union-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8160 to 0x40ee5f1, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| join-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x7fe0 to 0x40ca36a, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| join-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 57 %; executed addresses 0x8160 to 0x40ee5f1, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| join-count | library | `LinqLiteDemo_LinqLiteGenerated__Query17`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build` | 88653 | 592 | 7.0 | 0.0 | 4.0 | 19012 | 0.0 | 25.0 | 0.0 | 0.0 |
| join-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8160 to 0x40e91a8, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| groupby-select-key | library | `LinqLiteDemo_LinqLiteGenerated__Query16` | 50441 | 162 | 5.0 | 0.0 | 0.0 | 8294 | 2.0 | 11.0 | 0.0 | 2.0 |
| groupby-select-key | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8160 to 0x40efc3c, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| groupby-count | library | `LinqLiteDemo_LinqLiteGenerated__Query15` | 48418 | 105 | 1.0 | 0.0 | 0.0 | 8003 | 0.0 | 5.0 | 0.0 | 0.0 |
| groupby-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8160 to 0x40eeee7, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| todictionary | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x7fe0 to 0x40cc47a, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| todictionary | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x8160 to 0x40e901d, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| sum-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query13` | 9026 | 27 | 0.0 | 0.0 | 0.0 | 2002 | 0.0 | 2.0 | 0.0 | 0.0 |
| sum-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x631c0 to 0x40e8d3d, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| average-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query12` | 14040 | 53 | 0.0 | 0.0 | 0.0 | 3002 | 2.0 | 5.0 | 0.0 | 2.0 |
| average-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x631c0 to 0x40e92b1, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| max-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query11` | 21053 | 57 | 0.0 | 0.0 | 0.0 | 3002 | 0.0 | 4.0 | 0.0 | 0.0 |
| max-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x631c0 to 0x40e89df, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| any-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query10` | 918 | 54 | 0.0 | 0.0 | 0.0 | 164 | 406 | 2.0 | 0.0 | 6.0 |
| any-predicate | plain | `System_Linq_System_Linq_Enumerable__Any_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__2_55` | 3914 | 107 | 322 | 322 | 0.0 | 647 | 0.0 | 11.0 | 7.0 | 0.0 |
| first-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query9` | 741 | 62 | 0.0 | 0.0 | 0.0 | 135 | 311 | 4.0 | 0.0 | 6.0 |
| first-predicate | plain | `System_Linq_System_Linq_Enumerable__TryGetFirst_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__2_56` | 3532 | 118 | 248 | 248 | 0.0 | 499 | 0.0 | 11.0 | 7.0 | 0.0 |
| count-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query8` | 1790 | 60 | 0.0 | 0.0 | 0.0 | 254 | 758 | 2.0 | 0.0 | 11.0 |
| count-predicate | plain | `System_Linq_System_Linq_Enumerable__Count_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__2_57` | 12552 | 96 | 1000 | 1000 | 0.0 | 2004 | 0.0 | 11.0 | 7.0 | 0.0 |
| aggregate-seed | library | `LinqLiteDemo_LinqLiteGenerated__Query7` | 7022 | 22 | 0.0 | 0.0 | 0.0 | 1002 | 0.0 | 1.0 | 0.0 | 0.0 |
| aggregate-seed | plain | `System_Linq_System_Linq_Enumerable__Aggregate_0<Int32__Int64...`, `LinqLiteDemoBaseline_Program___c___Workloads_b__2_58` | 11052 | 90 | 1000 | 1000 | 0.0 | 1004 | 0.0 | 10.0 | 7.0 | 0.0 |
| concat-count | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 47 %; executed addresses 0x631f0 to 0x40c62e3, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| concat-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 9 %; executed addresses 0x631c0 to 0x40e69b0, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| concat-longcount | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63040 to 0x40c9e2c, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| concat-longcount | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 23 %; executed addresses 0x631c0 to 0x40e6a25, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| concat-last | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 48 %; executed addresses 0x631f0 to 0x40c9df8, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| concat-last | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 32 %; executed addresses 0x631c0 to 0x40e719c, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| concat-elementat | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 48 %; executed addresses 0x631f0 to 0x40c9df8, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| concat-elementat | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 14 %; executed addresses 0x631c0 to 0x40ee5f1, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| concat-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 76 %; executed addresses 0x7fe0 to 0x40c62fb, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| concat-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x8160 to 0x40ee5f1, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| concat-four-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 87 %; executed addresses 0x7fe0 to 0x40c62fb, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| concat-four-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x8160 to 0x40ee5f1, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| concat-three-tolist | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 83 %; executed addresses 0x7fe0 to 0x40cb608, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| concat-three-tolist | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 27 %; executed addresses 0x8160 to 0x40e7742, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| concat-lists-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 75 %; executed addresses 0x7fe0 to 0x40cb652, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| concat-lists-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x8160 to 0x40f0cc8, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| concat-lists-any | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 29 %; executed addresses 0x63780 to 0x40cb423, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| concat-lists-any | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 43 %; executed addresses 0x631c0 to 0x40f0cc8, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| append-prepend-count | library | `LinqLiteDemo_LinqLiteGenerated__Query6` | 21802 | 113 | 0.0 | 0.0 | 0.0 | 2641 | 0.0 | 2.0 | 0.0 | 0.0 |
| append-prepend-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631c0 to 0x40e68d0, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| shape-old-emission | library | `LinqLiteDemo_Program__ShapeOldEmission` | 32860 | 81 | 0.0 | 0.0 | 0.0 | 5656 | 0.0 | 2.0 | 0.0 | 0.0 |
| shape-old-emission | plain | `LinqLiteDemoBaseline_Program__ShapeOldEmission` | 32860 | 81 | 0.0 | 0.0 | 0.0 | 5656 | 0.0 | 2.0 | 0.0 | 0.0 |
| shape-state-machine | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x63040 to 0x40c9e2c, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| shape-state-machine | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x631c0 to 0x40caafc, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| shape-inline-duplicate | library | `LinqLiteDemo_Program__ShapeInlineDuplicate` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-inline-duplicate | plain | `LinqLiteDemoBaseline_Program__ShapeInlineDuplicate` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-local-function | library | `LinqLiteDemo_Program__ShapeLocalFunction` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-local-function | plain | `LinqLiteDemoBaseline_Program__ShapeLocalFunction` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| append-prepend-captured | library | `LinqLiteDemo_LinqLiteGenerated__Query5` | 42266 | 195 | 0.0 | 0.0 | 0.0 | 3005 | 0.0 | 1.0 | 0.0 | 0.0 |
| append-prepend-captured | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631c0 to 0x40e93e1, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| append-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query4` | 6028 | 25 | 0.0 | 0.0 | 0.0 | 2003 | 0.0 | 2.0 | 0.0 | 0.0 |
| append-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631c0 to 0x40e8c1e, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| union-sum | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x63040 to 0x40c9e2c, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| union-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8160 to 0x40e8c1e, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| sequenceequal | library | `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_Program___c__DisplayClass2_0___Workloads_b__30`, `LinqLiteDemo_Program__Main` | 60.0 | 495 | 2.0 | 1.0 | 0.0 | 10.0 | 0.0 | 66.0 | 7.0 | 2.0 |
| sequenceequal | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x631c0 to 0x40e79a6, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| tolookup-count | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x7fe0 to 0x40e3be0, code of the binary 0x4000 to 0xebb77) | | | | | | | | | | |
| tolookup-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 17 %; executed addresses 0x8160 to 0x40e88ec, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |
| chunk-count | library | `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_Program__Main`, `LinqLiteDemo_Program___c__DisplayClass2_0___Workloads_b__32` | 35.0 | 474 | 2.0 | 1.0 | 0.0 | 4.0 | 0.0 | 67.0 | 7.0 | 2.0 |
| chunk-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 65 %; executed addresses 0x8160 to 0x40eeebd, code of the binary 0x4000 to 0xf0ce7) | | | | | | | | | | |

### Verdict per workload (library against plain, same run)

`leaner`: fewer instructions per operation and no more calls, indirect calls or allocation calls; `same`: the same instructions per operation within 2% and no more of the three kinds of call; `not leaner`: the reasons are listed; `no verdict`: a side has no usable profile.

| workload | library status | verdict | reasons |
|---|---|---|---|
| where-select-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631c0 to 0x40e8c1e, code of the binary 0x4000 to 0xf0ce7) |
| where-captured-count | Compiled | leaner |  |
| select-captured-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631c0 to 0x40e8c1e, code of the binary 0x4000 to 0xf0ce7) |
| where-select-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 30 %; executed addresses 0x1d341 to 0x40ee5f1, code of the binary 0x4000 to 0xf0ce7) |
| orderby-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6e20 to 0x40cd60a, code of the binary 0x4000 to 0xebb77) |
| orderby-first | Compiled | leaner |  |
| distinct-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8160 to 0x40ee5f1, code of the binary 0x4000 to 0xf0ce7) |
| intersect-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x8160 to 0x40ee5f1, code of the binary 0x4000 to 0xf0ce7) |
| except-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x8160 to 0x40e6d73, code of the binary 0x4000 to 0xf0ce7) |
| union-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8160 to 0x40ee5f1, code of the binary 0x4000 to 0xf0ce7) |
| join-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x7fe0 to 0x40ca36a, code of the binary 0x4000 to 0xebb77) |
| join-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8160 to 0x40e91a8, code of the binary 0x4000 to 0xf0ce7) |
| groupby-select-key | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8160 to 0x40efc3c, code of the binary 0x4000 to 0xf0ce7) |
| groupby-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8160 to 0x40eeee7, code of the binary 0x4000 to 0xf0ce7) |
| todictionary | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x7fe0 to 0x40cc47a, code of the binary 0x4000 to 0xebb77) |
| sum-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x631c0 to 0x40e8d3d, code of the binary 0x4000 to 0xf0ce7) |
| average-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x631c0 to 0x40e92b1, code of the binary 0x4000 to 0xf0ce7) |
| max-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x631c0 to 0x40e89df, code of the binary 0x4000 to 0xf0ce7) |
| any-predicate | Compiled | leaner |  |
| first-predicate | Compiled | leaner |  |
| count-predicate | Compiled | leaner |  |
| aggregate-seed | Compiled | leaner |  |
| concat-count | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 47 %; executed addresses 0x631f0 to 0x40c62e3, code of the binary 0x4000 to 0xebb77) |
| concat-longcount | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63040 to 0x40c9e2c, code of the binary 0x4000 to 0xebb77) |
| concat-last | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 48 %; executed addresses 0x631f0 to 0x40c9df8, code of the binary 0x4000 to 0xebb77) |
| concat-elementat | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 48 %; executed addresses 0x631f0 to 0x40c9df8, code of the binary 0x4000 to 0xebb77) |
| concat-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 76 %; executed addresses 0x7fe0 to 0x40c62fb, code of the binary 0x4000 to 0xebb77) |
| concat-four-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 87 %; executed addresses 0x7fe0 to 0x40c62fb, code of the binary 0x4000 to 0xebb77) |
| concat-three-tolist | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 83 %; executed addresses 0x7fe0 to 0x40cb608, code of the binary 0x4000 to 0xebb77) |
| concat-lists-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 75 %; executed addresses 0x7fe0 to 0x40cb652, code of the binary 0x4000 to 0xebb77) |
| concat-lists-any | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 29 %; executed addresses 0x63780 to 0x40cb423, code of the binary 0x4000 to 0xebb77) |
| append-prepend-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631c0 to 0x40e68d0, code of the binary 0x4000 to 0xf0ce7) |
| shape-old-emission | Hand-written | same | it executes 32860 instructions per operation against 32860 |
| shape-state-machine | Hand-written | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x63040 to 0x40c9e2c, code of the binary 0x4000 to 0xebb77) |
| shape-inline-duplicate | Hand-written | same | it executes 21796 instructions per operation against 21796 |
| shape-local-function | Hand-written | same | it executes 21796 instructions per operation against 21796 |
| append-prepend-captured | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631c0 to 0x40e93e1, code of the binary 0x4000 to 0xf0ce7) |
| append-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631c0 to 0x40e8c1e, code of the binary 0x4000 to 0xf0ce7) |
| union-sum | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x63040 to 0x40c9e2c, code of the binary 0x4000 to 0xebb77) |
| sequenceequal | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x631c0 to 0x40e79a6, code of the binary 0x4000 to 0xf0ce7) |
| tolookup-count | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x7fe0 to 0x40e3be0, code of the binary 0x4000 to 0xebb77) |
| chunk-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 65 %; executed addresses 0x8160 to 0x40eeebd, code of the binary 0x4000 to 0xf0ce7) |

### Workloads where the library side is not leaner

- shape-old-emission (Hand-written): same; it executes 32860 instructions per operation against 32860
- shape-inline-duplicate (Hand-written): same; it executes 21796 instructions per operation against 21796
- shape-local-function (Hand-written): same; it executes 21796 instructions per operation against 21796

Without a verdict: where-select-sum, select-captured-sum, where-select-toarray, orderby-toarray, distinct-toarray, intersect-toarray, except-count, union-toarray, join-toarray, join-count, groupby-select-key, groupby-count, todictionary, sum-selector, average-selector, max-selector, concat-count, concat-longcount, concat-last, concat-elementat, concat-toarray, concat-four-toarray, concat-three-tolist, concat-lists-toarray, concat-lists-any, append-prepend-count, shape-state-machine, append-prepend-captured, append-sum, union-sum, sequenceequal, tolookup-count, chunk-count (the reason is in the table).

Call targets counted as allocations: `RhpNewArrayFast`, `RhpNewFast`

Other direct call targets of the hot paths (the most executed ones of each row, to check that no allocation helper is missing from the rule above): `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow`, `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray`, `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_LinqLiteIntSet__Fits`, `LinqLiteDemo_LinqLiteIntSet__ForDistinct`, `LinqLiteDemo_LinqLiteIntSet__ForExcept`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__ForKeys`, `LinqLiteDemo_LinqLiteIntSet__ForUnion`, `LinqLiteDemo_LinqLiteIntSet__Scan`, `LinqLiteDemo_LinqLiteIntSet__Span`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build`, `RhpAssignRefESI`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int32>__SwapI...`, `S_P_CoreLib_System_SpanHelpers__ClearWithoutReferences`, `System_Linq_System_Collections_Generic_SegmentedArrayBuilder_1<Int32>_...`
