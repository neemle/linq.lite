# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: c37001d564e48710f0c9971e1cdaf5ae9bdf3715
- run: 48348839899 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-09 16:42:59
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: Intel(R) Xeon(R) 6973P-C, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 1030.7 | 7810.3 | 1045.5 | 7884.2 | 7.54x | 0.000 | 144.000 | 75 / 75 | 71667 / 9539 |
| where-captured-count | filter/project/aggregate | Compiled | 107.5 | 1330.2 | 108.0 | 1338.8 | 12.39x | 0.000 | 0.000 | 78 / 74 | 713348 / 55779 |
| select-captured-sum | filter/project/aggregate | Compiled | 596.4 | 8186.6 | 606.2 | 8275.1 | 13.65x | 0.000 | 88.000 | 75 / 69 | 123012 / 8178 |
| where-select-toarray | filter/project/aggregate | Compiled | 1203.7 | 10271.4 | 1276.5 | 10441.5 | 8.18x | 2024.000 | 2168.000 | 57 / 74 | 43981 / 7171 |
| orderby-toarray | sort | Compiled | 3793.6 | 25774.8 | 3840.1 | 25981.6 | 6.77x | 4024.000 | 16288.000 | 74 / 74 | 19275 / 2794 |
| orderby-first | sort | Compiled | 739.6 | 20287.0 | 746.5 | 20372.7 | 27.29x | 0.000 | 12264.000 | 75 / 73 | 102141 / 3505 |
| distinct-toarray | set operators | Compiled | 2785.2 | 21025.1 | 2814.6 | 21100.2 | 7.50x | 4216.000 | 62680.000 | 75 / 75 | 27264 / 3545 |
| intersect-toarray | set operators | Compiled | 2414.7 | 13495.2 | 2448.9 | 13543.8 | 5.53x | 2216.000 | 10640.000 | 75 / 75 | 30603 / 5410 |
| except-count | set operators | Compiled | 2253.1 | 13812.7 | 2286.6 | 14048.0 | 6.14x | 192.000 | 26320.000 | 74 / 66 | 32073 / 4667 |
| union-toarray | set operators | Compiled | 3746.8 | 25677.5 | 3768.7 | 25827.7 | 6.85x | 4216.000 | 62720.000 | 68 / 75 | 17389 / 2906 |
| join-toarray | join | Compiled | 5995.4 | 32949.5 | 6105.0 | 33637.3 | 5.51x | 10168.000 | 56536.000 | 74 / 74 | 12148 / 2193 |
| join-count | join | Compiled | 4675.0 | 27230.5 | 4734.9 | 27648.9 | 5.84x | 6144.000 | 52512.000 | 75 / 75 | 15882 / 2726 |
| groupby-select-key | group-by | Compiled | 2302.4 | 19231.6 | 2350.5 | 19452.7 | 8.28x | 496.000 | 32176.000 | 75 / 63 | 32309 / 3838 |
| groupby-count | group-by | Compiled | 2213.0 | 17273.7 | 2240.8 | 17485.5 | 7.80x | 80.000 | 31704.000 | 71 / 75 | 33732 / 4325 |
| todictionary | ToDictionary | Compiled | 5916.1 | 6812.3 | 5962.1 | 6872.2 | 1.15x | 22192.000 | 22192.000 | 74 / 73 | 12410 / 10724 |
| sum-selector | numeric terminals | Compiled | 433.1 | 4114.0 | 441.2 | 4138.1 | 9.38x | 0.000 | 32.000 | 75 / 74 | 169458 / 17805 |
| average-selector | numeric terminals | Compiled | 556.4 | 4149.4 | 559.8 | 4184.2 | 7.47x | 0.000 | 32.000 | 67 / 75 | 134340 / 17775 |
| max-selector | numeric terminals | Compiled | 994.2 | 4190.3 | 1020.4 | 4241.2 | 4.16x | 0.000 | 32.000 | 75 / 74 | 73614 / 17608 |
| any-predicate | search terminals | Compiled | 45.9 | 321.7 | 46.5 | 326.4 | 7.02x | 0.000 | 0.000 | 75 / 74 | 1601759 / 228077 |
| first-predicate | search terminals | Compiled | 42.1 | 249.3 | 42.9 | 251.4 | 5.86x | 0.000 | 0.000 | 75 / 74 | 1750131 / 298919 |
| count-predicate | search terminals | Compiled | 100.3 | 1363.0 | 102.3 | 1407.8 | 13.76x | 0.000 | 0.000 | 67 / 74 | 725124 / 51867 |
| aggregate-seed | search terminals | Compiled | 412.8 | 1195.8 | 419.3 | 1230.4 | 2.93x | 0.000 | 0.000 | 74 / 77 | 177640 / 62409 |
| concat-count | concat | Compiled | 11.5 | 25.7 | 11.6 | 26.1 | 2.25x | 40.000 | 56.000 | 74 / 63 | 6295056 / 2347228 |
| concat-longcount | concat | Compiled | 5150.3 | 9094.0 | 5204.3 | 9106.1 | 1.75x | 104.000 | 120.000 | 75 / 75 | 14318 / 8075 |
| concat-last | concat | Compiled | 11.6 | 24.0 | 11.7 | 24.8 | 2.13x | 40.000 | 56.000 | 72 / 77 | 6303356 / 3172939 |
| concat-elementat | concat | Compiled | 12.4 | 26.8 | 12.6 | 27.6 | 2.20x | 40.000 | 56.000 | 75 / 75 | 5951551 / 2703714 |
| concat-toarray | concat | Compiled | 745.3 | 18974.4 | 767.4 | 19257.1 | 25.09x | 6064.000 | 6144.000 | 60 / 75 | 75041 / 3911 |
| concat-four-toarray | concat | Compiled | 1529.0 | 45690.5 | 1555.6 | 45824.4 | 29.46x | 14080.000 | 14336.000 | 74 / 74 | 44837 / 1583 |
| concat-three-tolist | concat | Compiled | 1141.4 | 24992.6 | 1176.0 | 25036.7 | 21.29x | 10104.000 | 33264.000 | 72 / 75 | 59927 / 2953 |
| concat-lists-toarray | concat | Compiled | 727.7 | 20501.9 | 749.7 | 20629.0 | 27.52x | 6024.000 | 6160.000 | 61 / 75 | 96392 / 3650 |
| concat-lists-any | concat | Compiled | 6.3 | 46.4 | 6.4 | 47.3 | 7.36x | 0.000 | 96.000 | 74 / 70 | 11695677 / 1389588 |
| append-prepend-count | append/prepend consumer shapes | Compiled | 947.1 | 10707.2 | 951.8 | 10909.8 | 11.46x | 0.000 | 408.000 | 75 / 75 | 79290 / 6863 |
| shape-old-emission | append/prepend consumer shapes | Hand-written | 1389.2 | 1421.2 | 1413.2 | 1443.5 | 1.02x | 0.000 | 0.000 | 72 / 76 | 53644 / 52425 |
| shape-state-machine | append/prepend consumer shapes | Hand-written | 5229.1 | 5340.9 | 5333.7 | 5391.4 | 1.01x | 32.000 | 32.000 | 74 / 67 | 13797 / 12204 |
| shape-inline-duplicate | append/prepend consumer shapes | Hand-written | 944.3 | 959.9 | 949.8 | 969.7 | 1.02x | 0.000 | 0.000 | 76 / 74 | 76711 / 76250 |
| shape-local-function | append/prepend consumer shapes | Hand-written | 953.9 | 948.0 | 974.2 | 966.1 | 0.99x | 0.000 | 0.000 | 74 / 74 | 68078 / 76288 |
| append-prepend-captured | append/prepend consumer shapes | Compiled | 2889.8 | 10536.1 | 2929.8 | 10751.2 | 3.67x | 0.000 | 408.000 | 75 / 75 | 22135 / 6981 |
| append-sum | kept on the BCL | Compiled | 259.4 | 8740.0 | 263.8 | 8927.2 | 33.85x | 0.000 | 88.000 | 65 / 75 | 247879 / 8356 |
| union-sum | kept on the BCL | Compiled | 7229.5 | 25165.7 | 7300.8 | 25351.1 | 3.47x | 256.000 | 58696.000 | 65 / 74 | 8869 / 2893 |
| sequenceequal | kept on the BCL | Compiled | 2.8 | 58.3 | 2.8 | 65.1 | 22.85x | 0.000 | 120.000 | 73 / 73 | 26423919 / 1093761 |
| tolookup-count | kept on the BCL | Compiled | 6508.1 | 9267.9 | 6554.4 | 9333.2 | 1.42x | 12992.000 | 13024.000 | 75 / 66 | 11438 / 7098 |
| chunk-count | kept on the BCL | Compiled | 2.4 | 1337.4 | 2.4 | 1352.2 | 557.83x | 0.000 | 6464.000 | 75 / 72 | 31221092 / 54885 |

