# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: b897211ba6c732cb9fb468f7c30c3756d4e0cd20
- run: 48064707588 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 13:13:41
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
| where-select-sum | filter/project/aggregate | Compiled | 879.9 | 12615.1 | 881.6 | 12675.3 | 14.38x | 0.000 | 144.000 | 68 / 75 | 84784 / 5793 |
| where-captured-count | filter/project/aggregate | Compiled | 143.6 | 1536.0 | 144.0 | 1537.7 | 10.68x | 0.000 | 0.000 | 75 / 75 | 520289 / 48841 |
| select-captured-sum | filter/project/aggregate | Compiled | 442.9 | 13768.1 | 444.0 | 14031.5 | 31.60x | 0.000 | 88.000 | 74 / 76 | 167679 / 5444 |
| where-select-toarray | filter/project/aggregate | Compiled | 1017.3 | 14660.4 | 1056.3 | 14726.0 | 13.94x | 2024.000 | 2168.000 | 72 / 75 | 73641 / 5113 |
| orderby-toarray | sort | Compiled | 4574.6 | 33686.9 | 4661.2 | 33947.9 | 7.28x | 4024.000 | 16288.000 | 75 / 75 | 16082 / 2203 |
| orderby-first | sort | Compiled | 1005.4 | 27342.5 | 1006.9 | 27441.1 | 27.25x | 0.000 | 12264.000 | 75 / 69 | 74609 / 2520 |
| distinct-toarray | set operators | Compiled | 3073.3 | 19394.2 | 3087.5 | 19821.0 | 6.42x | 4216.000 | 62680.000 | 74 / 76 | 23343 / 3898 |
| intersect-toarray | set operators | Compiled | 2644.8 | 17447.9 | 2657.2 | 17602.0 | 6.62x | 2216.000 | 10640.000 | 74 / 75 | 26640 / 4243 |
| except-count | set operators | Compiled | 2906.4 | 16253.2 | 2914.8 | 16912.1 | 5.80x | 192.000 | 26320.000 | 75 / 74 | 25773 / 4362 |
| union-toarray | set operators | Compiled | 4541.6 | 26675.2 | 4582.7 | 26958.0 | 5.88x | 4216.000 | 62720.000 | 75 / 70 | 16041 / 2667 |
| join-toarray | join | Compiled | 6758.9 | 37508.5 | 6786.7 | 37892.6 | 5.58x | 10168.000 | 56536.000 | 61 / 72 | 9059 / 1912 |
| join-count | join | Compiled | 5103.2 | 32433.8 | 5168.8 | 32551.6 | 6.30x | 6144.000 | 52512.000 | 75 / 74 | 14598 / 2287 |
| groupby-select-key | group-by | Compiled | 3017.4 | 19672.4 | 3027.1 | 19896.3 | 6.57x | 496.000 | 32176.000 | 75 / 72 | 24807 / 3462 |
| groupby-count | group-by | Compiled | 2891.0 | 18249.5 | 2894.6 | 18515.0 | 6.40x | 80.000 | 31704.000 | 75 / 72 | 25946 / 3877 |
| todictionary | ToDictionary | Compiled | 6465.7 | 6566.1 | 6590.8 | 6620.6 | 1.00x | 22192.000 | 22192.000 | 75 / 74 | 11202 / 11183 |
| sum-selector | numeric terminals | Compiled | 418.2 | 7935.4 | 418.4 | 7943.1 | 18.99x | 0.000 | 32.000 | 74 / 75 | 181454 / 9433 |
| average-selector | numeric terminals | Compiled | 520.3 | 7119.2 | 521.6 | 7125.5 | 13.66x | 0.000 | 32.000 | 75 / 75 | 143599 / 10523 |
| max-selector | numeric terminals | Compiled | 1216.0 | 7404.1 | 1217.6 | 7409.2 | 6.09x | 0.000 | 32.000 | 75 / 75 | 61614 / 9752 |
| any-predicate | search terminals | Compiled | 42.8 | 448.3 | 43.0 | 448.7 | 10.45x | 0.000 | 0.000 | 75 / 75 | 1747199 / 167409 |
| first-predicate | search terminals | Compiled | 39.3 | 414.8 | 39.3 | 415.2 | 10.56x | 0.000 | 0.000 | 75 / 74 | 1909928 / 177341 |
| count-predicate | search terminals | Compiled | 143.6 | 1535.0 | 143.9 | 1536.0 | 10.68x | 0.000 | 0.000 | 75 / 75 | 521977 / 48635 |
| aggregate-seed | search terminals | Compiled | 333.6 | 1369.7 | 334.0 | 1370.6 | 4.10x | 0.000 | 0.000 | 75 / 75 | 223514 / 54766 |
| append-sum | kept on the BCL | Compiled | 971.4 | 15900.7 | 1101.9 | 15945.8 | 14.47x | 0.000 | 88.000 | 99 / 75 | 90122 / 4696 |
| union-sum | kept on the BCL | Compiled | 10182.9 | 25215.1 | 11006.9 | 25328.4 | 2.30x | 256.000 | 58696.000 | 73 / 74 | 6614 / 2946 |
| sequenceequal | kept on the BCL | Compiled | 3.8 | 72.2 | 3.8 | 72.7 | 19.01x | 0.000 | 120.000 | 75 / 74 | 19553196 / 1028973 |
| tolookup-count | kept on the BCL | Compiled | 10204.2 | 12510.5 | 10305.3 | 12657.1 | 1.23x | 12992.000 | 13024.000 | 75 / 75 | 7313 / 5888 |
| chunk-count | kept on the BCL | Compiled | 2.7 | 1138.2 | 2.7 | 1196.6 | 438.46x | 0.000 | 6464.000 | 75 / 70 | 27456940 / 58588 |

