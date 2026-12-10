# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 5994bf3082534aa67febd0ffaee0d480670e046e
- run: 48500332066 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-10 08:15:33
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
| where-select-sum | filter/project/aggregate | Compiled | 1013.7 | 13122.2 | 1015.1 | 13156.0 | 12.96x | 0.000 | 144.000 | 75 / 75 | 73832 / 5719 |
| where-captured-count | filter/project/aggregate | Compiled | 89.0 | 1774.1 | 89.2 | 1776.8 | 19.92x | 0.000 | 0.000 | 73 / 75 | 823223 / 42232 |
| select-captured-sum | filter/project/aggregate | Compiled | 651.7 | 15339.4 | 652.7 | 15354.4 | 23.52x | 0.000 | 88.000 | 74 / 75 | 112906 / 4879 |
| where-select-toarray | filter/project/aggregate | Compiled | 1430.5 | 15843.2 | 1438.4 | 15887.9 | 11.05x | 2024.000 | 2168.000 | 75 / 73 | 53374 / 4673 |
| orderby-toarray | sort | Compiled | 5701.3 | 39677.3 | 5739.0 | 39965.2 | 6.96x | 4024.000 | 16288.000 | 75 / 74 | 12203 / 1863 |
| orderby-first | sort | Compiled | 1175.3 | 31355.2 | 1176.7 | 31528.7 | 26.79x | 0.000 | 12264.000 | 38 / 75 | 63706 / 2378 |
| distinct-toarray | set operators | Compiled | 4346.3 | 25000.9 | 4412.1 | 25244.8 | 5.72x | 4216.000 | 62680.000 | 65 / 75 | 14324 / 2793 |
| intersect-toarray | set operators | Compiled | 3648.9 | 22781.0 | 3668.7 | 22972.4 | 6.26x | 2216.000 | 10640.000 | 75 / 75 | 20473 / 3252 |
| except-count | set operators | Compiled | 3957.4 | 19404.9 | 3963.3 | 20462.7 | 5.16x | 192.000 | 26320.000 | 75 / 74 | 18944 / 3610 |
| union-toarray | set operators | Compiled | 6130.1 | 33515.4 | 6194.8 | 34216.7 | 5.52x | 4216.000 | 62720.000 | 65 / 73 | 10540 / 2229 |
| join-toarray | join | Compiled | 8598.4 | 47813.2 | 8664.3 | 48110.1 | 5.55x | 10168.000 | 56536.000 | 74 / 69 | 8633 / 1443 |
| join-count | join | Compiled | 6300.4 | 41643.0 | 6327.8 | 42342.5 | 6.69x | 6144.000 | 52512.000 | 75 / 76 | 11898 / 1793 |
| groupby-select-key | group-by | Compiled | 3481.4 | 24736.3 | 3495.8 | 25106.6 | 7.18x | 496.000 | 32176.000 | 75 / 74 | 21499 / 2958 |
| groupby-count | group-by | Compiled | 3324.0 | 21142.8 | 3345.2 | 21777.7 | 6.51x | 80.000 | 31704.000 | 75 / 73 | 22428 / 3311 |
| todictionary | ToDictionary | Compiled | 6726.5 | 8423.0 | 6781.4 | 8479.9 | 1.25x | 22192.000 | 22192.000 | 75 / 75 | 10925 / 8872 |
| sum-selector | numeric terminals | Compiled | 507.1 | 6867.4 | 507.9 | 7173.8 | 14.13x | 0.000 | 32.000 | 75 / 78 | 148172 / 9995 |
| average-selector | numeric terminals | Compiled | 941.1 | 6867.9 | 941.7 | 6883.8 | 7.31x | 0.000 | 32.000 | 75 / 72 | 79675 / 10014 |
| max-selector | numeric terminals | Compiled | 1449.3 | 6930.8 | 1451.5 | 7243.3 | 4.99x | 0.000 | 32.000 | 75 / 75 | 51503 / 9888 |
| any-predicate | search terminals | Compiled | 73.9 | 509.6 | 74.0 | 510.4 | 6.90x | 0.000 | 0.000 | 73 / 75 | 987533 / 146895 |
| first-predicate | search terminals | Compiled | 45.2 | 395.1 | 45.2 | 395.6 | 8.75x | 0.000 | 0.000 | 75 / 75 | 1663582 / 189874 |
| count-predicate | search terminals | Compiled | 164.2 | 1769.5 | 164.4 | 1771.0 | 10.77x | 0.000 | 0.000 | 75 / 75 | 457568 / 42240 |
| aggregate-seed | search terminals | Compiled | 512.5 | 1871.8 | 513.9 | 1872.9 | 3.64x | 0.000 | 0.000 | 76 / 75 | 148276 / 40083 |
| concat-count | concat | Compiled | 14.8 | 34.0 | 14.9 | 34.4 | 2.31x | 40.000 | 56.000 | 77 / 75 | 5189582 / 2195302 |
| concat-longcount | concat | Compiled | 11257.6 | 16420.6 | 11272.7 | 16454.5 | 1.46x | 104.000 | 120.000 | 75 / 75 | 6644 / 4266 |
| concat-last | concat | Compiled | 15.3 | 29.5 | 15.8 | 29.8 | 1.89x | 40.000 | 56.000 | 71 / 72 | 4732738 / 2418124 |
| concat-elementat | concat | Compiled | 14.5 | 39.8 | 14.7 | 40.6 | 2.76x | 40.000 | 56.000 | 72 / 75 | 4523467 / 1940513 |
| concat-toarray | concat | Compiled | 323.1 | 28054.8 | 328.6 | 28451.1 | 86.58x | 6064.000 | 6144.000 | 68 / 71 | 205754 / 2512 |
| concat-four-toarray | concat | Compiled | 707.3 | 67927.8 | 715.7 | 68169.6 | 95.25x | 14080.000 | 14336.000 | 73 / 71 | 101681 / 1036 |
| concat-three-tolist | concat | Compiled | 567.4 | 37569.1 | 572.5 | 38304.7 | 66.90x | 10104.000 | 33264.000 | 75 / 75 | 130362 / 1943 |
| concat-lists-toarray | concat | Compiled | 320.3 | 29281.1 | 325.8 | 29368.9 | 90.16x | 6024.000 | 6160.000 | 73 / 69 | 225504 / 2341 |
| concat-lists-any | concat | Compiled | 10.6 | 61.7 | 10.6 | 62.1 | 5.86x | 0.000 | 96.000 | 77 / 73 | 7306369 / 1209221 |
| concat-run-30-toarray | concat | Compiled | 770.7 | 7358.4 | 776.1 | 7404.9 | 9.54x | 1288.000 | 3920.000 | 76 / 75 | 97464 / 10104 |
| concat-run-bound-toarray | concat | Compiled | 5361.2 | 71105.5 | 5565.1 | 71479.4 | 12.84x | 8088.000 | 25680.000 | 71 / 73 | 13411 / 1023 |
| append-prepend-count | append/prepend consumer shapes | Compiled | 1665.8 | 18034.3 | 1668.1 | 18336.2 | 10.99x | 0.000 | 408.000 | 75 / 75 | 44908 / 4068 |
| shape-old-emission | append/prepend consumer shapes | Hand-written | 2267.6 | 2255.6 | 2278.0 | 2262.3 | 0.99x | 0.000 | 0.000 | 75 / 75 | 32792 / 33157 |
| shape-state-machine | append/prepend consumer shapes | Hand-written | 7840.9 | 7523.4 | 7851.6 | 7558.1 | 0.96x | 32.000 | 32.000 | 74 / 74 | 9538 / 9819 |
| shape-inline-duplicate | append/prepend consumer shapes | Hand-written | 1653.7 | 1654.2 | 1656.9 | 1659.9 | 1.00x | 0.000 | 0.000 | 75 / 75 | 45240 / 45055 |
| shape-local-function | append/prepend consumer shapes | Hand-written | 1654.2 | 1650.7 | 1656.6 | 1656.9 | 1.00x | 0.000 | 0.000 | 75 / 75 | 45264 / 45117 |
| append-prepend-captured | append/prepend consumer shapes | Compiled | 3870.5 | 18372.6 | 3875.2 | 18405.9 | 4.75x | 0.000 | 408.000 | 75 / 75 | 19354 / 4069 |
| append-sum | kept on the BCL | Compiled | 324.8 | 16539.5 | 326.0 | 16565.6 | 50.82x | 0.000 | 88.000 | 72 / 75 | 219437 / 4522 |
| union-sum | kept on the BCL | Compiled | 12896.8 | 31398.9 | 13043.8 | 32227.7 | 2.47x | 256.000 | 58696.000 | 75 / 74 | 5757 / 2282 |
| sequenceequal | kept on the BCL | Compiled | 5.0 | 83.1 | 5.0 | 83.4 | 16.76x | 0.000 | 120.000 | 72 / 74 | 16082865 / 889987 |
| tolookup-count | kept on the BCL | Compiled | 11991.1 | 14153.0 | 12045.0 | 14744.1 | 1.22x | 12992.000 | 13024.000 | 74 / 75 | 6291 / 5118 |
| chunk-count | kept on the BCL | Compiled | 3.7 | 1443.1 | 3.7 | 1510.4 | 404.39x | 0.000 | 6464.000 | 82 / 70 | 21869937 / 46537 |