## Change since the previous report

Previous report: commit 6e03bffbeb5fef6dd7766dc8a1c963160572c0f3, run 48285681235 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 7.61x -> 7.54x | 4.64x -> 4.64x | 0.000 -> 0.000 |
| where-captured-count | 12.46x -> 12.39x | 6.99x -> 7.01x | 0.000 -> 0.000 |
| select-captured-sum | 13.67x -> 13.65x | 8.51x -> 8.54x | 0.000 -> 0.000 |
| where-select-toarray | 9.29x -> 8.18x | 6.06x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.15x -> 6.77x | 7.08x -> 7.08x | 4024.000 -> 4024.000 |
| orderby-first | 27.11x -> 27.29x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 7.02x -> 7.50x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 5.72x -> 5.53x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.68x -> 6.14x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.21x -> 6.85x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.54x -> 5.51x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 5.81x -> 5.84x | 4.11x -> 4.11x | 6144.000 -> 6144.000 |
| groupby-select-key | 7.92x -> 8.28x | 4.30x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 7.21x -> 7.80x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.15x -> 1.15x | 1.14x -> 1.14x | 22192.000 -> 22192.000 |
| sum-selector | 9.54x -> 9.38x | 5.11x -> 5.11x | 0.000 -> 0.000 |
| average-selector | 7.37x -> 7.47x | 3.36x -> 3.35x | 0.000 -> 0.000 |
| max-selector | 4.20x -> 4.16x | 2.62x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 7.01x -> 7.02x | 4.25x -> 4.13x | 0.000 -> 0.000 |
| first-predicate | 5.99x -> 5.86x | 4.74x -> 4.79x | 0.000 -> 0.000 |
| count-predicate | 13.33x -> 13.76x | 7.00x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 2.89x -> 2.93x | 1.57x -> 1.57x | 0.000 -> 0.000 |
| concat-count | 2.28x -> 2.25x | 3.07x -> 3.08x | 40.000 -> 40.000 |
| concat-longcount | 1.78x -> 1.75x | 1.63x -> 1.63x | 104.000 -> 104.000 |
| concat-last | 1.97x -> 2.13x | 2.47x -> 2.47x | 40.000 -> 40.000 |
| concat-elementat | 2.17x -> 2.20x | 3.10x -> 3.10x | 40.000 -> 40.000 |
| concat-toarray | 42.64x -> 25.09x | 47.74x -> 47.74x | 6064.000 -> 6064.000 |
| concat-four-toarray | 50.33x -> 29.46x | 52.79x -> 52.79x | 14080.000 -> 14080.000 |
| concat-three-tolist | 30.81x -> 21.29x | 51.26x -> 51.26x | 10104.000 -> 10104.000 |
| concat-lists-toarray | 45.11x -> 27.52x | 51.57x -> 51.57x | 6024.000 -> 6024.000 |
| concat-lists-any | 6.15x -> 7.36x | 6.67x -> 6.67x | 0.000 -> 0.000 |
| append-prepend-count | 11.27x -> 11.46x | 5.52x -> 5.53x | 0.000 -> 0.000 |
| shape-old-emission | 1.00x -> 1.02x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-state-machine | 0.99x -> 1.01x | 1.00x -> 1.00x | 32.000 -> 32.000 |
| shape-inline-duplicate | 0.99x -> 1.02x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-local-function | 1.00x -> 0.99x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| append-prepend-captured | 3.58x -> 3.67x | 3.54x -> 3.54x | 0.000 -> 0.000 |
| append-sum | 33.58x -> 33.85x | 15.98x -> 15.98x | 0.000 -> 0.000 |
| union-sum | 3.07x -> 3.47x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 18.00x -> 22.85x | 10.96x -> 10.96x | 0.000 -> 0.000 |
| tolookup-count | 1.43x -> 1.42x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 424.49x -> 557.83x | 479.34x -> 479.34x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 4 rows kept on the BCL or written by hand (identical code in both builds) differ by 0.99x to 1.02x; a compiled row inside that band is not distinguishable from the BCL by time.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 18033 | 83709 | 4.64x |
| where-captured-count | 1797 | 12595 | 7.01x |
| select-captured-sum | 9996 | 85388 | 8.54x |
| where-select-toarray | 15625 | 94604 | 6.05x |
| orderby-toarray | 77444 | 548102 | 7.08x |
| orderby-first | 19037 | 483444 | 25.40x |
| distinct-toarray | 48971 | 232244 | 4.74x |
| intersect-toarray | 48875 | 185816 | 3.80x |
| except-count | 47796 | 208393 | 4.36x |
| union-toarray | 72515 | 297948 | 4.11x |
| join-toarray | 115792 | 389174 | 3.36x |
| join-count | 90081 | 370356 | 4.11x |
| groupby-select-key | 50791 | 218191 | 4.30x |
| groupby-count | 48469 | 204254 | 4.21x |
| todictionary | 89525 | 101669 | 1.14x |
| sum-selector | 9029 | 46126 | 5.11x |
| average-selector | 14042 | 47099 | 3.35x |
| max-selector | 21057 | 55135 | 2.62x |
| any-predicate | 959 | 3958 | 4.13x |
| first-predicate | 746 | 3573 | 4.79x |
| count-predicate | 1795 | 12555 | 7.00x |
| aggregate-seed | 7026 | 11053 | 1.57x |
| concat-count | 134 | 412 | 3.08x |
| concat-longcount | 60295 | 98027 | 1.63x |
| concat-last | 146 | 361 | 2.47x |
| concat-elementat | 150 | 466 | 3.10x |
| concat-toarray | 2620 | 125092 | 47.74x |
| concat-four-toarray | 5466 | 288514 | 52.79x |
| concat-three-tolist | 4337 | 222331 | 51.26x |
| concat-lists-toarray | 2602 | 134193 | 51.57x |
| concat-lists-any | 84 | 560 | 6.67x |
| append-prepend-count | 21769 | 120387 | 5.53x |
| shape-old-emission | 32862 | 32861 | 1.00x |
| shape-state-machine | 68204 | 68241 | 1.00x |
| shape-inline-duplicate | 21800 | 21799 | 1.00x |
| shape-local-function | 21800 | 21801 | 1.00x |
| append-prepend-captured | 42266 | 149468 | 3.54x |
| append-sum | 6034 | 96413 | 15.98x |
| union-sum | 112928 | 290220 | 2.57x |
| sequenceequal | 60 | 658 | 10.96x |
| tolookup-count | 105975 | 147098 | 1.39x |
| chunk-count | 34 | 16222 | 479.34x |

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
