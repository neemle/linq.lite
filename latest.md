# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 112889ab22612dd543212c3bcca3133e6fcd1854
- run: 48551305752 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-10 13:17:20
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: AMD EPYC 9V45 96-Core Processor, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 603.9 | 7303.9 | 616.1 | 7372.2 | 11.97x | 0.000 | 144.000 | 71 / 65 | 123555 / 8823 |
| where-captured-count | filter/project/aggregate | Compiled | 93.2 | 1262.5 | 94.8 | 1359.2 | 14.33x | 0.000 | 0.000 | 75 / 75 | 792362 / 50676 |
| select-captured-sum | filter/project/aggregate | Compiled | 375.3 | 6604.3 | 379.1 | 6828.2 | 18.01x | 0.000 | 88.000 | 75 / 75 | 199695 / 9130 |
| where-select-toarray | filter/project/aggregate | Compiled | 630.4 | 9278.1 | 655.0 | 9524.7 | 14.54x | 2024.000 | 2168.000 | 77 / 74 | 122269 / 7779 |
| orderby-toarray | sort | Compiled | 3171.9 | 24431.3 | 3199.4 | 24732.2 | 7.73x | 4024.000 | 16288.000 | 75 / 73 | 23273 / 2793 |
| orderby-first | sort | Compiled | 683.4 | 19856.3 | 690.5 | 20355.9 | 29.48x | 0.000 | 12264.000 | 75 / 72 | 108748 / 3498 |
| distinct-toarray | set operators | Compiled | 2108.9 | 14303.5 | 2200.4 | 14533.1 | 6.60x | 4216.000 | 62680.000 | 75 / 71 | 34741 / 4859 |
| intersect-toarray | set operators | Compiled | 1991.9 | 12871.2 | 2016.4 | 13020.6 | 6.46x | 2216.000 | 10640.000 | 74 / 71 | 37954 / 5586 |
| except-count | set operators | Compiled | 2007.0 | 11222.4 | 2028.6 | 11378.6 | 5.61x | 192.000 | 26320.000 | 73 / 76 | 37856 / 6688 |
| union-toarray | set operators | Compiled | 3105.2 | 18275.4 | 3131.5 | 18475.5 | 5.90x | 4216.000 | 62720.000 | 73 / 74 | 23231 / 3994 |
| join-toarray | join | Compiled | 4387.8 | 27687.2 | 4433.3 | 28388.9 | 6.40x | 10168.000 | 56536.000 | 74 / 75 | 16642 / 2658 |
| join-count | join | Compiled | 3087.3 | 23171.9 | 3106.4 | 23720.0 | 7.64x | 6144.000 | 52512.000 | 73 / 75 | 23370 / 3234 |
| groupby-select-key | group-by | Compiled | 2009.5 | 17239.7 | 2016.1 | 17360.3 | 8.61x | 496.000 | 32176.000 | 75 / 74 | 37171 / 4280 |
| groupby-count | group-by | Compiled | 1933.7 | 15861.5 | 1952.1 | 16061.0 | 8.23x | 80.000 | 31704.000 | 74 / 74 | 38044 / 4734 |
| todictionary | ToDictionary | Compiled | 3265.7 | 4441.1 | 3314.9 | 4507.8 | 1.36x | 22192.000 | 22192.000 | 76 / 75 | 22996 / 16780 |
| sum-selector | numeric terminals | Compiled | 260.4 | 4060.0 | 264.4 | 4088.0 | 15.46x | 0.000 | 32.000 | 75 / 74 | 283836 / 18331 |
| average-selector | numeric terminals | Compiled | 376.2 | 4533.0 | 390.6 | 4569.0 | 11.70x | 0.000 | 32.000 | 73 / 75 | 186286 / 16355 |
| max-selector | numeric terminals | Compiled | 896.6 | 4408.7 | 903.7 | 4420.0 | 4.89x | 0.000 | 32.000 | 75 / 74 | 84914 / 16848 |
| any-predicate | search terminals | Compiled | 24.4 | 543.0 | 25.2 | 552.6 | 21.95x | 0.000 | 0.000 | 71 / 75 | 2736367 / 136789 |
| first-predicate | search terminals | Compiled | 20.4 | 308.7 | 20.9 | 312.5 | 14.99x | 0.000 | 0.000 | 74 / 74 | 3646240 / 238167 |
| count-predicate | search terminals | Compiled | 108.3 | 1400.8 | 109.0 | 1442.8 | 13.23x | 0.000 | 0.000 | 74 / 73 | 703203 / 50578 |
| aggregate-seed | search terminals | Compiled | 269.1 | 1195.9 | 273.8 | 1201.3 | 4.39x | 0.000 | 0.000 | 71 / 75 | 261026 / 63298 |
| concat-count | concat | Compiled | 9.5 | 20.7 | 9.7 | 21.2 | 2.20x | 40.000 | 56.000 | 69 / 76 | 7195465 / 3583846 |
| concat-longcount | concat | Compiled | 3982.3 | 8600.2 | 4693.1 | 8756.4 | 1.87x | 104.000 | 120.000 | 74 / 75 | 16040 / 8557 |
| concat-last | concat | Compiled | 9.3 | 20.0 | 9.5 | 20.3 | 2.14x | 40.000 | 56.000 | 74 / 75 | 7769454 / 3668076 |
| concat-elementat | concat | Compiled | 9.7 | 24.2 | 9.9 | 24.8 | 2.51x | 40.000 | 56.000 | 73 / 77 | 7422565 / 3065557 |
| concat-toarray | concat | Compiled | 175.9 | 14362.5 | 178.2 | 14579.1 | 81.82x | 6064.000 | 6144.000 | 76 / 76 | 430795 / 5032 |
| concat-four-toarray | concat | Compiled | 361.0 | 36853.4 | 378.2 | 37440.1 | 98.99x | 14080.000 | 14336.000 | 74 / 73 | 206404 / 1933 |
| concat-three-tolist | concat | Compiled | 281.7 | 17477.2 | 283.7 | 18417.0 | 64.92x | 10104.000 | 33264.000 | 75 / 74 | 264404 / 3963 |
| concat-lists-toarray | concat | Compiled | 173.0 | 15367.8 | 175.3 | 15695.8 | 89.54x | 6024.000 | 6160.000 | 76 / 76 | 437227 / 4757 |
| concat-lists-any | concat | Compiled | 7.1 | 34.4 | 7.2 | 35.0 | 4.83x | 0.000 | 96.000 | 81 / 66 | 11043764 / 1885367 |
| concat-run-30-toarray | concat | Compiled | 459.3 | 4183.6 | 460.0 | 4288.9 | 9.32x | 1288.000 | 3920.000 | 72 / 75 | 163833 / 17553 |
| concat-run-bound-toarray | concat | Compiled | 2889.2 | 46416.4 | 2922.5 | 46754.0 | 16.00x | 8088.000 | 25680.000 | 75 / 74 | 24476 / 1608 |
| append-prepend-count | append/prepend consumer shapes | Compiled | 945.1 | 11623.2 | 952.1 | 11802.6 | 12.40x | 0.000 | 408.000 | 76 / 70 | 79243 / 5983 |
| shape-old-emission | append/prepend consumer shapes | Hand-written | 1217.3 | 1212.9 | 1230.8 | 1219.7 | 0.99x | 0.000 | 0.000 | 75 / 74 | 60333 / 62968 |
| shape-state-machine | append/prepend consumer shapes | Hand-written | 4915.6 | 4879.0 | 4979.1 | 4934.1 | 0.99x | 32.000 | 32.000 | 75 / 74 | 14990 / 15020 |
| shape-inline-duplicate | append/prepend consumer shapes | Hand-written | 966.6 | 1002.8 | 979.3 | 1015.9 | 1.04x | 0.000 | 0.000 | 75 / 73 | 74866 / 74466 |
| shape-local-function | append/prepend consumer shapes | Hand-written | 985.2 | 999.9 | 991.1 | 1006.9 | 1.02x | 0.000 | 0.000 | 75 / 75 | 75773 / 73284 |
| append-prepend-captured | append/prepend consumer shapes | Compiled | 2953.3 | 10020.7 | 2967.1 | 10066.4 | 3.39x | 0.000 | 408.000 | 74 / 72 | 25263 / 6973 |
| append-sum | kept on the BCL | Compiled | 248.9 | 7501.5 | 251.4 | 7538.4 | 29.98x | 0.000 | 88.000 | 75 / 74 | 299960 / 9322 |
| union-sum | kept on the BCL | Compiled | 6752.3 | 17636.1 | 7024.8 | 18022.9 | 2.57x | 256.000 | 58696.000 | 75 / 73 | 10119 / 3800 |
| sequenceequal | kept on the BCL | Compiled | 2.9 | 44.0 | 2.9 | 44.3 | 15.09x | 0.000 | 120.000 | 84 / 73 | 28745566 / 1510394 |
| tolookup-count | kept on the BCL | Compiled | 5019.1 | 9319.3 | 5093.2 | 9406.9 | 1.85x | 12992.000 | 13024.000 | 76 / 75 | 14871 / 7870 |
| chunk-count | kept on the BCL | Compiled | 2.1 | 768.5 | 2.2 | 775.2 | 357.58x | 0.000 | 6464.000 | 68 / 76 | 31158315 / 97481 |