## Change since the previous report

Previous report: commit a4040d7d22a1dd8a5d1866be4f1e4464f7bf864f, run 48466038344 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 12.46x -> 12.96x | 4.64x -> 4.64x | 0.000 -> 0.000 |
| where-captured-count | 10.81x -> 19.92x | 6.99x -> 6.97x | 0.000 -> 0.000 |
| select-captured-sum | 21.22x -> 23.52x | 8.51x -> 8.51x | 0.000 -> 0.000 |
| where-select-toarray | 10.23x -> 11.05x | 6.05x -> 6.07x | 2024.000 -> 2024.000 |
| orderby-toarray | 6.54x -> 6.96x | 7.08x -> 7.08x | 4024.000 -> 4024.000 |
| orderby-first | 27.18x -> 26.79x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 6.20x -> 5.72x | 4.74x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.39x -> 6.26x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.92x -> 5.16x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 5.80x -> 5.52x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.40x -> 5.55x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.30x -> 6.69x | 4.11x -> 4.11x | 6144.000 -> 6144.000 |
| groupby-select-key | 7.32x -> 7.18x | 4.30x -> 4.29x | 496.000 -> 496.000 |
| groupby-count | 6.96x -> 6.51x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.30x -> 1.25x | 1.14x -> 1.14x | 22192.000 -> 22192.000 |
| sum-selector | 14.14x -> 14.13x | 5.10x -> 5.09x | 0.000 -> 0.000 |
| average-selector | 7.61x -> 7.31x | 3.36x -> 3.36x | 0.000 -> 0.000 |
| max-selector | 5.03x -> 4.99x | 2.62x -> 2.62x | 0.000 -> 0.000 |
| any-predicate | 6.50x -> 6.90x | 4.25x -> 4.13x | 0.000 -> 0.000 |
| first-predicate | 8.79x -> 8.75x | 4.78x -> 4.77x | 0.000 -> 0.000 |
| count-predicate | 20.05x -> 10.77x | 6.99x -> 6.86x | 0.000 -> 0.000 |
| aggregate-seed | 3.68x -> 3.64x | 1.58x -> 1.58x | 0.000 -> 0.000 |
| concat-count | 2.34x -> 2.31x | 3.07x -> 3.06x | 40.000 -> 40.000 |
| concat-longcount | 1.78x -> 1.46x | 1.63x -> 1.63x | 104.000 -> 104.000 |
| concat-last | 1.87x -> 1.89x | 2.46x -> 2.47x | 40.000 -> 40.000 |
| concat-elementat | 2.50x -> 2.76x | 3.10x -> 3.10x | 40.000 -> 40.000 |
| concat-toarray | 66.45x -> 86.58x | 47.84x -> 47.73x | 6064.000 -> 6064.000 |
| concat-four-toarray | 70.46x -> 95.25x | 52.78x -> 52.69x | 14080.000 -> 14080.000 |
| concat-three-tolist | 52.03x -> 66.90x | 51.20x -> 51.66x | 10104.000 -> 10104.000 |
| concat-lists-toarray | 70.05x -> 90.16x | 51.57x -> 52.06x | 6024.000 -> 6024.000 |
| concat-lists-any | 6.01x -> 5.86x | 6.73x -> 6.67x | 0.000 -> 0.000 |
| concat-run-30-toarray | new row | - -> 5.66x | - -> 1288.000 |
| concat-run-bound-toarray | new row | - -> 10.43x | - -> 8088.000 |
| append-prepend-count | 11.57x -> 10.99x | 5.52x -> 5.52x | 0.000 -> 0.000 |
| shape-old-emission | 1.00x -> 0.99x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-state-machine | 1.00x -> 0.96x | 1.00x -> 1.00x | 32.000 -> 32.000 |
| shape-inline-duplicate | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| shape-local-function | 1.00x -> 1.00x | 1.00x -> 1.00x | 0.000 -> 0.000 |
| append-prepend-captured | 4.72x -> 4.75x | 3.54x -> 3.54x | 0.000 -> 0.000 |
| append-sum | 48.10x -> 50.82x | 16.07x -> 15.97x | 0.000 -> 0.000 |
| union-sum | 2.74x -> 2.47x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 16.62x -> 16.76x | 11.02x -> 10.68x | 0.000 -> 0.000 |
| tolookup-count | 1.22x -> 1.22x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 430.72x -> 404.39x | 478.78x -> 483.18x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

