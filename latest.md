# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: fa46805aa231a2bb5c5beda819641868bc52fb85
- run: 48450262240 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-10 01:57:09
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
| where-select-sum | filter/project/aggregate | Compiled | 851.9 | 10980.3 | 853.6 | 11327.2 | 13.27x | 0.000 | 144.000 | 75 / 77 | 87873 / 6848 |
| where-captured-count | filter/project/aggregate | Compiled | 143.9 | 1536.3 | 144.2 | 1537.3 | 10.66x | 0.000 | 0.000 | 69 / 75 | 480887 / 48841 |
| select-captured-sum | filter/project/aggregate | Compiled | 572.9 | 11847.5 | 573.9 | 13027.5 | 22.70x | 0.000 | 88.000 | 76 / 75 | 132296 / 5681 |
| where-select-toarray | filter/project/aggregate | Compiled | 1070.4 | 12730.2 | 1114.6 | 12880.4 | 11.56x | 2024.000 | 2168.000 | 75 / 74 | 70223 / 5828 |
| orderby-toarray | sort | Compiled | 4855.6 | 33524.9 | 4878.1 | 33603.9 | 6.89x | 4024.000 | 16288.000 | 74 / 71 | 15140 / 2221 |
| orderby-first | sort | Compiled | 1006.0 | 27725.0 | 1007.7 | 27869.2 | 27.66x | 0.000 | 12264.000 | 73 / 73 | 72295 / 2691 |
| distinct-toarray | set operators | Compiled | 3161.6 | 19933.8 | 3226.4 | 20291.8 | 6.29x | 4216.000 | 62680.000 | 74 / 70 | 23134 / 3856 |
| intersect-toarray | set operators | Compiled | 2718.6 | 16553.7 | 2847.9 | 17605.1 | 6.18x | 2216.000 | 10640.000 | 74 / 75 | 27532 / 4172 |
| except-count | set operators | Compiled | 2907.3 | 16558.8 | 2914.3 | 16887.3 | 5.79x | 192.000 | 26320.000 | 75 / 74 | 25754 / 4330 |
| union-toarray | set operators | Compiled | 4646.6 | 27077.0 | 4675.2 | 27678.4 | 5.92x | 4216.000 | 62720.000 | 75 / 74 | 15994 / 2599 |
| join-toarray | join | Compiled | 6918.1 | 37518.2 | 7037.8 | 37909.0 | 5.39x | 10168.000 | 56536.000 | 75 / 75 | 10622 / 1940 |
| join-count | join | Compiled | 5182.9 | 31794.6 | 5196.7 | 32007.9 | 6.16x | 6144.000 | 52512.000 | 74 / 72 | 14202 / 2123 |
| groupby-select-key | group-by | Compiled | 3015.9 | 20156.5 | 3028.2 | 20368.3 | 6.73x | 496.000 | 32176.000 | 74 / 74 | 24416 / 3489 |
| groupby-count | group-by | Compiled | 2893.4 | 18657.8 | 2897.3 | 18832.5 | 6.50x | 80.000 | 31704.000 | 75 / 72 | 25897 / 3802 |
| todictionary | ToDictionary | Compiled | 7417.8 | 6855.9 | 7479.0 | 6966.7 | 0.93x | 22192.000 | 22192.000 | 75 / 75 | 9836 / 10768 |
| sum-selector | numeric terminals | Compiled | 444.4 | 6577.6 | 445.2 | 6847.6 | 15.38x | 0.000 | 32.000 | 73 / 69 | 168212 / 10149 |
| average-selector | numeric terminals | Compiled | 825.5 | 6023.8 | 826.4 | 6029.9 | 7.30x | 0.000 | 32.000 | 73 / 75 | 88345 / 12435 |
| max-selector | numeric terminals | Compiled | 1135.0 | 6309.5 | 1136.8 | 6313.7 | 5.55x | 0.000 | 32.000 | 74 / 75 | 65521 / 11862 |
| any-predicate | search terminals | Compiled | 47.6 | 447.1 | 50.9 | 447.6 | 8.80x | 0.000 | 0.000 | 76 / 75 | 1439766 / 167372 |
| first-predicate | search terminals | Compiled | 39.1 | 346.1 | 39.2 | 346.7 | 8.85x | 0.000 | 0.000 | 75 / 75 | 1910856 / 215939 |
| count-predicate | search terminals | Compiled | 80.5 | 1535.3 | 80.7 | 1536.2 | 19.05x | 0.000 | 0.000 | 78 / 75 | 972329 / 48864 |
| aggregate-seed | search terminals | Compiled | 444.6 | 1641.8 | 444.8 | 1643.3 | 3.69x | 0.000 | 0.000 | 74 / 75 | 165855 / 45637 |
| concat-count | concat | Compiled | 12.2 | 26.9 | 12.6 | 27.4 | 2.18x | 40.000 | 56.000 | 71 / 74 | 5681511 / 2789943 |
| concat-longcount | concat | Compiled | 8652.9 | 15631.7 | 9060.4 | 15641.3 | 1.73x | 104.000 | 120.000 | 78 / 75 | 8665 / 4791 |
| concat-last | concat | Compiled | 13.2 | 26.8 | 13.8 | 27.3 | 1.98x | 40.000 | 56.000 | 70 / 69 | 5337133 / 2729813 |
| concat-elementat | concat | Compiled | 13.2 | 31.3 | 13.3 | 31.8 | 2.38x | 40.000 | 56.000 | 66 / 74 | 4953590 / 2337969 |
| concat-toarray | concat | Compiled | 249.7 | 20803.6 | 260.5 | 20850.0 | 80.03x | 6064.000 | 6144.000 | 75 / 75 | 288535 / 3591 |
| concat-four-toarray | concat | Compiled | 534.6 | 48697.3 | 551.6 | 51659.4 | 93.66x | 14080.000 | 14336.000 | 75 / 71 | 137040 / 1375 |
| concat-three-tolist | concat | Compiled | 440.1 | 32070.6 | 455.5 | 32611.6 | 71.60x | 10104.000 | 33264.000 | 73 / 75 | 167219 / 2202 |
| concat-lists-toarray | concat | Compiled | 253.0 | 24879.7 | 259.2 | 24959.0 | 96.27x | 6024.000 | 6160.000 | 77 / 75 | 295688 / 2998 |
| concat-lists-any | concat | Compiled | 11.4 | 52.6 | 11.5 | 53.2 | 4.64x | 0.000 | 96.000 | 73 / 75 | 6700051 / 1426861 |
| append-prepend-count | append/prepend consumer shapes | Compiled | 1437.6 | 18288.5 | 1438.2 | 18298.1 | 12.72x | 0.000 | 408.000 | 75 / 75 | 52163 / 3966 |
| shape-old-emission | append/prepend consumer shapes | Hand-written | 1631.7 | 1633.5 | 1635.5 | 1638.6 | 1.00x | 0.000 | 0.000 | 75 / 75 | 45842 / 45833 |
| shape-state-machine | append/prepend consumer shapes | Hand-written | 7109.1 | 7656.4 | 7694.9 | 7686.5 | 1.00x | 32.000 | 32.000 | 75 / 75 | 9807 / 9798 |
| shape-inline-duplicate | append/prepend consumer shapes | Hand-written | 1441.4 | 1441.7 | 1442.5 | 1442.4 | 1.00x | 0.000 | 0.000 | 75 / 75 | 52375 / 52275 |
| shape-local-function | append/prepend consumer shapes | Hand-written | 1441.3 | 1441.3 | 1442.4 | 1442.6 | 1.00x | 0.000 | 0.000 | 75 / 75 | 52370 / 52353 |
| append-prepend-captured | append/prepend consumer shapes | Compiled | 3301.6 | 15175.9 | 3303.0 | 15460.6 | 4.68x | 0.000 | 408.000 | 75 / 72 | 22690 / 4683 |
| append-sum | kept on the BCL | Compiled | 284.4 | 14027.0 | 284.8 | 14255.1 | 50.06x | 0.000 | 88.000 | 75 / 76 | 263386 / 5164 |
| union-sum | kept on the BCL | Compiled | 11138.8 | 23584.9 | 11148.3 | 24086.7 | 2.16x | 256.000 | 58696.000 | 73 / 71 | 6701 / 2954 |
| sequenceequal | kept on the BCL | Compiled | 3.5 | 70.5 | 3.6 | 70.6 | 19.88x | 0.000 | 120.000 | 75 / 75 | 19652140 / 1041096 |
| tolookup-count | kept on the BCL | Compiled | 10412.0 | 11794.2 | 10485.3 | 12030.5 | 1.15x | 12992.000 | 13024.000 | 75 / 75 | 7199 / 5733 |
| chunk-count | kept on the BCL | Compiled | 3.0 | 1081.4 | 3.0 | 1120.3 | 373.20x | 0.000 | 6464.000 | 74 / 73 | 22870370 / 61876 |