## Change since the previous report

Previous report: commit 5994bf3082534aa67febd0ffaee0d480670e046e, run 48500332066 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 12.96x -> 11.97x | 4.64x -> 4.65x | 0.000 -> 0.000 |
| where-captured-count | 19.92x -> 14.33x | 6.97x -> 6.97x | 0.000 -> 0.000 |
| select-captured-sum | 23.52x -> 18.01x | 8.51x -> 8.48x | 0.000 -> 0.000 |
| where-select-toarray | 11.05x -> 14.54x | 6.07x -> 6.04x | 2024.000 -> 2024.000 |
| orderby-toarray | 6.96x -> 7.73x | 7.08x -> 7.08x | 4024.000 -> 4024.000 |
| orderby-first | 26.79x -> 29.48x | 25.40x -> 25.39x | 0.000 -> 0.000 |
| distinct-toarray | 5.72x -> 6.60x | 4.75x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.26x -> 6.46x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.16x -> 5.61x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 5.52x -> 5.90x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.55x -> 6.40x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.69x -> 7.64x | 4.11x -> 4.11x | 6144.000 -> 6144.000 |
| groupby-select-key | 7.18x -> 8.61x | 4.29x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 6.51x -> 8.23x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.25x -> 1.36x | 1.14x -> 1.14x | 22192.000 -> 22192.000 |
| sum-selector | 14.13x -> 15.46x | 5.09x -> 5.11x | 0.000 -> 0.000 |
| average-selector | 7.31x -> 11.70x | 3.36x -> 3.35x | 0.000 -> 0.000 |
| max-selector | 4.99x -> 4.89x | 2.62x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 6.90x -> 21.95x | 4.13x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 8.75x -> 14.99x | 4.77x -> 4.76x | 0.000 -> 0.000 |
| count-predicate | 10.77x -> 13.23x | 6.86x -> 7.03x | 0.000 -> 0.000 |
| aggregate-seed | 3.64x -> 4.39x | 1.58x -> 1.57x | 0.000 -> 0.000 |
| concat-count | 2.31x -> 2.20x | 3.06x -> 3.06x | 40.000 -> 40.000 |
| concat-longcount | 1.46x -> 1.87x | 1.63x -> 1.63x | 104.000 -> 104.000 |
| concat-last | 1.89x -> 2.14x | 2.47x -> 2.46x | 40.000 -> 40.000 |
| concat-elementat | 2.76x -> 2.51x | 3.10x -> 3.09x | 40.000 -> 40.000 |
| concat-toarray | 86.58x -> 81.82x | 47.73x -> 47.82x | 6064.000 -> 6064.000 |
| concat-four-toarray | 95.25x -> 98.99x | 52.69x -> 52.74x | 14080.000 -> 14080.000 |
| concat-three-tolist | 66.90x -> 64.92x | 51.66x -> 50.86x | 10104.000 -> 10104.000 |
| concat-lists-toarray | 90.16x -> 89.54x | 52.06x -> 52.05x | 6024.000 -> 6024.000 |
| concat-lists-any | 5.86x -> 4.83x | 6.67x -> 6.61x | 0.000 -> 0.000 |
| concat-run-30-toarray | 9.54x -> 9.32x | 5.66x -> 5.70x | 1288.000 -> 1288.000 |
| concat-run-bound-toarray | 12.84x -> 16.00x | 10.43x -> 10.43x | 8088.000 -> 8088.000 |
| append-prepend-count | 10.99x -> 12.40x | 5.52x -> 5.52x | 0.000 -> 0.000 |
| shape-old-emission | 0.99x -> 0.99x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-state-machine | 0.96x -> 0.99x | 1.00x -> 1.00x | 32.000 -> 32.000 |
| shape-inline-duplicate | 1.00x -> 1.04x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-local-function | 1.00x -> 1.02x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| append-prepend-captured | 4.75x -> 3.39x | 3.54x -> 3.53x | 0.000 -> 0.000 |
| append-sum | 50.82x -> 29.98x | 15.97x -> 16.00x | 0.000 -> 0.000 |
| union-sum | 2.47x -> 2.57x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 16.76x -> 15.09x | 10.68x -> 11.15x | 0.000 -> 0.000 |
| tolookup-count | 1.22x -> 1.85x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 404.39x -> 357.58x | 483.18x -> 482.07x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 4 rows kept on the BCL or written by hand (identical code in both builds) differ by 0.99x to 1.04x; a compiled row inside that band is not distinguishable from the BCL by time.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 18026 | 83735 | 4.65x |
| where-captured-count | 1800 | 12550 | 6.97x |
| select-captured-sum | 10065 | 85385 | 8.48x |
| where-select-toarray | 15658 | 94564 | 6.04x |
| orderby-toarray | 77441 | 548109 | 7.08x |
| orderby-first | 19042 | 483442 | 25.39x |
| distinct-toarray | 48977 | 232272 | 4.74x |
| intersect-toarray | 48896 | 185824 | 3.80x |
| except-count | 47800 | 208353 | 4.36x |
| union-toarray | 72520 | 297903 | 4.11x |
| join-toarray | 115806 | 389150 | 3.36x |
| join-count | 90042 | 370347 | 4.11x |
| groupby-select-key | 50785 | 218187 | 4.30x |
| groupby-count | 48474 | 204259 | 4.21x |
| todictionary | 89520 | 101671 | 1.14x |
| sum-selector | 9038 | 46159 | 5.11x |
| average-selector | 14080 | 47171 | 3.35x |
| max-selector | 21097 | 55171 | 2.62x |
| any-predicate | 922 | 3921 | 4.25x |
| first-predicate | 742 | 3535 | 4.76x |
| count-predicate | 1793 | 12594 | 7.03x |
| aggregate-seed | 7057 | 11058 | 1.57x |
| concat-count | 135 | 412 | 3.06x |
| concat-longcount | 60296 | 98003 | 1.63x |
| concat-last | 147 | 361 | 2.46x |
| concat-elementat | 151 | 465 | 3.09x |
| concat-toarray | 2616 | 125086 | 47.82x |
| concat-four-toarray | 5471 | 288517 | 52.74x |
| concat-three-tolist | 4371 | 222293 | 50.86x |
| concat-lists-toarray | 2578 | 134180 | 52.05x |
| concat-lists-any | 84 | 554 | 6.61x |
| concat-run-30-toarray | 6837 | 38959 | 5.70x |
| concat-run-bound-toarray | 43352 | 452129 | 10.43x |
| append-prepend-count | 21814 | 120418 | 5.52x |
| shape-old-emission | 32894 | 32867 | 1.00x |
| shape-state-machine | 68247 | 68246 | 1.00x |
| shape-inline-duplicate | 21762 | 21805 | 1.00x |
| shape-local-function | 21772 | 21804 | 1.00x |
| append-prepend-captured | 42298 | 149470 | 3.53x |
| append-sum | 6025 | 96415 | 16.00x |
| union-sum | 112908 | 290223 | 2.57x |
| sequenceequal | 60 | 669 | 11.15x |
| tolookup-count | 105959 | 147026 | 1.39x |
| chunk-count | 34 | 16181 | 482.07x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 19967 instructions in 58 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 10918 instructions in 248 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query29 | 13410 |
| LinqLiteDemo_LinqLiteGenerated__Query30 | 1996 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query34 | 306 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 276 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 195 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 189 |
| LinqLiteDemo_LinqLiteGenerated__Query33 | 180 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 162 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 158 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query38 | 129 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 113 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 105 |
| LinqLiteDemo_LinqLiteGenerated__Query35 | 90 |
| LinqLiteDemo_LinqLiteGenerated__Query37 | 90 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query36 | 80 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query32 | 66 |
| LinqLiteDemo_LinqLiteGenerated__Query39 | 64 |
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
| LinqLiteDemo_LinqLiteGenerated__Query31 | 50 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.

