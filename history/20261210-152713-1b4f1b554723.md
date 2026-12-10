# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 1b4f1b554723cd37d644385e35dbea8cd1be832c
- run: 48575233496 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-10 15:27:11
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
| where-select-sum | filter/project/aggregate | Compiled | 853.2 | 11471.6 | 854.5 | 11524.9 | 13.49x | 0.000 | 144.000 | 75 / 74 | 87757 / 6408 |
| where-captured-count | filter/project/aggregate | Compiled | 78.3 | 1536.2 | 78.5 | 1537.6 | 19.60x | 0.000 | 0.000 | 76 / 75 | 970779 / 48857 |
| select-captured-sum | filter/project/aggregate | Compiled | 555.2 | 13188.1 | 556.4 | 13215.0 | 23.75x | 0.000 | 88.000 | 73 / 75 | 131378 / 5783 |
| where-select-toarray | filter/project/aggregate | Compiled | 1080.7 | 13710.5 | 1097.2 | 13778.0 | 12.56x | 2024.000 | 2168.000 | 74 / 75 | 67191 / 5502 |
| orderby-toarray | sort | Compiled | 4737.0 | 33518.7 | 4751.4 | 33913.7 | 7.14x | 4024.000 | 16288.000 | 75 / 73 | 15301 / 2158 |
| orderby-first | sort | Compiled | 1004.9 | 27459.9 | 1010.6 | 27607.7 | 27.32x | 0.000 | 12264.000 | 75 / 75 | 74610 / 2687 |
| distinct-toarray | set operators | Compiled | 3540.7 | 20349.1 | 3552.6 | 20905.9 | 5.88x | 4216.000 | 62680.000 | 75 / 75 | 20969 / 3438 |
| intersect-toarray | set operators | Compiled | 2827.4 | 16766.7 | 2853.7 | 16995.1 | 5.96x | 2216.000 | 10640.000 | 74 / 70 | 26492 / 4426 |
| except-count | set operators | Compiled | 3285.2 | 16550.1 | 3305.0 | 16699.1 | 5.05x | 192.000 | 26320.000 | 75 / 75 | 22855 / 4469 |
| union-toarray | set operators | Compiled | 5085.6 | 25688.0 | 5124.2 | 27368.0 | 5.34x | 4216.000 | 62720.000 | 75 / 74 | 14691 / 2716 |
| join-toarray | join | Compiled | 6974.6 | 37370.8 | 7063.7 | 37613.8 | 5.32x | 10168.000 | 56536.000 | 75 / 73 | 10836 / 1933 |
| join-count | join | Compiled | 5268.0 | 34064.4 | 5345.4 | 34437.1 | 6.44x | 6144.000 | 52512.000 | 74 / 71 | 14237 / 2139 |
| groupby-select-key | group-by | Compiled | 3017.5 | 20546.9 | 3025.1 | 20876.3 | 6.90x | 496.000 | 32176.000 | 75 / 74 | 24665 / 3547 |
| groupby-count | group-by | Compiled | 2899.5 | 18716.3 | 2903.8 | 19504.7 | 6.72x | 80.000 | 31704.000 | 75 / 71 | 25708 / 3789 |
| todictionary | ToDictionary | Compiled | 7627.2 | 6769.9 | 7761.0 | 7049.9 | 0.91x | 22192.000 | 22192.000 | 73 / 75 | 9449 / 10266 |
| sum-selector | numeric terminals | Compiled | 443.9 | 6845.8 | 444.2 | 7119.6 | 16.03x | 0.000 | 32.000 | 75 / 75 | 168411 / 10549 |
| average-selector | numeric terminals | Compiled | 557.1 | 6027.2 | 558.0 | 6033.2 | 10.81x | 0.000 | 32.000 | 72 / 75 | 129198 / 12448 |
| max-selector | numeric terminals | Compiled | 1151.9 | 6312.5 | 1157.6 | 6322.4 | 5.46x | 0.000 | 32.000 | 75 / 75 | 64940 / 11850 |
| any-predicate | search terminals | Compiled | 42.8 | 447.5 | 43.2 | 447.9 | 10.38x | 0.000 | 0.000 | 75 / 75 | 1766453 / 167268 |
| first-predicate | search terminals | Compiled | 39.2 | 347.2 | 39.3 | 347.8 | 8.86x | 0.000 | 0.000 | 75 / 75 | 1904267 / 215727 |
| count-predicate | search terminals | Compiled | 143.6 | 1535.9 | 143.8 | 1537.0 | 10.69x | 0.000 | 0.000 | 75 / 75 | 522407 / 48861 |
| aggregate-seed | search terminals | Compiled | 443.9 | 1641.7 | 444.1 | 1642.3 | 3.70x | 0.000 | 0.000 | 71 / 75 | 167502 / 45674 |
| concat-count | concat | Compiled | 13.7 | 30.5 | 13.9 | 31.3 | 2.26x | 40.000 | 56.000 | 74 / 76 | 5598436 / 2373589 |
| concat-longcount | concat | Compiled | 9470.1 | 15221.5 | 9475.4 | 15237.6 | 1.61x | 104.000 | 120.000 | 75 / 75 | 7919 / 4908 |
| concat-last | concat | Compiled | 16.1 | 29.5 | 16.4 | 29.9 | 1.83x | 40.000 | 56.000 | 76 / 74 | 4621503 / 2489567 |
| concat-elementat | concat | Compiled | 14.0 | 36.2 | 14.2 | 36.6 | 2.59x | 40.000 | 56.000 | 72 / 74 | 5118766 / 2063584 |
| concat-toarray | concat | Compiled | 245.9 | 20486.1 | 254.5 | 20901.3 | 82.12x | 6064.000 | 6144.000 | 61 / 75 | 256126 / 3679 |
| concat-four-toarray | concat | Compiled | 588.2 | 54578.0 | 690.5 | 54649.2 | 79.15x | 14080.000 | 14336.000 | 81 / 75 | 117214 / 1375 |
| concat-three-tolist | concat | Compiled | 441.6 | 34043.4 | 564.7 | 34196.2 | 60.56x | 10104.000 | 33264.000 | 64 / 74 | 114967 / 2167 |
| concat-lists-toarray | concat | Compiled | 309.6 | 23716.0 | 325.4 | 23798.8 | 73.14x | 6024.000 | 6160.000 | 81 / 72 | 301267 / 3058 |
| concat-lists-any | concat | Compiled | 12.0 | 51.6 | 12.3 | 53.2 | 4.34x | 0.000 | 96.000 | 77 / 74 | 6239691 / 1395308 |
| concat-lead-where-count | concat | Compiled | 559.5 | 7887.9 | 560.5 | 7895.6 | 14.09x | 0.000 | 144.000 | 75 / 75 | 133843 / 9500 |
| concat-lead-select-count | concat | Compiled | 2.5 | 7685.4 | 2.7 | 7735.5 | 2836.62x | 0.000 | 144.000 | 83 / 75 | 30542086 / 9696 |
| concat-lead-where-any | concat | Compiled | 2.8 | 85.6 | 3.0 | 86.5 | 28.82x | 0.000 | 144.000 | 82 / 74 | 27436824 / 856481 |
| concat-lead-where-first | concat | Compiled | 3.0 | 91.7 | 3.0 | 92.5 | 30.52x | 0.000 | 144.000 | 82 / 50 | 27008564 / 795919 |
| concat-lead-select-last | concat | Compiled | 4.2 | 40.6 | 4.3 | 41.0 | 9.55x | 0.000 | 112.000 | 80 / 74 | 18620771 / 1706918 |
| concat-lead-where-elementat | concat | Compiled | 559.0 | 8713.6 | 559.6 | 8716.5 | 15.58x | 0.000 | 144.000 | 72 / 75 | 128917 / 8604 |
| concat-lead-list-contains | concat | Compiled | 2162.5 | 24128.5 | 2165.6 | 24320.6 | 11.23x | 0.000 | 192.000 | 75 / 72 | 32796 / 3102 |
| concat-run-30-toarray | concat | Compiled | 633.5 | 4836.4 | 647.2 | 4923.0 | 7.61x | 1288.000 | 3920.000 | 73 / 73 | 112846 / 15323 |
| concat-run-bound-toarray | concat | Compiled | 4438.3 | 55088.0 | 4572.1 | 55199.3 | 12.07x | 8088.000 | 25680.000 | 68 / 73 | 15578 / 1327 |
| append-prepend-count | append/prepend consumer shapes | Compiled | 1437.7 | 17068.3 | 1438.2 | 17793.3 | 12.37x | 0.000 | 408.000 | 75 / 75 | 52212 / 4219 |
| shape-old-emission | append/prepend consumer shapes | Hand-written | 1628.1 | 1629.5 | 1633.8 | 1632.2 | 1.00x | 0.000 | 0.000 | 75 / 74 | 46008 / 45719 |
| shape-state-machine | append/prepend consumer shapes | Hand-written | 7186.4 | 6550.0 | 7404.8 | 6558.6 | 0.89x | 32.000 | 32.000 | 75 / 75 | 10141 / 11448 |
| shape-inline-duplicate | append/prepend consumer shapes | Hand-written | 1438.5 | 1438.5 | 1439.4 | 1439.2 | 1.00x | 0.000 | 0.000 | 75 / 75 | 52112 / 52160 |
| shape-local-function | append/prepend consumer shapes | Hand-written | 1438.3 | 1438.1 | 1439.3 | 1439.7 | 1.00x | 0.000 | 0.000 | 75 / 75 | 52022 / 52071 |
| append-prepend-captured | append/prepend consumer shapes | Compiled | 3301.1 | 16001.5 | 3303.9 | 16027.4 | 4.85x | 0.000 | 408.000 | 74 / 61 | 22692 / 4676 |
| append-sum | kept on the BCL | Compiled | 284.4 | 13153.5 | 284.9 | 13425.0 | 47.12x | 0.000 | 88.000 | 75 / 75 | 262832 / 5256 |
| union-sum | kept on the BCL | Compiled | 11377.3 | 24533.5 | 11954.8 | 25497.7 | 2.13x | 256.000 | 58696.000 | 76 / 69 | 6340 / 2709 |
| sequenceequal | kept on the BCL | Compiled | 3.3 | 71.8 | 3.3 | 73.4 | 22.16x | 0.000 | 120.000 | 79 / 72 | 23886918 / 1008478 |
| tolookup-count | kept on the BCL | Compiled | 10279.7 | 12677.1 | 10502.2 | 12870.6 | 1.23x | 12992.000 | 13024.000 | 75 / 69 | 7082 / 5828 |
| chunk-count | kept on the BCL | Compiled | 2.7 | 1188.4 | 3.0 | 1217.0 | 405.52x | 0.000 | 6464.000 | 83 / 73 | 27514578 / 61977 |