## Change since the previous report

Previous report: commit 5a1b5d4b4e83f4242ac7a6aef84d5f7d38715a92, run 48440160771 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 13.61x -> 13.27x | 4.64x -> 4.64x | 0.000 -> 0.000 |
| where-captured-count | 10.67x -> 10.66x | 7.12x -> 7.03x | 0.000 -> 0.000 |
| select-captured-sum | 23.04x -> 22.70x | 8.55x -> 8.51x | 0.000 -> 0.000 |
| where-select-toarray | 12.52x -> 11.56x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.28x -> 6.89x | 7.08x -> 7.08x | 4024.000 -> 4024.000 |
| orderby-first | 27.52x -> 27.66x | 25.39x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 6.30x -> 6.29x | 4.74x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.21x -> 6.18x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.41x -> 5.79x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 5.94x -> 5.92x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.60x -> 5.39x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.57x -> 6.16x | 4.11x -> 4.11x | 6144.000 -> 6144.000 |
| groupby-select-key | 6.96x -> 6.73x | 4.30x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 6.41x -> 6.50x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 0.89x -> 0.93x | 1.14x -> 1.14x | 22192.000 -> 22192.000 |
| sum-selector | 16.00x -> 15.38x | 5.11x -> 5.11x | 0.000 -> 0.000 |
| average-selector | 7.30x -> 7.30x | 3.37x -> 3.36x | 0.000 -> 0.000 |
| max-selector | 5.56x -> 5.55x | 2.62x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 8.78x -> 8.80x | 4.25x -> 4.27x | 0.000 -> 0.000 |
| first-predicate | 8.85x -> 8.85x | 4.71x -> 4.75x | 0.000 -> 0.000 |
| count-predicate | 19.63x -> 19.05x | 7.01x -> 7.01x | 0.000 -> 0.000 |
| aggregate-seed | 3.69x -> 3.69x | 1.57x -> 1.57x | 0.000 -> 0.000 |
| concat-count | 2.15x -> 2.18x | 3.07x -> 3.07x | 40.000 -> 40.000 |
| concat-longcount | 1.73x -> 1.73x | 1.63x -> 1.63x | 104.000 -> 104.000 |
| concat-last | 1.90x -> 1.98x | 2.47x -> 2.47x | 40.000 -> 40.000 |
| concat-elementat | 2.20x -> 2.38x | 3.10x -> 3.10x | 40.000 -> 40.000 |
| concat-toarray | 79.30x -> 80.03x | 48.43x -> 47.73x | 6064.000 -> 6064.000 |
| concat-four-toarray | 99.87x -> 93.66x | 53.12x -> 52.79x | 14080.000 -> 14080.000 |
| concat-three-tolist | 76.79x -> 71.60x | 50.83x -> 51.26x | 10104.000 -> 10104.000 |
| concat-lists-toarray | 95.97x -> 96.27x | 51.53x -> 51.47x | 6024.000 -> 6024.000 |
| concat-lists-any | 5.60x -> 4.64x | 6.67x -> 6.68x | 0.000 -> 0.000 |
| append-prepend-count | 12.58x -> 12.72x | 5.51x -> 5.52x | 0.000 -> 0.000 |
| shape-old-emission | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-state-machine | 1.00x -> 1.00x | 1.00x -> 1.00x | 32.000 -> 32.000 |
| shape-inline-duplicate | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-local-function | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| append-prepend-captured | 4.84x -> 4.68x | 3.53x -> 3.53x | 0.000 -> 0.000 |
| append-sum | 47.14x -> 50.06x | 16.00x -> 15.97x | 0.000 -> 0.000 |
| union-sum | 2.19x -> 2.16x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 19.06x -> 19.88x | 10.89x -> 10.96x | 0.000 -> 0.000 |
| tolookup-count | 1.27x -> 1.15x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 355.09x -> 373.20x | 478.78x -> 479.91x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 4 rows kept on the BCL or written by hand (identical code in both builds) differ by 1.00x to 1.00x; a compiled row inside that band is not distinguishable from the BCL by time.

