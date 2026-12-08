# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: acb5bb072096efce51da4537863081e3eb0b64d6
- run: 48043715474 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 11:09:10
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
| where-select-sum | filter/project/aggregate | Compiled | 879.8 | 12325.9 | 881.9 | 12337.1 | 13.99x | 0.000 | 144.000 | 74 / 75 | 85136 / 5802 |
| where-captured-count | filter/project/aggregate | Compiled | 143.7 | 1537.0 | 144.0 | 1538.8 | 10.69x | 0.000 | 0.000 | 75 / 75 | 518461 / 48863 |
| select-captured-sum | filter/project/aggregate | Compiled | 443.5 | 13208.9 | 444.0 | 13990.5 | 31.51x | 0.000 | 88.000 | 75 / 76 | 168970 / 5455 |
| where-select-toarray | filter/project/aggregate | Compiled | 1054.4 | 14654.4 | 1121.7 | 15011.4 | 13.38x | 2024.000 | 2168.000 | 74 / 74 | 63873 / 5246 |
| orderby-toarray | sort | Compiled | 4551.4 | 34389.1 | 4577.5 | 34569.0 | 7.55x | 4024.000 | 16288.000 | 74 / 75 | 16264 / 2163 |
| orderby-first | sort | Compiled | 1005.7 | 27514.1 | 1007.5 | 27777.7 | 27.57x | 0.000 | 12264.000 | 67 / 75 | 73263 / 2619 |
| distinct-toarray | set operators | Compiled | 3198.4 | 19879.8 | 3217.9 | 20638.1 | 6.41x | 4216.000 | 62680.000 | 75 / 70 | 23031 / 3413 |
| intersect-toarray | set operators | Compiled | 2702.9 | 17526.5 | 2714.1 | 17567.3 | 6.47x | 2216.000 | 10640.000 | 75 / 75 | 27717 / 4216 |
| except-count | set operators | Compiled | 2906.4 | 16812.9 | 2910.1 | 16982.7 | 5.84x | 192.000 | 26320.000 | 75 / 75 | 25800 / 4044 |
| union-toarray | set operators | Compiled | 4668.1 | 27376.9 | 4690.9 | 27764.4 | 5.92x | 4216.000 | 62720.000 | 74 / 71 | 15714 / 2571 |
| join-toarray | join | Compiled | 7034.6 | 38914.2 | 7095.0 | 39355.0 | 5.55x | 10168.000 | 56536.000 | 75 / 75 | 10406 / 1901 |
| join-count | join | Compiled | 5240.8 | 33641.4 | 5314.4 | 35089.7 | 6.60x | 6144.000 | 52512.000 | 74 / 72 | 14033 / 2048 |
| groupby-select-key | group-by | Compiled | 3019.3 | 21236.6 | 3031.3 | 21571.3 | 7.12x | 496.000 | 32176.000 | 74 / 75 | 24276 / 3459 |
| groupby-count | group-by | Compiled | 2892.7 | 18750.7 | 2897.7 | 19061.5 | 6.58x | 80.000 | 31704.000 | 74 / 72 | 25651 / 3731 |
| todictionary | ToDictionary | Compiled | 6735.6 | 6755.0 | 6844.2 | 6825.2 | 1.00x | 22192.000 | 22192.000 | 75 / 74 | 11017 / 10757 |
| sum-selector | numeric terminals | Compiled | 420.9 | 7165.5 | 421.2 | 7342.1 | 17.43x | 0.000 | 32.000 | 76 / 75 | 181170 / 10454 |
| average-selector | numeric terminals | Compiled | 520.5 | 6573.1 | 521.0 | 6608.0 | 12.68x | 0.000 | 32.000 | 74 / 75 | 142956 / 11306 |
| max-selector | numeric terminals | Compiled | 1219.8 | 6855.8 | 1223.4 | 6859.8 | 5.61x | 0.000 | 32.000 | 75 / 75 | 61626 / 10942 |
| any-predicate | search terminals | Compiled | 43.0 | 448.2 | 43.1 | 448.5 | 10.40x | 0.000 | 0.000 | 74 / 75 | 1723739 / 167324 |
| first-predicate | search terminals | Compiled | 39.3 | 414.6 | 39.4 | 415.1 | 10.54x | 0.000 | 0.000 | 63 / 75 | 1605638 / 180778 |
| count-predicate | search terminals | Compiled | 143.8 | 1534.9 | 144.1 | 1535.7 | 10.66x | 0.000 | 0.000 | 74 / 75 | 521946 / 48724 |
| aggregate-seed | search terminals | Compiled | 333.7 | 1369.8 | 334.1 | 1370.4 | 4.10x | 0.000 | 0.000 | 75 / 75 | 223697 / 54716 |
| append-sum | kept on the BCL | Compiled | 870.3 | 15624.1 | 1102.0 | 15812.6 | 14.35x | 0.000 | 88.000 | 75 / 75 | 68188 / 4779 |
| union-sum | kept on the BCL | Compiled | 11145.9 | 25480.2 | 11704.1 | 25726.3 | 2.20x | 256.000 | 58696.000 | 76 / 75 | 6065 / 2859 |
| sequenceequal | kept on the BCL | Compiled | 3.8 | 73.8 | 3.8 | 74.1 | 19.38x | 0.000 | 120.000 | 75 / 76 | 19634538 / 1021403 |
| tolookup-count | kept on the BCL | Compiled | 10418.0 | 12742.4 | 10431.1 | 12771.9 | 1.22x | 12992.000 | 13024.000 | 74 / 75 | 7169 / 5838 |
| chunk-count | kept on the BCL | Compiled | 3.5 | 1135.5 | 3.6 | 1147.7 | 323.02x | 0.000 | 6464.000 | 97 / 71 | 27419605 / 61921 |