## Change since the previous report

Previous report: commit 112889ab22612dd543212c3bcca3133e6fcd1854, run 48551305752 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 11.97x -> 13.49x | 4.65x -> 4.63x | 0.000 -> 0.000 |
| where-captured-count | 14.33x -> 19.60x | 6.97x -> 6.97x | 0.000 -> 0.000 |
| select-captured-sum | 18.01x -> 23.75x | 8.48x -> 8.54x | 0.000 -> 0.000 |
| where-select-toarray | 14.54x -> 12.56x | 6.04x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.73x -> 7.14x | 7.08x -> 7.08x | 4024.000 -> 4024.000 |
| orderby-first | 29.48x -> 27.32x | 25.39x -> 25.44x | 0.000 -> 0.000 |
| distinct-toarray | 6.60x -> 5.88x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.46x -> 5.96x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.61x -> 5.05x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 5.90x -> 5.34x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 6.40x -> 5.32x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 7.64x -> 6.44x | 4.11x -> 4.11x | 6144.000 -> 6144.000 |
| groupby-select-key | 8.61x -> 6.90x | 4.30x -> 4.32x | 496.000 -> 496.000 |
| groupby-count | 8.23x -> 6.72x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.36x -> 0.91x | 1.14x -> 1.13x | 22192.000 -> 22192.000 |
| sum-selector | 15.46x -> 16.03x | 5.11x -> 5.10x | 0.000 -> 0.000 |
| average-selector | 11.70x -> 10.81x | 3.35x -> 3.36x | 0.000 -> 0.000 |
| max-selector | 4.89x -> 5.46x | 2.62x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 21.95x -> 10.38x | 4.25x -> 4.26x | 0.000 -> 0.000 |
| first-predicate | 14.99x -> 8.86x | 4.76x -> 4.75x | 0.000 -> 0.000 |
| count-predicate | 13.23x -> 10.69x | 7.03x -> 6.98x | 0.000 -> 0.000 |
| aggregate-seed | 4.39x -> 3.70x | 1.57x -> 1.57x | 0.000 -> 0.000 |
| concat-count | 2.20x -> 2.26x | 3.06x -> 3.06x | 40.000 -> 40.000 |
| concat-longcount | 1.87x -> 1.61x | 1.63x -> 1.63x | 104.000 -> 104.000 |
| concat-last | 2.14x -> 1.83x | 2.46x -> 2.47x | 40.000 -> 40.000 |
| concat-elementat | 2.51x -> 2.59x | 3.09x -> 3.10x | 40.000 -> 40.000 |
| concat-toarray | 81.82x -> 82.12x | 47.82x -> 47.97x | 6064.000 -> 6064.000 |
| concat-four-toarray | 98.99x -> 79.15x | 52.74x -> 53.01x | 14080.000 -> 14080.000 |
| concat-three-tolist | 64.92x -> 60.56x | 50.86x -> 51.26x | 10104.000 -> 10104.000 |
| concat-lists-toarray | 89.54x -> 73.14x | 52.05x -> 52.18x | 6024.000 -> 6024.000 |
| concat-lists-any | 4.83x -> 4.34x | 6.61x -> 6.65x | 0.000 -> 0.000 |
| concat-lead-where-count | new row | - -> 6.27x | - -> 0.000 |
| concat-lead-select-count | new row | - -> 1716.90x | - -> 0.000 |
| concat-lead-where-any | new row | - -> 19.74x | - -> 0.000 |
| concat-lead-where-first | new row | - -> 17.68x | - -> 0.000 |
| concat-lead-select-last | new row | - -> 12.52x | - -> 0.000 |
| concat-lead-where-elementat | new row | - -> 5.62x | - -> 0.000 |
| concat-lead-list-contains | new row | - -> 4.60x | - -> 0.000 |
| concat-run-30-toarray | 9.32x -> 7.61x | 5.70x -> 5.83x | 1288.000 -> 1288.000 |
| concat-run-bound-toarray | 16.00x -> 12.07x | 10.43x -> 10.43x | 8088.000 -> 8088.000 |
| append-prepend-count | 12.40x -> 12.37x | 5.52x -> 5.52x | 0.000 -> 0.000 |
| shape-old-emission | 0.99x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-state-machine | 0.99x -> 0.89x | 1.00x -> 1.00x | 32.000 -> 32.000 |
| shape-inline-duplicate | 1.04x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-local-function | 1.02x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| append-prepend-captured | 3.39x -> 4.85x | 3.53x -> 3.54x | 0.000 -> 0.000 |
| append-sum | 29.98x -> 47.12x | 16.00x -> 15.96x | 0.000 -> 0.000 |
| union-sum | 2.57x -> 2.13x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 15.09x -> 22.16x | 11.15x -> 10.97x | 0.000 -> 0.000 |
| tolookup-count | 1.85x -> 1.23x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 357.58x -> 405.52x | 482.07x -> 478.78x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 4 rows kept on the BCL or written by hand (identical code in both builds) differ by 0.89x to 1.00x; a compiled row inside that band is not distinguishable from the BCL by time.