## Machine code of the hot path (NativeAOT without the library against NativeAOT with it)

Hot code of each workload and build: measured for 9 of 44 workloads (the others are marked in the tables)

The hot method is located from the execution: callgrind profiles each workload per instruction address with a few and with more iterations, and the instructions that the extra iterations execute (the difference divided by the extra operations, so the start-up of the runtime cancels) are mapped onto the symbols of the build's debug file; the symbols that hold 95% of them (at most 8) are the hot set. The dynamic columns weigh each executed instruction by how often one operation executes it (from the profile and the disassembly of the stripped binary, objdump). The static columns count the instructions of the hot symbols themselves. Both are of this run; no number here is a limit or a pin.

- calls: `call` instructions (direct and indirect); indirect: calls through a register or memory (a delegate invocation, an interface or virtual dispatch); allocation: calls whose target is a NativeAOT allocation helper (`RhpNew*`, `RhpGcAlloc*`, by symbol name; the targets counted are listed under the table); branches: conditional jumps; vector: instructions on SIMD registers that are not scalar floating point (a mnemonic heuristic, `movd`/`movq`/`*ss`/`*sd` excluded).

| workload | build | hot symbols (largest first) | Ir/op | static instructions (hot set) | calls/op | indirect calls/op | allocation calls/op | branches/op | vector/op | static calls | static indirect | static vector |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query28` | 18027 | 37 | 0.0 | 0.0 | 0.0 | 2336 | 0.0 | 2.0 | 0.0 | 0.0 |
| where-select-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631e0 to 0x40e981e, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| where-captured-count | library | `LinqLiteDemo_LinqLiteGenerated__Query27` | 1797 | 60 | 0.0 | 0.0 | 0.0 | 254 | 758 | 2.0 | 0.0 | 11.0 |
| where-captured-count | plain | `System_Linq_System_Linq_Enumerable__Count_0<Int32>`, `LinqLiteDemoBaseline_Program___c__DisplayClass2_0___Workload...` | 12552 | 96 | 1000 | 1000 | 0.0 | 2004 | 0.0 | 11.0 | 7.0 | 0.0 |
| select-captured-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query26` | 10028 | 27 | 0.0 | 0.0 | 0.0 | 2002 | 0.0 | 2.0 | 0.0 | 0.0 |
| select-captured-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631e0 to 0x40e981e, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| where-select-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query25`, `S_P_CoreLib_System_SpanHelpers__Memmove`, `S_P_CoreLib_System_Buffers_SharedArrayPool_1<Int32>__Return` | 14921 | 375 | 11.0 | 0.0 | 0.0 | 3630 | 506 | 29.0 | 2.0 | 24.0 |
| where-select-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 30 %; executed addresses 0x1d361 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| orderby-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6e40 to 0x40de4ea, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| orderby-toarray | plain | `System_Linq_System_Linq_Enumerable_EnumerableSorter_2<Int32_...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...` | 533315 | 509 | 14057 | 13771 | 2.0 | 56581 | 20.0 | 36.0 | 11.0 | 8.0 |
| orderby-first | library | `LinqLiteDemo_LinqLiteGenerated__Query23` | 19033 | 54 | 0.0 | 0.0 | 0.0 | 3002 | 0.0 | 4.0 | 0.0 | 0.0 |
| orderby-first | plain | `System_Linq_System_Linq_Enumerable_EnumerableSorter_2<Int32_...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int...` | 479906 | 318 | 12037 | 11768 | 1.0 | 51563 | 0.0 | 16.0 | 6.0 | 0.0 |
| distinct-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query22`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 47313 | 140 | 8.0 | 0.0 | 0.0 | 11003 | 2.0 | 11.0 | 0.0 | 2.0 |
| distinct-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8180 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| intersect-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query21`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 48128 | 248 | 11.0 | 0.0 | 0.0 | 10507 | 2.0 | 22.0 | 0.0 | 2.0 |
| intersect-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x8180 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| except-count | library | `LinqLiteDemo_LinqLiteGenerated__Query20`, `LinqLiteDemo_LinqLiteIntSet__ForExcept`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 47744 | 212 | 6.0 | 0.0 | 0.0 | 12009 | 2.0 | 18.0 | 0.0 | 2.0 |
| except-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x8180 to 0x40e7973, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| union-toarray | library | `LinqLiteDemo_LinqLiteGenerated__Query19`, `LinqLiteDemo_LinqLiteIntSet__Scan` | 70849 | 171 | 8.0 | 0.0 | 0.0 | 15010 | 2.0 | 13.0 | 0.0 | 2.0 |
| union-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8180 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| join-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x8000 to 0x40db24a, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| join-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 57 %; executed addresses 0x8180 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| join-count | library | `LinqLiteDemo_LinqLiteGenerated__Query17`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build` | 88653 | 592 | 7.0 | 0.0 | 4.0 | 19012 | 0.0 | 25.0 | 0.0 | 0.0 |
| join-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8180 to 0x40e9da8, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| groupby-select-key | library | `LinqLiteDemo_LinqLiteGenerated__Query16` | 50446 | 162 | 5.0 | 0.0 | 0.0 | 8294 | 2.0 | 11.0 | 0.0 | 2.0 |
| groupby-select-key | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8180 to 0x40f083c, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| groupby-count | library | `LinqLiteDemo_LinqLiteGenerated__Query15` | 48422 | 105 | 1.0 | 0.0 | 0.0 | 8003 | 0.0 | 5.0 | 0.0 | 0.0 |
| groupby-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8180 to 0x40efae7, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| todictionary | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x8000 to 0x40dd35a, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| todictionary | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x8180 to 0x40e9c1d, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| sum-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query13` | 9030 | 27 | 0.0 | 0.0 | 0.0 | 2002 | 0.0 | 2.0 | 0.0 | 0.0 |
| sum-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x631e0 to 0x40e993d, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| average-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query12` | 14044 | 53 | 0.0 | 0.0 | 0.0 | 3002 | 2.0 | 5.0 | 0.0 | 2.0 |
| average-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x631e0 to 0x40e9eb1, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| max-selector | library | `LinqLiteDemo_LinqLiteGenerated__Query11` | 21057 | 57 | 0.0 | 0.0 | 0.0 | 3002 | 0.0 | 4.0 | 0.0 | 0.0 |
| max-selector | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x631e0 to 0x40e95df, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| any-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query10` | 918 | 54 | 0.0 | 0.0 | 0.0 | 164 | 406 | 2.0 | 0.0 | 6.0 |
| any-predicate | plain | `System_Linq_System_Linq_Enumerable__Any_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__2_55` | 3914 | 107 | 322 | 322 | 0.0 | 647 | 0.0 | 11.0 | 7.0 | 0.0 |
| first-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query9` | 745 | 62 | 0.0 | 0.0 | 0.0 | 135 | 311 | 4.0 | 0.0 | 6.0 |
| first-predicate | plain | `System_Linq_System_Linq_Enumerable__TryGetFirst_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__2_56` | 3532 | 118 | 248 | 248 | 0.0 | 499 | 0.0 | 11.0 | 7.0 | 0.0 |
| count-predicate | library | `LinqLiteDemo_LinqLiteGenerated__Query8` | 1790 | 60 | 0.0 | 0.0 | 0.0 | 254 | 758 | 2.0 | 0.0 | 11.0 |
| count-predicate | plain | `System_Linq_System_Linq_Enumerable__Count_0<Int32>`, `LinqLiteDemoBaseline_Program___c___Workloads_b__2_57` | 12552 | 96 | 1000 | 1000 | 0.0 | 2004 | 0.0 | 11.0 | 7.0 | 0.0 |
| aggregate-seed | library | `LinqLiteDemo_LinqLiteGenerated__Query7` | 7022 | 22 | 0.0 | 0.0 | 0.0 | 1002 | 0.0 | 1.0 | 0.0 | 0.0 |
| aggregate-seed | plain | `System_Linq_System_Linq_Enumerable__Aggregate_0<Int32__Int64...`, `LinqLiteDemoBaseline_Program___c___Workloads_b__2_58` | 11056 | 90 | 1000 | 1000 | 0.0 | 1004 | 0.0 | 10.0 | 7.0 | 0.0 |
| concat-count | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 47 %; executed addresses 0x63210 to 0x40d71c3, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| concat-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 9 %; executed addresses 0x631e0 to 0x40e75b0, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| concat-longcount | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63060 to 0x40dad0c, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| concat-longcount | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 23 %; executed addresses 0x631e0 to 0x40e7625, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| concat-last | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 48 %; executed addresses 0x63210 to 0x40dacd8, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| concat-last | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 32 %; executed addresses 0x631e0 to 0x40e7d9c, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| concat-elementat | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 48 %; executed addresses 0x63210 to 0x40dacd8, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| concat-elementat | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 14 %; executed addresses 0x631e0 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| concat-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 76 %; executed addresses 0x8000 to 0x40d71db, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| concat-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x8180 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| concat-four-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 87 %; executed addresses 0x8000 to 0x40d71db, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| concat-four-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x8180 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| concat-three-tolist | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 83 %; executed addresses 0x8000 to 0x40dc4e8, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| concat-three-tolist | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 27 %; executed addresses 0x8180 to 0x40e8342, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| concat-lists-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 75 %; executed addresses 0x8000 to 0x40dc532, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| concat-lists-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x8180 to 0x40f18c8, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| concat-lists-any | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 29 %; executed addresses 0x637a0 to 0x40dc303, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| concat-lists-any | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 43 %; executed addresses 0x631e0 to 0x40f18c8, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| concat-run-30-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 47 %; executed addresses 0x1d1e1 to 0x40fac61, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| concat-run-30-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 26 %; executed addresses 0x8180 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| concat-run-bound-toarray | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 46 %; executed addresses 0x8000 to 0x40fac61, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| concat-run-bound-toarray | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 89 %; executed addresses 0x8180 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| append-prepend-count | library | `LinqLiteDemo_LinqLiteGenerated__Query6` | 21806 | 113 | 0.0 | 0.0 | 0.0 | 2641 | 0.0 | 2.0 | 0.0 | 0.0 |
| append-prepend-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631e0 to 0x40e74d0, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| shape-old-emission | library | `LinqLiteDemo_Program__ShapeOldEmission` | 32860 | 81 | 0.0 | 0.0 | 0.0 | 5656 | 0.0 | 2.0 | 0.0 | 0.0 |
| shape-old-emission | plain | `LinqLiteDemoBaseline_Program__ShapeOldEmission` | 32860 | 81 | 0.0 | 0.0 | 0.0 | 5656 | 0.0 | 2.0 | 0.0 | 0.0 |
| shape-state-machine | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x63060 to 0x40dad0c, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| shape-state-machine | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x631e0 to 0x40cb6fc, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| shape-inline-duplicate | library | `LinqLiteDemo_Program__ShapeInlineDuplicate` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-inline-duplicate | plain | `LinqLiteDemoBaseline_Program__ShapeInlineDuplicate` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-local-function | library | `LinqLiteDemo_Program__ShapeLocalFunction` | 21800 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| shape-local-function | plain | `LinqLiteDemoBaseline_Program__ShapeLocalFunction` | 21796 | 108 | 0.0 | 0.0 | 0.0 | 2640 | 0.0 | 1.0 | 0.0 | 0.0 |
| append-prepend-captured | library | `LinqLiteDemo_LinqLiteGenerated__Query5` | 42266 | 195 | 0.0 | 0.0 | 0.0 | 3005 | 0.0 | 1.0 | 0.0 | 0.0 |
| append-prepend-captured | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631e0 to 0x40e9fe1, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| append-sum | library | `LinqLiteDemo_LinqLiteGenerated__Query4` | 6028 | 25 | 0.0 | 0.0 | 0.0 | 2003 | 0.0 | 2.0 | 0.0 | 0.0 |
| append-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631e0 to 0x40e981e, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| union-sum | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x63060 to 0x40dad0c, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| union-sum | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8180 to 0x40e981e, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| sequenceequal | library | `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_Program___c__DisplayClass2_0___Workloads_b__30`, `LinqLiteDemo_Program__Main` | 60.0 | 495 | 2.0 | 1.0 | 0.0 | 10.0 | 0.0 | 66.0 | 7.0 | 2.0 |
| sequenceequal | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x631e0 to 0x40e85a6, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| tolookup-count | library | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x8000 to 0x40f4ac0, code of the binary 0x4000 to 0xfca77) | | | | | | | | | | |
| tolookup-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 17 %; executed addresses 0x8180 to 0x40e94ec, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |
| chunk-count | library | `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_Program__Main`, `LinqLiteDemo_Program___c__DisplayClass2_0___Workloads_b__32` | 35.0 | 474 | 2.0 | 1.0 | 0.0 | 4.0 | 0.0 | 67.0 | 7.0 | 2.0 |
| chunk-count | plain | unavailable: no load address puts the executed instructions on instruction starts of the binary (best 65 %; executed addresses 0x8180 to 0x40efabd, code of the binary 0x4000 to 0xf18e7) | | | | | | | | | | |

