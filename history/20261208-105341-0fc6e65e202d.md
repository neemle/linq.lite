# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 0fc6e65e202d3aa3c969b50276e8c97fb8a9522a
- run: 48039863244 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 10:53:41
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
| where-select-sum | filter/project/aggregate | Compiled | 1002.3 | 14320.8 | 1004.7 | 14356.7 | 14.29x | 0.000 | 144.000 | 75 / 74 | 74564 / 5137 |
| where-captured-count | filter/project/aggregate | Compiled | 164.2 | 1776.5 | 164.6 | 1779.8 | 10.81x | 0.000 | 0.000 | 75 / 75 | 456412 / 42144 |
| select-captured-sum | filter/project/aggregate | Compiled | 554.5 | 14099.4 | 555.0 | 14115.5 | 25.44x | 0.000 | 88.000 | 75 / 75 | 135344 / 4982 |
| where-select-toarray | filter/project/aggregate | Compiled | 1460.5 | 17046.4 | 1470.5 | 17096.8 | 11.63x | 2024.000 | 2168.000 | 74 / 75 | 50808 / 4397 |
| orderby-toarray | sort | Compiled | 5909.4 | 40009.2 | 5966.7 | 40299.4 | 6.75x | 4024.000 | 16288.000 | 75 / 75 | 12338 / 1864 |
| orderby-first | sort | Compiled | 1179.9 | 31746.7 | 1180.6 | 31985.5 | 27.09x | 0.000 | 12264.000 | 75 / 75 | 63691 / 2345 |
| distinct-toarray | set operators | Compiled | 3929.5 | 25606.2 | 3965.1 | 26131.7 | 6.59x | 4216.000 | 62680.000 | 75 / 74 | 18976 / 2942 |
| intersect-toarray | set operators | Compiled | 3340.3 | 21893.5 | 3384.5 | 22044.6 | 6.51x | 2216.000 | 10640.000 | 75 / 73 | 22328 / 3302 |
| except-count | set operators | Compiled | 3439.5 | 19524.5 | 3450.9 | 19800.2 | 5.74x | 192.000 | 26320.000 | 75 / 75 | 21781 / 3594 |
| union-toarray | set operators | Compiled | 5736.3 | 33052.8 | 5766.7 | 33478.8 | 5.81x | 4216.000 | 62720.000 | 75 / 76 | 12993 / 2222 |
| join-toarray | join | Compiled | 8600.1 | 46868.5 | 8632.1 | 47483.0 | 5.50x | 10168.000 | 56536.000 | 75 / 76 | 8716 / 1453 |
| join-count | join | Compiled | 6310.8 | 40537.6 | 6348.0 | 40840.0 | 6.43x | 6144.000 | 52512.000 | 75 / 75 | 11913 / 1762 |
| groupby-select-key | group-by | Compiled | 3463.4 | 24551.9 | 3482.8 | 24726.3 | 7.10x | 496.000 | 32176.000 | 75 / 75 | 21700 / 2820 |
| groupby-count | group-by | Compiled | 3257.0 | 21727.9 | 3278.9 | 21937.5 | 6.69x | 80.000 | 31704.000 | 75 / 76 | 22860 / 3305 |
| todictionary | ToDictionary | Compiled | 6694.2 | 8325.8 | 6737.7 | 8363.2 | 1.24x | 22192.000 | 22192.000 | 76 / 75 | 11244 / 8764 |
| sum-selector | numeric terminals | Compiled | 328.6 | 7183.8 | 330.6 | 8419.8 | 25.47x | 0.000 | 32.000 | 75 / 76 | 230008 / 8648 |
| average-selector | numeric terminals | Compiled | 564.7 | 7793.9 | 565.2 | 7824.8 | 13.85x | 0.000 | 32.000 | 75 / 75 | 133549 / 9477 |
| max-selector | numeric terminals | Compiled | 1343.0 | 7871.3 | 1344.3 | 7881.3 | 5.86x | 0.000 | 32.000 | 75 / 75 | 55747 / 9518 |
| any-predicate | search terminals | Compiled | 73.0 | 510.8 | 73.0 | 511.3 | 7.00x | 0.000 | 0.000 | 75 / 75 | 1033223 / 146767 |
| first-predicate | search terminals | Compiled | 45.1 | 472.2 | 45.2 | 472.5 | 10.45x | 0.000 | 0.000 | 75 / 75 | 1661600 / 158829 |
| count-predicate | search terminals | Compiled | 164.2 | 1769.4 | 164.4 | 1770.8 | 10.77x | 0.000 | 0.000 | 75 / 75 | 456124 / 42381 |
| aggregate-seed | search terminals | Compiled | 324.3 | 1559.9 | 324.9 | 1561.8 | 4.81x | 0.000 | 0.000 | 75 / 75 | 231329 / 47998 |
| append-sum | kept on the BCL | Compiled | 946.9 | 14993.5 | 955.9 | 15009.6 | 15.70x | 0.000 | 88.000 | 75 / 75 | 75888 / 4689 |
| union-sum | kept on the BCL | Compiled | 12720.4 | 30477.2 | 12728.8 | 30751.9 | 2.42x | 256.000 | 58696.000 | 75 / 75 | 5972 / 2245 |
| sequenceequal | kept on the BCL | Compiled | 5.3 | 79.7 | 5.3 | 80.1 | 15.16x | 0.000 | 120.000 | 75 / 73 | 14171350 / 875073 |
| tolookup-count | kept on the BCL | Compiled | 11505.0 | 15205.0 | 11608.0 | 15423.3 | 1.33x | 12992.000 | 13024.000 | 74 / 75 | 6403 / 4848 |
| chunk-count | kept on the BCL | Compiled | 3.7 | 1473.6 | 3.7 | 1481.7 | 397.24x | 0.000 | 6464.000 | 75 / 75 | 20068504 / 49319 |