- todictionary: compiled, speed-up 0.91x, bytes 22192.000 against 22192.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 18070 | 83726 | 4.63x |
| where-captured-count | 1801 | 12555 | 6.97x |
| select-captured-sum | 9996 | 85394 | 8.54x |
| where-select-toarray | 15594 | 94573 | 6.06x |
| orderby-toarray | 77440 | 548111 | 7.08x |
| orderby-first | 19004 | 483444 | 25.44x |
| distinct-toarray | 49027 | 232234 | 4.74x |
| intersect-toarray | 48872 | 185822 | 3.80x |
| except-count | 47771 | 208411 | 4.36x |
| union-toarray | 72568 | 297896 | 4.11x |
| join-toarray | 115798 | 389153 | 3.36x |
| join-count | 90067 | 370366 | 4.11x |
| groupby-select-key | 50572 | 218220 | 4.32x |
| groupby-count | 48470 | 204261 | 4.21x |
| todictionary | 89578 | 101528 | 1.13x |
| sum-selector | 9033 | 46103 | 5.10x |
| average-selector | 14039 | 47114 | 3.36x |
| max-selector | 21047 | 55113 | 2.62x |
| any-predicate | 921 | 3922 | 4.26x |
| first-predicate | 743 | 3529 | 4.75x |
| count-predicate | 1798 | 12551 | 6.98x |
| aggregate-seed | 7021 | 11057 | 1.57x |
| concat-count | 134 | 412 | 3.06x |
| concat-longcount | 60291 | 98067 | 1.63x |
| concat-last | 146 | 361 | 2.47x |
| concat-elementat | 150 | 466 | 3.10x |
| concat-toarray | 2607 | 125075 | 47.97x |
| concat-four-toarray | 5443 | 288510 | 53.01x |
| concat-three-tolist | 4337 | 222327 | 51.26x |
| concat-lists-toarray | 2572 | 134179 | 52.18x |
| concat-lists-any | 84 | 558 | 6.65x |
| concat-lead-where-count | 8037 | 50369 | 6.27x |
| concat-lead-select-count | 28 | 47882 | 1716.90x |
| concat-lead-where-any | 43 | 846 | 19.74x |
| concat-lead-where-first | 45 | 800 | 17.68x |
| concat-lead-select-last | 45 | 562 | 12.52x |
| concat-lead-where-elementat | 11559 | 64967 | 5.62x |
| concat-lead-list-contains | 29339 | 134859 | 4.60x |
| concat-run-30-toarray | 6688 | 38970 | 5.83x |
| concat-run-bound-toarray | 43352 | 452229 | 10.43x |
| append-prepend-count | 21805 | 120387 | 5.52x |
| shape-old-emission | 32862 | 32862 | 1.00x |
| shape-state-machine | 68244 | 68243 | 1.00x |
| shape-inline-duplicate | 21799 | 21800 | 1.00x |
| shape-local-function | 21799 | 21804 | 1.00x |
| append-prepend-captured | 42267 | 149479 | 3.54x |
| append-sum | 6040 | 96419 | 15.96x |
| union-sum | 113160 | 290270 | 2.57x |
| sequenceequal | 60 | 655 | 10.97x |
| tolookup-count | 105949 | 147083 | 1.39x |
| chunk-count | 34 | 16225 | 478.78x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 20363 instructions in 65 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 11059 instructions in 253 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query29 | 13410 |
| LinqLiteDemo_LinqLiteGenerated__Query30 | 1996 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query41 | 306 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 276 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 195 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 189 |
| LinqLiteDemo_LinqLiteGenerated__Query40 | 180 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 162 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 158 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query45 | 129 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 113 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 105 |
| LinqLiteDemo_LinqLiteGenerated__Query32 | 100 |
| LinqLiteDemo_LinqLiteGenerated__Query42 | 90 |
| LinqLiteDemo_LinqLiteGenerated__Query44 | 90 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query43 | 80 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query34 | 67 |
| LinqLiteDemo_LinqLiteGenerated__Query39 | 66 |
| LinqLiteDemo_LinqLiteGenerated__Query46 | 64 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query27 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 57 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query31 | 55 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query37 | 54 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_ICollection_System_Linq_IGrouping_K_V___CopyTo | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.