### Verdict per workload (library against plain, same run)

`leaner`: fewer instructions per operation and no more calls, indirect calls or allocation calls; `same`: the same instructions per operation within 2% and no more of the three kinds of call; `not leaner`: the reasons are listed; `no verdict`: a side has no usable profile.

| workload | library status | verdict | reasons |
|---|---|---|---|
| where-select-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631e0 to 0x40e981e, code of the binary 0x4000 to 0xf18e7) |
| where-captured-count | Compiled | leaner |  |
| select-captured-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631e0 to 0x40e981e, code of the binary 0x4000 to 0xf18e7) |
| where-select-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 30 %; executed addresses 0x1d361 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) |
| orderby-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x6e40 to 0x40de4ea, code of the binary 0x4000 to 0xfca77) |
| orderby-first | Compiled | leaner |  |
| distinct-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8180 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) |
| intersect-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 24 %; executed addresses 0x8180 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) |
| except-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 20 %; executed addresses 0x8180 to 0x40e7973, code of the binary 0x4000 to 0xf18e7) |
| union-toarray | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 28 %; executed addresses 0x8180 to 0x40ef1f1, code of the binary 0x4000 to 0xf18e7) |
| join-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 2 %; executed addresses 0x8000 to 0x40db24a, code of the binary 0x4000 to 0xfca77) |
| join-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 56 %; executed addresses 0x8180 to 0x40e9da8, code of the binary 0x4000 to 0xf18e7) |
| groupby-select-key | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 31 %; executed addresses 0x8180 to 0x40f083c, code of the binary 0x4000 to 0xf18e7) |
| groupby-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 19 %; executed addresses 0x8180 to 0x40efae7, code of the binary 0x4000 to 0xf18e7) |
| todictionary | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 4 %; executed addresses 0x8000 to 0x40dd35a, code of the binary 0x4000 to 0xfca77) |
| sum-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 22 %; executed addresses 0x631e0 to 0x40e993d, code of the binary 0x4000 to 0xf18e7) |
| average-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 21 %; executed addresses 0x631e0 to 0x40e9eb1, code of the binary 0x4000 to 0xf18e7) |
| max-selector | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 18 %; executed addresses 0x631e0 to 0x40e95df, code of the binary 0x4000 to 0xf18e7) |
| any-predicate | Compiled | leaner |  |
| first-predicate | Compiled | leaner |  |
| count-predicate | Compiled | leaner |  |
| aggregate-seed | Compiled | leaner |  |
| concat-count | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 47 %; executed addresses 0x63210 to 0x40d71c3, code of the binary 0x4000 to 0xfca77) |
| concat-longcount | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x63060 to 0x40dad0c, code of the binary 0x4000 to 0xfca77) |
| concat-last | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 48 %; executed addresses 0x63210 to 0x40dacd8, code of the binary 0x4000 to 0xfca77) |
| concat-elementat | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 48 %; executed addresses 0x63210 to 0x40dacd8, code of the binary 0x4000 to 0xfca77) |
| concat-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 76 %; executed addresses 0x8000 to 0x40d71db, code of the binary 0x4000 to 0xfca77) |
| concat-four-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 87 %; executed addresses 0x8000 to 0x40d71db, code of the binary 0x4000 to 0xfca77) |
| concat-three-tolist | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 83 %; executed addresses 0x8000 to 0x40dc4e8, code of the binary 0x4000 to 0xfca77) |
| concat-lists-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 75 %; executed addresses 0x8000 to 0x40dc532, code of the binary 0x4000 to 0xfca77) |
| concat-lists-any | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 29 %; executed addresses 0x637a0 to 0x40dc303, code of the binary 0x4000 to 0xfca77) |
| concat-run-30-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 47 %; executed addresses 0x1d1e1 to 0x40fac61, code of the binary 0x4000 to 0xfca77) |
| concat-run-bound-toarray | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 46 %; executed addresses 0x8000 to 0x40fac61, code of the binary 0x4000 to 0xfca77) |
| append-prepend-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631e0 to 0x40e74d0, code of the binary 0x4000 to 0xf18e7) |
| shape-old-emission | Hand-written | same | it executes 32860 instructions per operation against 32860 |
| shape-state-machine | Hand-written | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x63060 to 0x40dad0c, code of the binary 0x4000 to 0xfca77) |
| shape-inline-duplicate | Hand-written | same | it executes 21796 instructions per operation against 21796 |
| shape-local-function | Hand-written | same | it executes 21800 instructions per operation against 21796 |
| append-prepend-captured | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631e0 to 0x40e9fe1, code of the binary 0x4000 to 0xf18e7) |
| append-sum | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 25 %; executed addresses 0x631e0 to 0x40e981e, code of the binary 0x4000 to 0xf18e7) |
| union-sum | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 15 %; executed addresses 0x63060 to 0x40dad0c, code of the binary 0x4000 to 0xfca77) |
| sequenceequal | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 74 %; executed addresses 0x631e0 to 0x40e85a6, code of the binary 0x4000 to 0xf18e7) |
| tolookup-count | Compiled | no verdict | library side: no load address puts the executed instructions on instruction starts of the binary (best 3 %; executed addresses 0x8000 to 0x40f4ac0, code of the binary 0x4000 to 0xfca77) |
| chunk-count | Compiled | no verdict | plain side: no load address puts the executed instructions on instruction starts of the binary (best 65 %; executed addresses 0x8180 to 0x40efabd, code of the binary 0x4000 to 0xf18e7) |