## Change since the previous report

Previous report: commit bf0c4f9d5e50e0e1a40b13d45688f1f76803d422, run 48037445401 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.36x -> 14.29x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 14.29x -> 10.81x | 6.96x -> 6.96x | 0.000 -> 0.000 |
| select-captured-sum | 21.74x -> 25.44x | 10.63x -> 10.62x | 0.000 -> 0.000 |
| where-select-toarray | 10.16x -> 11.63x | 6.05x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.33x -> 6.75x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 29.14x -> 27.09x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 7.79x -> 6.59x | 4.75x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.08x -> 6.51x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 6.18x -> 5.74x | 4.36x -> 4.37x | 192.000 -> 192.000 |
| union-toarray | 6.79x -> 5.81x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.53x -> 5.50x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.00x -> 6.43x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 8.29x -> 7.10x | 4.30x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 7.55x -> 6.69x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.20x -> 1.24x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.84x -> 25.47x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 11.42x -> 13.85x | 4.70x -> 4.71x | 0.000 -> 0.000 |
| max-selector | 5.45x -> 5.86x | 2.89x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 6.59x -> 7.00x | 4.25x -> 4.23x | 0.000 -> 0.000 |
| first-predicate | 7.35x -> 10.45x | 4.73x -> 4.73x | 0.000 -> 0.000 |
| count-predicate | 12.83x -> 10.77x | 7.00x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 3.80x -> 4.81x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 11.70x -> 15.70x | 5.99x -> 5.99x | 0.000 -> 0.000 |
| union-sum | 3.10x -> 2.42x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 16.58x -> 15.16x | 10.44x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.53x -> 1.33x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 460.46x -> 397.24x | 470.08x -> 471.15x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 1804 | 12552 | 6.96x |
| select-captured-sum | 8038 | 85350 | 10.62x |
| where-select-toarray | 15627 | 94640 | 6.06x |
| orderby-toarray | 77279 | 548126 | 7.09x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 48934 | 232223 | 4.75x |
| intersect-toarray | 48865 | 185860 | 3.80x |
| except-count | 47732 | 208423 | 4.37x |
| union-toarray | 72482 | 297938 | 4.11x |
| join-toarray | 115792 | 389187 | 3.36x |
| join-count | 90306 | 370360 | 4.10x |
| groupby-select-key | 50715 | 217990 | 4.30x |
| groupby-count | 48466 | 204255 | 4.21x |
| todictionary | 86514 | 101665 | 1.18x |
| sum-selector | 7030 | 46132 | 6.56x |
| average-selector | 10009 | 47102 | 4.71x |
| max-selector | 19042 | 55141 | 2.90x |
| any-predicate | 918 | 3884 | 4.23x |
| first-predicate | 748 | 3535 | 4.73x |
| count-predicate | 1795 | 12556 | 7.00x |
| aggregate-seed | 5024 | 11056 | 2.20x |
| append-sum | 16099 | 96399 | 5.99x |
| union-sum | 112926 | 290229 | 2.57x |
| sequenceequal | 63 | 661 | 10.44x |
| tolookup-count | 105953 | 147087 | 1.39x |
| chunk-count | 34 | 16066 | 471.15x |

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