## Machine code of the hot path (NativeAOT without the library against NativeAOT with it)

Hot code of each workload and build: measured for 9 of 51 workloads (the others are marked in the tables)

The hot method is located from the execution: callgrind profiles each workload per instruction address with a few and with more iterations, and the instructions that the extra iterations execute (the difference divided by the extra operations, so the start-up of the runtime cancels) are mapped onto the symbols of the build's debug file; the symbols that hold 95% of them (at most 8) are the hot set. The dynamic columns weigh each executed instruction by how often one operation executes it (from the profile and the disassembly of the stripped binary, objdump). The static columns count the instructions of the hot symbols themselves. Both are of this run; no number here is a limit or a pin.

- calls: `call` instructions (direct and indirect); indirect: calls through a register or memory (a delegate invocation, an interface or virtual dispatch); allocation: calls whose target is a NativeAOT allocation helper (`RhpNew*`, `RhpGcAlloc*`, by symbol name; the targets counted are listed under the table); branches: conditional jumps; vector: instructions on SIMD registers that are not scalar floating point (a mnemonic heuristic, `movd`/`movq`/`*ss`/`*sd` excluded).

| workload | build | hot symbols (largest first) | Ir/op | static instructions (hot set) | calls/op | indirect calls/op | allocation calls/op | branches/op | vector/op | static calls | static indirect | static vector |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query28` | 18027 | 37 | 0.0 | 0.0 | 0.0 | 2336 | 0.0 | 2.0 | 0.0 | 0.0 |
| where-select-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63280 to 0x40ea61e, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| where-captured-count | library | `LinqLiteDemo_LinqLiteGenerated__Query27` | 1793 | 60 | 0.0 | 0.0 | 0.0 | 254 | 758 | 2.0 | 0.0 | 11.0 |
| where-captured-count | plain | `System_Linq_System_Linq_Enumerable__Count_0<Int32>`, `LinqLiteDemoBaseline_Program___c__DisplayClass2_0___Workload...` | 12552 | 96 | 1000 | 1000 | 0.0 | 2004 | 0.0 | 11.0 | 7.0 | 0.0 |
| select-captured-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query26` | 10028 | 27 | 0.0 | 0.0 | 0.0 | 2002 | 0.0 | 2.0 | 0.0 | 0.0 |
| select-captured-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63280 to 0x40ea61e, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| where-select-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query25`, `S_P_CoreLib_System_SpanHelpers__Memmove`, `S_P_CoreLib_System_Buffers_SharedArrayPool_1<Int32>__Return` | 14931 | 375 | 11.0 | 0.0 | 0.0 | 3632 | 512 | 29.0 | 2.0 | 24.0 |
| where-select-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 30 %; executed addresses 0x1d401 to 0x40f0051, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| orderby-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6e90 to 0x40dee2a, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| orderby-toarray | plain | `System_Linq_System_Linq_Enumerable_EnumerableSorter_2<Int32_...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...` | 533316 | 509 | 14057 | 13771 | 2.0 | 56581 | 20.0 | 36.0 | 11.0 | 8.0 |
| orderby-first | library | `LinqLiteDemo_LinqLiteGenerated__Query23` | 19033 | 54 | 0.0 | 0.0 | 0.0 | 3002 | 0.0 | 4.0 | 0.0 | 0.0 |
| orderby-first | plain | `System_Linq_System_Linq_Enumerable_EnumerableSorter_2<Int32_...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...` | 479906 | 318 | 12037 | 11768 | 1.0 | 51563 | 0.0 | 16.0 | 6.0 | 0.0 |
| distinct-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query22`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 47301 | 140 | 8.0 | 0.0 | 0.0 | 11003 | 2.0 | 11.0 | 0.0 | 2.0 |
| distinct-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8220 to 0x40f0051, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| intersect-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query21`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 48122 | 248 | 11.0 | 0.0 | 0.0 | 10507 | 2.0 | 22.0 | 0.0 | 2.0 |
| intersect-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x8220 to 0x40f0051, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| except-count | library | `LinqLiteDemo_LinqLiteGenerated__Query20`, `LinqLiteDemo_LinqLiteIntSet__ForExcept`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 47740 | 212 | 6.0 | 0.0 | 0.0 | 12009 | 2.0 | 18.0 | 0.0 | 2.0 |
| except-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x8220 to 0x40e8713, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| union-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query19`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 70846 | 171 | 8.0 | 0.0 | 0.0 | 15010 | 2.0 | 13.0 | 0.0 | 2.0 |
| union-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8220 to 0x40f0051, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| join-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x8050 to 0x40dbb4a, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| join-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 57 %; executed addresses 0x8220 to 0x40f0051, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| join-count | library | `LinqLiteDemo_LinqLiteGenerated__Query17`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build` | 88653 | 592 | 7.0 | 0.0 | 4.0 | 19012 | 0.0 | 25.0 | 0.0 | 0.0 |
| join-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8220 to 0x40eaba8, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| groupby-select-key | library | `LinqLiteDemo_LinqLiteGenerated__Query16` | 50441 | 162 | 5.0 | 0.0 | 0.0 | 8294 | 2.0 | 11.0 | 0.0 | 2.0 |
| groupby-select-key | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8220 to 0x40f18dc, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| groupby-count | library | `LinqLiteDemo_LinqLiteGenerated__Query15` | 48418 | 105 | 1.0 | 0.0 | 0.0 | 8003 | 0.0 | 5.0 | 0.0 | 0.0 |
| groupby-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8220 to 0x40f0947, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| todictionary | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x8050 to 0x40ddc9a, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| todictionary | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x8220 to 0x40eaa1d, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| sum-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query13` | 9026 | 27 | 0.0 | 0.0 | 0.0 | 2002 | 0.0 | 2.0 | 0.0 | 0.0 |
| sum-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x63280 to 0x40ea73d, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| average-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query12` | 14040 | 53 | 0.0 | 0.0 | 0.0 | 3002 | 2.0 | 5.0 | 0.0 | 2.0 |
| average-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x63280 to 0x40eacb1, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| max-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query11` | 21053 | 57 | 0.0 | 0.0 | 0.0 | 3002 | 0.0 | 4.0 | 0.0 | 0.0 |
| max-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x63280 to 0x40ea3df, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| any-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query10` | 918 | 54 | 0.0 | 0.0 | 0.0 | 164 | 406 | 2.0 | 0.0 | 6.0 |
| any-predicate | plain | `System_Linq_System_Linq_Enumerable__Any_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__2_55` | 3914 | 107 | 322 | 322 | 0.0 | 647 | 0.0 | 11.0 | 7.0 | 0.0 |
| first-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query9` | 741 | 62 | 0.0 | 0.0 | 0.0 | 135 | 311 | 4.0 | 0.0 | 6.0 |
| first-predicate | plain | `System_Linq_System_Linq_Enumerable__TryGetFirst_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__2_56` | 3532 | 118 | 248 | 248 | 0.0 | 499 | 0.0 | 11.0 | 7.0 | 0.0 |
| count-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query8` | 1790 | 60 | 0.0 | 0.0 | 0.0 | 254 | 758 | 2.0 | 0.0 | 11.0 |
| count-predicate | plain | `System_Linq_System_Linq_Enumerable__Count_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__2_57` | 12552 | 96 | 1000 | 1000 | 0.0 | 2004 | 0.0 | 11.0 | 7.0 | 0.0 |
| aggregate-seed | library | `LinqLiteDemo_LinqLiteGenerated__Query7` | 7026 | 22 | 0.0 | 0.0 | 0.0 | 1002 | 0.0 | 1.0 | 0.0 | 0.0 |
| aggregate-seed | plain | `System_Linq_System_Linq_Enumerable__Aggregate_0<Int32__Int64...`, `LinqLiteDemoBaseline_Program___c___Workloads_b__2_58` | 11056 | 90 | 1000 | 1000 | 0.0 | 1004 | 0.0 | 10.0 | 7.0 | 0.0 |
| concat-count | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 47 %; executed addresses 0x63260 to 0x40d7ac3, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| concat-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 9 %; executed addresses 0x63280 to 0x40e8350, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-longcount | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x630b0 to 0x40db60c, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| concat-longcount | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 23 %; executed addresses 0x63280 to 0x40e83c5, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-last | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 48 %; executed addresses 0x63260 to 0x40db5d8, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| concat-last | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 32 %; executed addresses 0x63280 to 0x40e8b3c, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-elementat | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 48 %; executed addresses 0x63260 to 0x40db5d8, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| concat-elementat | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 14 %; executed addresses 0x63280 to 0x40f0051, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 76 %; executed addresses 0x8050 to 0x40d7adb, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| concat-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x8220 to 0x40f0051, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-four-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 87 %; executed addresses 0x8050 to 0x40d7adb, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| concat-four-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x8220 to 0x40f0051, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-three-tolist | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 83 %; executed addresses 0x8050 to 0x40dcde8, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| concat-three-tolist | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 27 %; executed addresses 0x8220 to 0x40e90e2, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-lists-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 75 %; executed addresses 0x8050 to 0x40dce62, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| concat-lists-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x8220 to 0x40f2968, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-lists-any | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 29 %; executed addresses 0x637f0 to 0x40dcc03, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| concat-lists-any | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 43 %; executed addresses 0x63280 to 0x40f2968, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-lead-where-count | library | `LinqLiteDemo_LinqLiteGenerated__Query37` | 8033 | 54 | 0.0 | 0.0 | 0.0 | 2504 | 0.0 | 3.0 | 0.0 | 0.0 |
| concat-lead-where-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x63280 to 0x40e9346, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-lead-select-count | library | `LinqLiteDemo_LinqLiteGenerated__Query36`, `LinqLiteDemo_Program___c__DisplayClass1_0___ConcatWorkloads_...`, `LinqLiteDemo_Program__Main` | 29.0 | 470 | 2.0 | 1.0 | 0.0 | 5.0 | 0.0 | 66.0 | 7.0 | 2.0 |
| concat-lead-select-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x63280 to 0x40ea4ed, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-lead-where-any | library | `LinqLiteDemo_LinqLiteGenerated__Query35`, `LinqLiteDemo_Program___c__DisplayClass1_0___ConcatWorkloads_...`, `LinqLiteDemo_Program__Main` | 44.0 | 483 | 2.0 | 1.0 | 0.0 | 8.0 | 0.0 | 65.0 | 7.0 | 2.0 |
| concat-lead-where-any | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 63 %; executed addresses 0x63280 to 0x40e9346, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-lead-where-first | library | `LinqLiteDemo_LinqLiteGenerated__Query34`, `LinqLiteDemo_Program___c__DisplayClass1_0___ConcatWorkloads_...`, `LinqLiteDemo_Program__Main` | 46.0 | 504 | 2.0 | 1.0 | 0.0 | 8.0 | 0.0 | 68.0 | 7.0 | 2.0 |
| concat-lead-where-first | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 64 %; executed addresses 0x63280 to 0x40e9346, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-lead-select-last | library | `LinqLiteDemo_LinqLiteGenerated__Query33`, `S_P_CoreLib_System_Array_1<Int32>__get_Item`, `LinqLiteDemo_Program___c__DisplayClass1_0___ConcatWorkloads_...` | 46.0 | 502 | 2.0 | 1.0 | 0.0 | 5.0 | 0.0 | 70.0 | 7.0 | 2.0 |
| concat-lead-select-last | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x63280 to 0x40ea4ed, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-lead-where-elementat | library | `LinqLiteDemo_LinqLiteGenerated__Query32` | 11552 | 100 | 0.0 | 0.0 | 0.0 | 3505 | 0.0 | 11.0 | 0.0 | 0.0 |
| concat-lead-where-elementat | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x63280 to 0x40f0051, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-lead-list-contains | library | `S_P_CoreLib_System_Collections_Generic_List_1_Enumerator<Int...`, `LinqLiteDemo_LinqLiteGenerated__Query31` | 29368 | 84 | 1002 | 0.0 | 0.0 | 5504 | 2.0 | 7.0 | 0.0 | 2.0 |
| concat-lead-list-contains | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 33 %; executed addresses 0x63280 to 0x40f2968, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-run-30-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 45 %; executed addresses 0x631e0 to 0x40fb741, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| concat-run-30-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 26 %; executed addresses 0x12180 to 0x40f0051, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| concat-run-bound-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 46 %; executed addresses 0x8050 to 0x40fb741, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| concat-run-bound-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 89 %; executed addresses 0x8220 to 0x40f0051, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| append-prepend-count | library | `LinqLiteDemo_LinqLiteGenerated__Query6` | 21802 | 113 | 0.0 | 0.0 | 0.0 | 2641 | 0.0 | 2.0 | 0.0 | 0.0 |
| append-prepend-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63280 to 0x40e8270, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| shape-old-emission | library | `LinqLiteDemo_Program__ShapeOldEmission` | 32860 | 81 | 0.0 | 0.0 | 0.0 | 5656 | 0.0 | 2.0 | 0.0 | 0.0 |
| shape-old-emission | plain | `LinqLiteDemoBaseline_Program__ShapeOldEmission` | 32860 | 81 | 0.0 | 0.0 | 0.0 | 5656 | 0.0 | 2.0 | 0.0 | 0.0 |
| shape-state-machine | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x630b0 to 0x40db60c, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| shape-state-machine | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x63280 to 0x40cbedc, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| shape-inline-duplicate | library | `LinqLiteDemo_Program__ShapeInlineDuplicate` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-inline-duplicate | plain | `LinqLiteDemoBaseline_Program__ShapeInlineDuplicate` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-local-function | library | `LinqLiteDemo_Program__ShapeLocalFunction` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-local-function | plain | `LinqLiteDemoBaseline_Program__ShapeLocalFunction` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| append-prepend-captured | library | `LinqLiteDemo_LinqLiteGenerated__Query5` | 42266 | 195 | 0.0 | 0.0 | 0.0 | 3005 | 0.0 | 1.0 | 0.0 | 0.0 |
| append-prepend-captured | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63280 to 0x40eade1, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| append-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query4` | 6032 | 25 | 0.0 | 0.0 | 0.0 | 2003 | 0.0 | 2.0 | 0.0 | 0.0 |
| append-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63280 to 0x40ea61e, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| union-sum | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x630b0 to 0x40db60c, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| union-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8220 to 0x40ea61e, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| sequenceequal | library | `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_Program___c__DisplayClass2_0___Workloads_b__30`, `LinqLiteDemo_Program__Main` | 60.0 | 495 | 2.0 | 1.0 | 0.0 | 10.0 | 0.0 | 66.0 | 7.0 | 2.0 |
| sequenceequal | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x63280 to 0x40e9346, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| tolookup-count | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x8050 to 0x40f5540, code of the binary 0x4000 to 0xfd797) | | | | | | | | | | |
| tolookup-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 17 %; executed addresses 0x8220 to 0x40ea2ec, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |
| chunk-count | library | `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_Program__Main`, `LinqLiteDemo_Program___c__DisplayClass2_0___Workloads_b__32` | 35.0 | 474 | 2.0 | 1.0 | 0.0 | 4.0 | 0.0 | 67.0 | 7.0 | 2.0 |
| chunk-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 65 %; executed addresses 0x8220 to 0x40f091d, code of the binary 0x4000 to 0xf2987) | | | | | | | | | | |

