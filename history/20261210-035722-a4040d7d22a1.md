# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: a4040d7d22a1dd8a5d1866be4f1e4464f7bf864f
- run: 48466038344 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-10 03:57:20
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: AMD EPYC 7763 64-Core Processor, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 1054.0 | 13061.5 | 1056.8 | 13166.6 | 12.46x | 0.000 | 144.000 | 76 / 72 | 71500 / 5728 |
| where-captured-count | filter/project/aggregate | Compiled | 164.3 | 1775.5 | 164.6 | 1778.1 | 10.81x | 0.000 | 0.000 | 75 / 75 | 457244 / 42259 |
| select-captured-sum | filter/project/aggregate | Compiled | 650.7 | 13789.4 | 651.4 | 13825.5 | 21.22x | 0.000 | 88.000 | 72 / 72 | 111819 / 5435 |
| where-select-toarray | filter/project/aggregate | Compiled | 1499.4 | 15205.0 | 1509.4 | 15437.0 | 10.23x | 2024.000 | 2168.000 | 74 / 75 | 49069 / 4870 |
| orderby-toarray | sort | Compiled | 6080.8 | 39720.4 | 6103.9 | 39910.5 | 6.54x | 4024.000 | 16288.000 | 75 / 74 | 12417 / 1885 |
| orderby-first | sort | Compiled | 1180.7 | 31999.2 | 1182.4 | 32134.2 | 27.18x | 0.000 | 12264.000 | 75 / 75 | 63513 / 2332 |
| distinct-toarray | set operators | Compiled | 4079.3 | 26313.9 | 4300.1 | 26655.3 | 6.20x | 4216.000 | 62680.000 | 64 / 75 | 14789 / 2754 |
| intersect-toarray | set operators | Compiled | 3392.8 | 21394.3 | 3419.6 | 21842.5 | 6.39x | 2216.000 | 10640.000 | 74 / 74 | 21548 / 3441 |
| except-count | set operators | Compiled | 3447.1 | 19658.3 | 3455.0 | 20443.3 | 5.92x | 192.000 | 26320.000 | 75 / 76 | 21758 / 3713 |
| union-toarray | set operators | Compiled | 5878.2 | 34968.1 | 6071.6 | 35244.0 | 5.80x | 4216.000 | 62720.000 | 76 / 76 | 12387 / 2153 |
| join-toarray | join | Compiled | 8862.4 | 48030.9 | 8967.5 | 48449.3 | 5.40x | 10168.000 | 56536.000 | 74 / 74 | 8283 / 1535 |
| join-count | join | Compiled | 6545.5 | 40936.1 | 6602.5 | 41589.9 | 6.30x | 6144.000 | 52512.000 | 74 / 75 | 11438 / 1813 |
| groupby-select-key | group-by | Compiled | 3488.1 | 25457.6 | 3496.8 | 25607.9 | 7.32x | 496.000 | 32176.000 | 75 / 75 | 21423 / 2936 |
| groupby-count | group-by | Compiled | 3255.9 | 22210.1 | 3270.6 | 22765.0 | 6.96x | 80.000 | 31704.000 | 74 / 75 | 22894 / 3313 |
| todictionary | ToDictionary | Compiled | 6897.2 | 9118.7 | 7182.7 | 9337.3 | 1.30x | 22192.000 | 22192.000 | 73 / 75 | 10204 / 8010 |
| sum-selector | numeric terminals | Compiled | 507.3 | 6860.3 | 507.9 | 7183.0 | 14.14x | 0.000 | 32.000 | 75 / 78 | 147667 / 10933 |
| average-selector | numeric terminals | Compiled | 940.8 | 7172.3 | 943.6 | 7183.8 | 7.61x | 0.000 | 32.000 | 75 / 72 | 79513 / 10445 |
| max-selector | numeric terminals | Compiled | 1440.1 | 7247.5 | 1444.3 | 7264.2 | 5.03x | 0.000 | 32.000 | 75 / 75 | 51776 / 10329 |
| any-predicate | search terminals | Compiled | 78.4 | 510.0 | 78.5 | 510.5 | 6.50x | 0.000 | 0.000 | 76 / 75 | 972801 / 146658 |
| first-predicate | search terminals | Compiled | 44.9 | 394.6 | 45.0 | 395.2 | 8.79x | 0.000 | 0.000 | 75 / 75 | 1669458 / 189600 |
| count-predicate | search terminals | Compiled | 88.1 | 1768.3 | 88.3 | 1771.3 | 20.05x | 0.000 | 0.000 | 75 / 75 | 849799 / 42331 |
| aggregate-seed | search terminals | Compiled | 508.9 | 1871.6 | 509.6 | 1873.7 | 3.68x | 0.000 | 0.000 | 76 / 75 | 148562 / 40065 |
| concat-count | concat | Compiled | 14.7 | 35.7 | 15.3 | 35.9 | 2.34x | 40.000 | 56.000 | 74 / 75 | 4793972 / 2106448 |
| concat-longcount | concat | Compiled | 8468.4 | 15017.1 | 8475.7 | 15044.7 | 1.78x | 104.000 | 120.000 | 75 / 75 | 8827 / 4993 |
| concat-last | concat | Compiled | 17.1 | 31.8 | 17.6 | 33.0 | 1.87x | 40.000 | 56.000 | 73 / 69 | 4563258 / 2263035 |
| concat-elementat | concat | Compiled | 16.2 | 40.8 | 16.4 | 41.0 | 2.50x | 40.000 | 56.000 | 65 / 74 | 3965110 / 1832969 |
| concat-toarray | concat | Compiled | 383.6 | 26719.9 | 407.5 | 27078.8 | 66.45x | 6064.000 | 6144.000 | 73 / 73 | 192979 / 2782 |
| concat-four-toarray | concat | Compiled | 855.4 | 62849.0 | 898.4 | 63298.1 | 70.46x | 14080.000 | 14336.000 | 67 / 73 | 74945 / 1129 |
| concat-three-tolist | concat | Compiled | 660.4 | 36901.9 | 724.8 | 37707.7 | 52.03x | 10104.000 | 33264.000 | 73 / 75 | 106249 / 1989 |
| concat-lists-toarray | concat | Compiled | 376.4 | 28444.3 | 406.6 | 28478.3 | 70.05x | 6024.000 | 6160.000 | 77 / 75 | 189085 / 2643 |
| concat-lists-any | concat | Compiled | 10.6 | 63.3 | 10.6 | 63.7 | 6.01x | 0.000 | 96.000 | 75 / 75 | 7072452 / 1180531 |
| append-prepend-count | append/prepend consumer shapes | Compiled | 1656.0 | 18400.4 | 1661.8 | 19235.0 | 11.57x | 0.000 | 408.000 | 75 / 74 | 45157 / 3705 |
| shape-old-emission | append/prepend consumer shapes | Hand-written | 2559.8 | 2555.3 | 2564.9 | 2558.1 | 1.00x | 0.000 | 0.000 | 75 / 75 | 29118 / 29339 |
| shape-state-machine | append/prepend consumer shapes | Hand-written | 7847.1 | 7830.0 | 7863.5 | 7844.9 | 1.00x | 32.000 | 32.000 | 75 / 75 | 9537 / 9534 |
| shape-inline-duplicate | append/prepend consumer shapes | Hand-written | 1652.2 | 1658.2 | 1656.3 | 1661.6 | 1.00x | 0.000 | 0.000 | 75 / 75 | 45482 / 45104 |
| shape-local-function | append/prepend consumer shapes | Hand-written | 1652.4 | 1655.7 | 1658.6 | 1658.6 | 1.00x | 0.000 | 0.000 | 75 / 75 | 45162 / 45321 |
| append-prepend-captured | append/prepend consumer shapes | Compiled | 3827.3 | 18080.3 | 3832.3 | 18104.8 | 4.72x | 0.000 | 408.000 | 75 / 75 | 19577 / 4151 |
| append-sum | kept on the BCL | Compiled | 324.3 | 15607.2 | 325.0 | 15633.2 | 48.10x | 0.000 | 88.000 | 75 / 75 | 230891 / 4801 |
| union-sum | kept on the BCL | Compiled | 12120.3 | 32326.8 | 12226.2 | 33474.5 | 2.74x | 256.000 | 58696.000 | 75 / 75 | 6180 / 2238 |
| sequenceequal | kept on the BCL | Compiled | 5.0 | 82.2 | 5.0 | 82.8 | 16.62x | 0.000 | 120.000 | 75 / 75 | 14997368 / 909531 |
| tolookup-count | kept on the BCL | Compiled | 12013.0 | 14735.3 | 12090.2 | 14786.3 | 1.22x | 12992.000 | 13024.000 | 75 / 75 | 6257 / 5074 |
| chunk-count | kept on the BCL | Compiled | 3.7 | 1572.2 | 3.7 | 1609.2 | 430.72x | 0.000 | 6464.000 | 75 / 75 | 20023538 / 48009 |