## Change since the previous report

Previous report: commit 0fc6e65e202d3aa3c969b50276e8c97fb8a9522a, run 48039863244 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 14.29x -> 13.99x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 10.81x -> 10.69x | 6.96x -> 6.95x | 0.000 -> 0.000 |
| select-captured-sum | 25.44x -> 31.51x | 10.62x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 11.63x -> 13.38x | 6.06x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 6.75x -> 7.55x | 7.09x -> 7.10x | 4024.000 -> 4024.000 |
| orderby-first | 27.09x -> 27.57x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 6.59x -> 6.41x | 4.75x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.51x -> 6.47x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.74x -> 5.84x | 4.37x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 5.81x -> 5.92x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.50x -> 5.55x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.43x -> 6.60x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 7.10x -> 7.12x | 4.30x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 6.69x -> 6.58x | 4.21x -> 4.22x | 80.000 -> 80.000 |
| todictionary | 1.24x -> 1.00x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 25.47x -> 17.43x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 13.85x -> 12.68x | 4.71x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.86x -> 5.61x | 2.90x -> 2.89x | 0.000 -> 0.000 |
| any-predicate | 7.00x -> 10.40x | 4.23x -> 4.24x | 0.000 -> 0.000 |
| first-predicate | 10.45x -> 10.54x | 4.73x -> 4.73x | 0.000 -> 0.000 |
| count-predicate | 10.77x -> 10.66x | 7.00x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 4.81x -> 4.10x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 15.70x -> 14.35x | 5.99x -> 6.00x | 0.000 -> 0.000 |
| union-sum | 2.42x -> 2.20x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 15.16x -> 19.38x | 10.44x -> 11.33x | 0.000 -> 0.000 |
| tolookup-count | 1.33x -> 1.22x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 397.24x -> 323.02x | 471.15x -> 470.08x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- todictionary: compiled, speed-up 1.00x, bytes 22192.000 against 22192.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15038 | 83689 | 5.57x |
| where-captured-count | 1806 | 12557 | 6.95x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15627 | 94609 | 6.05x |
| orderby-toarray | 77247 | 548126 | 7.10x |
| orderby-first | 19036 | 483491 | 25.40x |
| distinct-toarray | 48934 | 232228 | 4.75x |
| intersect-toarray | 48865 | 185860 | 3.80x |
| except-count | 47770 | 208422 | 4.36x |
| union-toarray | 72487 | 297938 | 4.11x |
| join-toarray | 115797 | 389187 | 3.36x |
| join-count | 90273 | 370365 | 4.10x |
| groupby-select-key | 50758 | 218026 | 4.30x |
| groupby-count | 48466 | 204291 | 4.22x |
| todictionary | 86509 | 101665 | 1.18x |
| sum-selector | 7030 | 46122 | 6.56x |
| average-selector | 10052 | 47143 | 4.69x |
| max-selector | 19052 | 55131 | 2.89x |
| any-predicate | 923 | 3916 | 4.24x |
| first-predicate | 748 | 3540 | 4.73x |
| count-predicate | 1795 | 12556 | 7.00x |
| aggregate-seed | 5024 | 11056 | 2.20x |
| append-sum | 16066 | 96399 | 6.00x |
| union-sum | 112936 | 290240 | 2.57x |
| sequenceequal | 58 | 661 | 11.33x |
| tolookup-count | 105948 | 147092 | 1.39x |
| chunk-count | 34 | 16030 | 470.08x |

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