## Change since the previous report

Previous report: commit d8dd10a23f6e4d2432067b0f70ddd9ea01db59ad, run 48058776413 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 13.95x -> 14.38x | 5.56x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 10.81x -> 10.68x | 6.98x -> 6.96x | 0.000 -> 0.000 |
| select-captured-sum | 25.25x -> 31.60x | 10.63x -> 10.59x | 0.000 -> 0.000 |
| where-select-toarray | 11.19x -> 13.94x | 6.05x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 6.85x -> 7.28x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 27.08x -> 27.25x | 25.45x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 6.52x -> 6.42x | 4.75x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.44x -> 6.62x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.36x -> 5.80x | 4.37x -> 4.37x | 192.000 -> 192.000 |
| union-toarray | 5.59x -> 5.88x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.46x -> 5.58x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.30x -> 6.30x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 7.05x -> 6.57x | 4.30x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 6.64x -> 6.40x | 4.22x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.24x -> 1.00x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 21.06x -> 18.99x | 6.56x -> 6.54x | 0.000 -> 0.000 |
| average-selector | 13.71x -> 13.66x | 4.69x -> 4.67x | 0.000 -> 0.000 |
| max-selector | 5.63x -> 6.09x | 2.90x -> 2.89x | 0.000 -> 0.000 |
| any-predicate | 7.00x -> 10.45x | 4.25x -> 4.31x | 0.000 -> 0.000 |
| first-predicate | 10.50x -> 10.56x | 4.50x -> 4.73x | 0.000 -> 0.000 |
| count-predicate | 10.78x -> 10.68x | 7.00x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 4.58x -> 4.10x | 2.21x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 14.86x -> 14.47x | 6.00x -> 6.00x | 0.000 -> 0.000 |
| union-sum | 2.39x -> 2.30x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 15.14x -> 19.01x | 10.48x -> 11.07x | 0.000 -> 0.000 |
| tolookup-count | 1.29x -> 1.23x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 390.76x -> 438.46x | 473.19x -> 473.34x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- todictionary: compiled, speed-up 1.00x, bytes 22192.000 against 22192.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15028 | 83726 | 5.57x |
| where-captured-count | 1804 | 12557 | 6.96x |
| select-captured-sum | 8066 | 85377 | 10.59x |
| where-select-toarray | 15627 | 94567 | 6.05x |
| orderby-toarray | 77284 | 548094 | 7.09x |
| orderby-first | 19036 | 483481 | 25.40x |
| distinct-toarray | 48977 | 232186 | 4.74x |
| intersect-toarray | 48865 | 185860 | 3.80x |
| except-count | 47737 | 208386 | 4.37x |
| union-toarray | 72477 | 297969 | 4.11x |
| join-toarray | 115792 | 389223 | 3.36x |
| join-count | 90311 | 370328 | 4.10x |
| groupby-select-key | 50753 | 218021 | 4.30x |
| groupby-count | 48471 | 204218 | 4.21x |
| todictionary | 86509 | 101665 | 1.18x |
| sum-selector | 7063 | 46164 | 6.54x |
| average-selector | 10080 | 47107 | 4.67x |
| max-selector | 19080 | 55136 | 2.89x |
| any-predicate | 918 | 3952 | 4.31x |
| first-predicate | 748 | 3535 | 4.73x |
| count-predicate | 1795 | 12561 | 7.00x |
| aggregate-seed | 5019 | 11019 | 2.20x |
| append-sum | 16061 | 96409 | 6.00x |
| union-sum | 112931 | 290234 | 2.57x |
| sequenceequal | 60 | 661 | 11.07x |
| tolookup-count | 105953 | 147092 | 1.39x |
| chunk-count | 34 | 16035 | 473.34x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 3101 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query22 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 276 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 189 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 162 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 158 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 105 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 46 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 38 |
| LinqLiteDemo_LinqLiteGenerated__Query26 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