- todictionary: compiled, speed-up 0.93x, bytes 22192.000 against 22192.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 18033 | 83673 | 4.64x |
| where-captured-count | 1792 | 12595 | 7.03x |
| select-captured-sum | 10028 | 85384 | 8.51x |
| where-select-toarray | 15625 | 94609 | 6.06x |
| orderby-toarray | 77439 | 548134 | 7.08x |
| orderby-first | 19032 | 483412 | 25.40x |
| distinct-toarray | 48939 | 232239 | 4.75x |
| intersect-toarray | 48870 | 185816 | 3.80x |
| except-count | 47796 | 208359 | 4.36x |
| union-toarray | 72482 | 297953 | 4.11x |
| join-toarray | 115797 | 389210 | 3.36x |
| join-count | 90076 | 370356 | 4.11x |
| groupby-select-key | 50754 | 218191 | 4.30x |
| groupby-count | 48469 | 204292 | 4.21x |
| todictionary | 89525 | 101674 | 1.14x |
| sum-selector | 9029 | 46126 | 5.11x |
| average-selector | 14037 | 47135 | 3.36x |
| max-selector | 21057 | 55135 | 2.62x |
| any-predicate | 927 | 3958 | 4.27x |
| first-predicate | 743 | 3532 | 4.75x |
| count-predicate | 1795 | 12586 | 7.01x |
| aggregate-seed | 7026 | 11053 | 1.57x |
| concat-count | 134 | 411 | 3.07x |
| concat-longcount | 60258 | 98064 | 1.63x |
| concat-last | 146 | 361 | 2.47x |
| concat-elementat | 150 | 466 | 3.10x |
| concat-toarray | 2620 | 125061 | 47.73x |
| concat-four-toarray | 5466 | 288520 | 52.79x |
| concat-three-tolist | 4337 | 222326 | 51.26x |
| concat-lists-toarray | 2607 | 134188 | 51.47x |
| concat-lists-any | 84 | 560 | 6.68x |
| append-prepend-count | 21811 | 120392 | 5.52x |
| shape-old-emission | 32857 | 32866 | 1.00x |
| shape-state-machine | 68242 | 68241 | 1.00x |
| shape-inline-duplicate | 21800 | 21804 | 1.00x |
| shape-local-function | 21800 | 21801 | 1.00x |
| append-prepend-captured | 42296 | 149463 | 3.53x |
| append-sum | 6039 | 96445 | 15.97x |
| union-sum | 112934 | 290261 | 2.57x |
| sequenceequal | 60 | 658 | 10.96x |
| tolookup-count | 105975 | 147100 | 1.39x |
| chunk-count | 34 | 16216 | 479.91x |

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