### Workloads where the library side is not leaner

- shape-old-emission (Hand-written): same; it executes 32860 instructions per operation against 32860
- shape-inline-duplicate (Hand-written): same; it executes 21796 instructions per operation against 21796
- shape-local-function (Hand-written): same; it executes 21800 instructions per operation against 21796

Without a verdict: where-select-sum, select-captured-sum, where-select-toarray, orderby-toarray, distinct-toarray, intersect-toarray, except-count, union-toarray, join-toarray, join-count, groupby-select-key, groupby-count, todictionary, sum-selector, average-selector, max-selector, concat-count, concat-longcount, concat-last, concat-elementat, concat-toarray, concat-four-toarray, concat-three-tolist, concat-lists-toarray, concat-lists-any, concat-run-30-toarray, concat-run-bound-toarray, append-prepend-count, shape-state-machine, append-prepend-captured, append-sum, union-sum, sequenceequal, tolookup-count, chunk-count (the reason is in the table).

Call targets counted as allocations: `RhpNewArrayFast`, `RhpNewFast`

Other direct call targets of the hot paths (the most executed ones of each row, to check that no allocation helper is missing from the rule above): `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow`, `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray`, `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_LinqLiteIntSet__Create`, `LinqLiteDemo_LinqLiteIntSet__Fits`, `LinqLiteDemo_LinqLiteIntSet__ForDistinct`, `LinqLiteDemo_LinqLiteIntSet__ForIntersect`, `LinqLiteDemo_LinqLiteIntSet__ForKeys`, `LinqLiteDemo_LinqLiteIntSet__ForUnion`, `LinqLiteDemo_LinqLiteIntSet__Scan`, `LinqLiteDemo_LinqLiteIntSet__Span`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build`, `RhpAssignRefESI`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int32>__SwapI...`, `S_P_CoreLib_System_SpanHelpers__ClearWithoutReferences`, `System_Linq_System_Collections_Generic_SegmentedArrayBuilder_1<Int32>_...`