### Verdict per workload (library against plain, same run)

`leaner`: fewer instructions per operation and no more calls, indirect calls or allocation calls; `same`: the same instructions per operation within 2% and no more of the three kinds of call; `not leaner`: the reasons are listed; `no verdict`: a side has no usable profile.

| workload | library status | verdict | reasons |
|---|---|---|---|
| where-select-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63280 to 0x40ea61e, code of the binary 0x4000 to 0xf2987) |
| where-captured-count | Compiled | leaner |  |
| select-captured-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63280 to 0x40ea61e, code of the binary 0x4000 to 0xf2987) |
| where-select-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 30 %; executed addresses 0x1d401 to 0x40f0051, code of the binary 0x4000 to 0xf2987) |
| orderby-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6e90 to 0x40dee2a, code of the binary 0x4000 to 0xfd797) |
| orderby-first | Compiled | leaner |  |
| distinct-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8220 to 0x40f0051, code of the binary 0x4000 to 0xf2987) |
| intersect-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x8220 to 0x40f0051, code of the binary 0x4000 to 0xf2987) |
| except-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x8220 to 0x40e8713, code of the binary 0x4000 to 0xf2987) |
| union-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8220 to 0x40f0051, code of the binary 0x4000 to 0xf2987) |
| join-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x8050 to 0x40dbb4a, code of the binary 0x4000 to 0xfd797) |
| join-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8220 to 0x40eaba8, code of the binary 0x4000 to 0xf2987) |
| groupby-select-key | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8220 to 0x40f18dc, code of the binary 0x4000 to 0xf2987) |
| groupby-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8220 to 0x40f0947, code of the binary 0x4000 to 0xf2987) |
| todictionary | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x8050 to 0x40ddc9a, code of the binary 0x4000 to 0xfd797) |
| sum-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x63280 to 0x40ea73d, code of the binary 0x4000 to 0xf2987) |
| average-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x63280 to 0x40eacb1, code of the binary 0x4000 to 0xf2987) |
| max-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x63280 to 0x40ea3df, code of the binary 0x4000 to 0xf2987) |
| any-predicate | Compiled | leaner |  |
| first-predicate | Compiled | leaner |  |
| count-predicate | Compiled | leaner |  |
| aggregate-seed | Compiled | leaner |  |
| concat-count | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 47 %; executed addresses 0x63260 to 0x40d7ac3, code of the binary 0x4000 to 0xfd797) |
| concat-longcount | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x630b0 to 0x40db60c, code of the binary 0x4000 to 0xfd797) |
| concat-last | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 48 %; executed addresses 0x63260 to 0x40db5d8, code of the binary 0x4000 to 0xfd797) |
| concat-elementat | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 48 %; executed addresses 0x63260 to 0x40db5d8, code of the binary 0x4000 to 0xfd797) |
| concat-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 76 %; executed addresses 0x8050 to 0x40d7adb, code of the binary 0x4000 to 0xfd797) |
| concat-four-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 87 %; executed addresses 0x8050 to 0x40d7adb, code of the binary 0x4000 to 0xfd797) |
| concat-three-tolist | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 83 %; executed addresses 0x8050 to 0x40dcde8, code of the binary 0x4000 to 0xfd797) |
| concat-lists-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 75 %; executed addresses 0x8050 to 0x40dce62, code of the binary 0x4000 to 0xfd797) |
| concat-lists-any | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 29 %; executed addresses 0x637f0 to 0x40dcc03, code of the binary 0x4000 to 0xfd797) |
| concat-lead-where-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x63280 to 0x40e9346, code of the binary 0x4000 to 0xf2987) |
| concat-lead-select-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x63280 to 0x40ea4ed, code of the binary 0x4000 to 0xf2987) |
| concat-lead-where-any | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 63 %; executed addresses 0x63280 to 0x40e9346, code of the binary 0x4000 to 0xf2987) |
| concat-lead-where-first | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 64 %; executed addresses 0x63280 to 0x40e9346, code of the binary 0x4000 to 0xf2987) |
| concat-lead-select-last | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x63280 to 0x40ea4ed, code of the binary 0x4000 to 0xf2987) |
| concat-lead-where-elementat | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x63280 to 0x40f0051, code of the binary 0x4000 to 0xf2987) |
| concat-lead-list-contains | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 33 %; executed addresses 0x63280 to 0x40f2968, code of the binary 0x4000 to 0xf2987) |
| concat-run-30-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 45 %; executed addresses 0x631e0 to 0x40fb741, code of the binary 0x4000 to 0xfd797) |
| concat-run-bound-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 46 %; executed addresses 0x8050 to 0x40fb741, code of the binary 0x4000 to 0xfd797) |
| append-prepend-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63280 to 0x40e8270, code of the binary 0x4000 to 0xf2987) |
| shape-old-emission | Hand-written | same | it executes 32860 instructions per operation against 32860 |
| shape-state-machine | Hand-written | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x630b0 to 0x40db60c, code of the binary 0x4000 to 0xfd797) |
| shape-inline-duplicate | Hand-written | same | it executes 21796 instructions per operation against 21796 |
| shape-local-function | Hand-written | same | it executes 21796 instructions per operation against 21796 |
| append-prepend-captured | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63280 to 0x40eade1, code of the binary 0x4000 to 0xf2987) |
| append-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63280 to 0x40ea61e, code of the binary 0x4000 to 0xf2987) |
| union-sum | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x630b0 to 0x40db60c, code of the binary 0x4000 to 0xfd797) |
| sequenceequal | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x63280 to 0x40e9346, code of the binary 0x4000 to 0xf2987) |
| tolookup-count | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x8050 to 0x40f5540, code of the binary 0x4000 to 0xfd797) |
| chunk-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 65 %; executed addresses 0x8220 to 0x40f091d, code of the binary 0x4000 to 0xf2987) |