Noise floor of this run: the 4 rows kept on the BCL or written by hand (identical code in both builds) differ by 0.96x to 1.00x; a compiled row inside that band is not distinguishable from the BCL by time.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 18031 | 83730 | 4.64x |
| where-captured-count | 1800 | 12555 | 6.97x |
| select-captured-sum | 10038 | 85380 | 8.51x |
| where-select-toarray | 15585 | 94592 | 6.07x |
| orderby-toarray | 77436 | 548099 | 7.08x |
| orderby-first | 19036 | 483442 | 25.40x |
| distinct-toarray | 48940 | 232240 | 4.75x |
| intersect-toarray | 48937 | 185787 | 3.80x |
| except-count | 47837 | 208353 | 4.36x |
| union-toarray | 72483 | 297940 | 4.11x |
| join-toarray | 115843 | 389150 | 3.36x |
| join-count | 90107 | 370347 | 4.11x |
| groupby-select-key | 50817 | 218154 | 4.29x |
| groupby-count | 48474 | 204259 | 4.21x |
| todictionary | 89484 | 101673 | 1.14x |
| sum-selector | 9064 | 46122 | 5.09x |
| average-selector | 14044 | 47139 | 3.36x |
| max-selector | 21060 | 55134 | 2.62x |
| any-predicate | 958 | 3958 | 4.13x |
| first-predicate | 747 | 3568 | 4.77x |
| count-predicate | 1829 | 12557 | 6.86x |
| aggregate-seed | 7020 | 11058 | 1.58x |
| concat-count | 135 | 412 | 3.06x |
| concat-longcount | 60296 | 98013 | 1.63x |
| concat-last | 146 | 360 | 2.47x |
| concat-elementat | 150 | 466 | 3.10x |
| concat-toarray | 2621 | 125091 | 47.73x |
| concat-four-toarray | 5476 | 288514 | 52.69x |
| concat-three-tolist | 4303 | 222298 | 51.66x |
| concat-lists-toarray | 2578 | 134217 | 52.06x |
| concat-lists-any | 84 | 560 | 6.67x |
| concat-run-30-toarray | 6879 | 38954 | 5.66x |
| concat-run-bound-toarray | 43358 | 452097 | 10.43x |
| append-prepend-count | 21804 | 120386 | 5.52x |
| shape-old-emission | 32825 | 32857 | 1.00x |
| shape-state-machine | 68274 | 68204 | 1.00x |
| shape-inline-duplicate | 21793 | 21795 | 1.00x |
| shape-local-function | 21808 | 21798 | 1.00x |
| append-prepend-captured | 42266 | 149432 | 3.54x |
| append-sum | 6035 | 96378 | 15.97x |
| union-sum | 112908 | 290223 | 2.57x |
| sequenceequal | 60 | 637 | 10.68x |
| tolookup-count | 105986 | 147096 | 1.39x |
| chunk-count | 34 | 16218 | 483.18x |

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

Other direct call targets of the hot paths (the most executed ones of each row, to check that no allocation helper is missing from the rule above): `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow`, `LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray`, `LinqLiteDemo_LinqLiteGenerated__Query0`, `LinqLiteDemo_LinqLiteGenerated__Query2`, `LinqLiteDemo_LinqLiteIntSet__Create`, `LinqLiteDemo_LinqLiteIntSet__Fits`, `LinqLiteDemo_LinqLiteIntSet__ForDistinct`, `LinqLiteDemo_LinqLiteIntSet__ForKeys`, `LinqLiteDemo_LinqLiteIntSet__ForUnion`, `LinqLiteDemo_LinqLiteIntSet__Scan`, `LinqLiteDemo_LinqLiteIntSet__Span`, `LinqLiteDemo_LinqLiteIntTable_1<Int32>__Build`, `RhpAssignRefESI`, `S_P_CoreLib_System_Collections_Generic_ArraySortHelper_1<Int32>__SwapI...`, `S_P_CoreLib_System_SpanHelpers__ClearWithoutReferences`, `System_Linq_System_Collections_Generic_SegmentedArrayBuilder_1<Int32>_...`