## Change since the previous report

Previous report: commit fa46805aa231a2bb5c5beda819641868bc52fb85, run 48450262240 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 13.27x -> 12.46x | 4.64x -> 4.64x | 0.000 -> 0.000 |
| where-captured-count | 10.66x -> 10.81x | 7.03x -> 6.99x | 0.000 -> 0.000 |
| select-captured-sum | 22.70x -> 21.22x | 8.51x -> 8.51x | 0.000 -> 0.000 |
| where-select-toarray | 11.56x -> 10.23x | 6.06x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 6.89x -> 6.54x | 7.08x -> 7.08x | 4024.000 -> 4024.000 |
| orderby-first | 27.66x -> 27.18x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 6.29x -> 6.20x | 4.75x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.18x -> 6.39x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.79x -> 5.92x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 5.92x -> 5.80x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.39x -> 5.40x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.16x -> 6.30x | 4.11x -> 4.11x | 6144.000 -> 6144.000 |
| groupby-select-key | 6.73x -> 7.32x | 4.30x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 6.50x -> 6.96x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 0.93x -> 1.30x | 1.14x -> 1.14x | 22192.000 -> 22192.000 |
| sum-selector | 15.38x -> 14.14x | 5.11x -> 5.10x | 0.000 -> 0.000 |
| average-selector | 7.30x -> 7.61x | 3.36x -> 3.36x | 0.000 -> 0.000 |
| max-selector | 5.55x -> 5.03x | 2.62x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 8.80x -> 6.50x | 4.27x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 8.85x -> 8.79x | 4.75x -> 4.78x | 0.000 -> 0.000 |
| count-predicate | 19.05x -> 20.05x | 7.01x -> 6.99x | 0.000 -> 0.000 |
| aggregate-seed | 3.69x -> 3.68x | 1.57x -> 1.58x | 0.000 -> 0.000 |
| concat-count | 2.18x -> 2.34x | 3.07x -> 3.07x | 40.000 -> 40.000 |
| concat-longcount | 1.73x -> 1.78x | 1.63x -> 1.63x | 104.000 -> 104.000 |
| concat-last | 1.98x -> 1.87x | 2.47x -> 2.46x | 40.000 -> 40.000 |
| concat-elementat | 2.38x -> 2.50x | 3.10x -> 3.10x | 40.000 -> 40.000 |
| concat-toarray | 80.03x -> 66.45x | 47.73x -> 47.84x | 6064.000 -> 6064.000 |
| concat-four-toarray | 93.66x -> 70.46x | 52.79x -> 52.78x | 14080.000 -> 14080.000 |
| concat-three-tolist | 71.60x -> 52.03x | 51.26x -> 51.20x | 10104.000 -> 10104.000 |
| concat-lists-toarray | 96.27x -> 70.05x | 51.47x -> 51.57x | 6024.000 -> 6024.000 |
| concat-lists-any | 4.64x -> 6.01x | 6.68x -> 6.73x | 0.000 -> 0.000 |
| append-prepend-count | 12.72x -> 11.57x | 5.52x -> 5.52x | 0.000 -> 0.000 |
| shape-old-emission | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-state-machine | 1.00x -> 1.00x | 1.00x -> 1.00x | 32.000 -> 32.000 |
| shape-inline-duplicate | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-local-function | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| append-prepend-captured | 4.68x -> 4.72x | 3.53x -> 3.54x | 0.000 -> 0.000 |
| append-sum | 50.06x -> 48.10x | 15.97x -> 16.07x | 0.000 -> 0.000 |
| union-sum | 2.16x -> 2.74x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 19.88x -> 16.62x | 10.96x -> 11.02x | 0.000 -> 0.000 |
| tolookup-count | 1.15x -> 1.22x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 373.20x -> 430.72x | 479.91x -> 478.78x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 4 rows kept on the BCL or written by hand (identical code in both builds) differ by 1.00x to 1.00x; a compiled row inside that band is not distinguishable from the BCL by time.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 18033 | 83714 | 4.64x |
| where-captured-count | 1797 | 12564 | 6.99x |
| select-captured-sum | 10038 | 85388 | 8.51x |
| where-select-toarray | 15630 | 94599 | 6.05x |
| orderby-toarray | 77449 | 548102 | 7.08x |
| orderby-first | 19037 | 483444 | 25.40x |
| distinct-toarray | 48971 | 232244 | 4.74x |
| intersect-toarray | 48875 | 185816 | 3.80x |
| except-count | 47801 | 208359 | 4.36x |
| union-toarray | 72520 | 297943 | 4.11x |
| join-toarray | 115829 | 389174 | 3.36x |
| join-count | 90076 | 370352 | 4.11x |
| groupby-select-key | 50759 | 218191 | 4.30x |
| groupby-count | 48464 | 204254 | 4.21x |
| todictionary | 89525 | 101664 | 1.14x |
| sum-selector | 9029 | 46089 | 5.10x |
| average-selector | 14042 | 47135 | 3.36x |
| max-selector | 21062 | 55135 | 2.62x |
| any-predicate | 922 | 3922 | 4.25x |
| first-predicate | 740 | 3537 | 4.78x |
| count-predicate | 1795 | 12552 | 6.99x |
| aggregate-seed | 7026 | 11089 | 1.58x |
| concat-count | 134 | 412 | 3.07x |
| concat-longcount | 60295 | 98027 | 1.63x |
| concat-last | 147 | 361 | 2.46x |
| concat-elementat | 150 | 466 | 3.10x |
| concat-toarray | 2615 | 125097 | 47.84x |
| concat-four-toarray | 5466 | 288478 | 52.78x |
| concat-three-tolist | 4342 | 222294 | 51.20x |
| concat-lists-toarray | 2602 | 134193 | 51.57x |
| concat-lists-any | 84 | 565 | 6.73x |
| append-prepend-count | 21806 | 120351 | 5.52x |
| shape-old-emission | 32862 | 32861 | 1.00x |
| shape-state-machine | 68237 | 68241 | 1.00x |
| shape-inline-duplicate | 21800 | 21799 | 1.00x |
| shape-local-function | 21795 | 21801 | 1.00x |
| append-prepend-captured | 42229 | 149468 | 3.54x |
| append-sum | 6001 | 96413 | 16.07x |
| union-sum | 112934 | 290256 | 2.57x |
| sequenceequal | 60 | 658 | 11.02x |
| tolookup-count | 105975 | 147098 | 1.39x |
| chunk-count | 34 | 16226 | 478.78x |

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

Other direct call targets of the hot paths (the most executed ones of each row, to check that no allocation helper is missing from the rule above): `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow`, `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray`, `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_LinqLiteIntSet__Create`, `LinqLiteDemo_LinqLiteIntSet__Fits`, `LinqLiteDemo_LinqLiteIntSet__ForDistinct`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__ForKeys`, `LinqLiteDemo_LinqLiteIntSet__ForUnion`, `LinqLiteDemo_LinqLiteIntSet__Scan`, `LinqLiteDemo_LinqLiteIntSet__Span`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build`, `RhpAssignRefESI`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int32>__SwapI...`, `S_P_CoreLib_System_SpanHelpers__ClearWithoutReferences`, `System_Linq_System_Collections_Generic_SegmentedArrayBuilder_1<Int32>_...`