### Workloads where the library side is not leaner

- shape-old-emission (Hand-written): same; it executes 32860 instructions per operation against 32860
- shape-inline-duplicate (Hand-written): same; it executes 21796 instructions per operation against 21796
- shape-local-function (Hand-written): same; it executes 21796 instructions per operation against 21796

Without a verdict: where-select-sum, select-captured-sum, where-select-toarray, orderby-toarray, distinct-toarray, intersect-toarray, except-count, union-toarray, join-toarray, join-count, groupby-select-key, groupby-count, todictionary, sum-selector, average-selector, max-selector, concat-count, concat-longcount, concat-last, concat-elementat, concat-toarray, concat-four-toarray, concat-three-tolist, concat-lists-toarray, concat-lists-any, concat-lead-where-count, concat-lead-select-count, concat-lead-where-any, concat-lead-where-first, concat-lead-select-last, concat-lead-where-elementat, concat-lead-list-contains, concat-run-30-toarray, concat-run-bound-toarray, append-prepend-count, shape-state-machine, append-prepend-captured, append-sum, union-sum, sequenceequal, tolookup-count, chunk-count (the reason is in the table).

Call targets counted as allocations: `RhpNewArrayFast`, `RhpNewFast`

Other direct call targets of the hot paths (the most executed ones of each row, to check that no allocation helper is missing from the rule above): `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow`, `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray`, `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_LinqLiteGenerated__Query33`, `LinqLiteDemo_LinqLiteGenerated__Query34`, `LinqLiteDemo_LinqLiteGenerated__Query35`, `LinqLiteDemo_LinqLiteGenerated__Query36`, `LinqLiteDemo_LinqLiteIntSet__Create`, `LinqLiteDemo_LinqLiteIntSet__Fits`, `LinqLiteDemo_LinqLiteIntSet__ForDistinct`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__ForKeys`, `LinqLiteDemo_LinqLiteIntSet__ForUnion`, `LinqLiteDemo_LinqLiteIntSet__Scan`, `LinqLiteDemo_LinqLiteIntSet__Span`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build`, `RhpAssignRefESI`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int32>__SwapI...`, `S_P_CoreLib_System_Collections_Generic_List_1<Int32>__Contains`, `S_P_CoreLib_System_Collections_Generic_List_1_Enumerator<Int32>__MoveN...`, `S_P_CoreLib_System_SpanHelpers__ClearWithoutReferences`, `System_Linq_System_Collections_Generic_SegmentedArrayBuilder_1<Int32>_...`
