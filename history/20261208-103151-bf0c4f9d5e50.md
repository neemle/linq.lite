# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: bf0c4f9d5e50e0e1a40b13d45688f1f76803d422
- run: 48037445401 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 10:31:51
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: Intel(R) Xeon(R) 6975P-C, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 1137.5 | 9541.3 | 1146.0 | 9577.6 | 8.36x | 0.000 | 144.000 | 73 / 69 | 64631 / 7109 |
| where-captured-count | filter/project/aggregate | Compiled | 98.3 | 1435.4 | 100.7 | 1438.9 | 14.29x | 0.000 | 0.000 | 70 / 75 | 698199 / 52139 |
| select-captured-sum | filter/project/aggregate | Compiled | 423.3 | 9192.6 | 424.2 | 9222.4 | 21.74x | 0.000 | 88.000 | 75 / 75 | 176884 / 8150 |
| where-select-toarray | filter/project/aggregate | Compiled | 1182.0 | 12089.2 | 1195.3 | 12142.0 | 10.16x | 2024.000 | 2168.000 | 52 / 74 | 43639 / 6050 |
| orderby-toarray | sort | Compiled | 3915.2 | 28743.8 | 3933.8 | 28839.2 | 7.33x | 4024.000 | 16288.000 | 75 / 53 | 19053 / 2534 |
| orderby-first | sort | Compiled | 795.8 | 23126.1 | 797.9 | 23249.0 | 29.14x | 0.000 | 12264.000 | 74 / 75 | 93998 / 3227 |
| distinct-toarray | set operators | Compiled | 2821.2 | 21957.5 | 2833.2 | 22083.6 | 7.79x | 4216.000 | 62680.000 | 74 / 74 | 26056 / 3369 |
| intersect-toarray | set operators | Compiled | 2476.8 | 15011.3 | 2481.8 | 15081.5 | 6.08x | 2216.000 | 10640.000 | 75 / 75 | 30087 / 4985 |
| except-count | set operators | Compiled | 2428.7 | 14963.1 | 2440.4 | 15080.6 | 6.18x | 192.000 | 26320.000 | 75 / 75 | 30993 / 4988 |
| union-toarray | set operators | Compiled | 3922.2 | 26512.0 | 3948.3 | 26803.2 | 6.79x | 4216.000 | 62720.000 | 75 / 74 | 19172 / 2793 |
| join-toarray | join | Compiled | 6135.0 | 34088.2 | 6179.9 | 34205.3 | 5.53x | 10168.000 | 56536.000 | 75 / 73 | 12186 / 2192 |
| join-count | join | Compiled | 4738.7 | 28391.3 | 4764.6 | 28611.5 | 6.00x | 6144.000 | 52512.000 | 75 / 75 | 15814 / 2610 |
| groupby-select-key | group-by | Compiled | 2462.4 | 20445.0 | 2468.8 | 20476.1 | 8.29x | 496.000 | 32176.000 | 75 / 72 | 30458 / 3638 |
| groupby-count | group-by | Compiled | 2390.6 | 18010.4 | 2393.5 | 18065.8 | 7.55x | 80.000 | 31704.000 | 75 / 74 | 31298 / 4078 |
| todictionary | ToDictionary | Compiled | 5591.9 | 6633.7 | 5607.2 | 6701.3 | 1.20x | 22192.000 | 22192.000 | 74 / 70 | 13117 / 10402 |
| sum-selector | numeric terminals | Compiled | 278.7 | 4698.4 | 279.5 | 4706.8 | 16.84x | 0.000 | 32.000 | 75 / 75 | 268510 / 15941 |
| average-selector | numeric terminals | Compiled | 432.2 | 4945.5 | 433.5 | 4948.9 | 11.42x | 0.000 | 32.000 | 74 / 75 | 173441 / 15145 |
| max-selector | numeric terminals | Compiled | 922.7 | 5035.9 | 926.2 | 5048.2 | 5.45x | 0.000 | 32.000 | 75 / 75 | 81306 / 14887 |
| any-predicate | search terminals | Compiled | 52.6 | 347.1 | 52.8 | 347.7 | 6.59x | 0.000 | 0.000 | 75 / 75 | 1411795 / 216243 |
| first-predicate | search terminals | Compiled | 44.7 | 329.3 | 45.2 | 332.4 | 7.35x | 0.000 | 0.000 | 76 / 75 | 1671133 / 228234 |
| count-predicate | search terminals | Compiled | 111.9 | 1437.7 | 112.3 | 1440.9 | 12.83x | 0.000 | 0.000 | 76 / 75 | 680690 / 52157 |
| aggregate-seed | search terminals | Compiled | 275.6 | 1047.2 | 276.0 | 1048.8 | 3.80x | 0.000 | 0.000 | 75 / 75 | 271365 / 71708 |
| append-sum | kept on the BCL | Compiled | 783.4 | 9717.0 | 835.0 | 9772.6 | 11.70x | 0.000 | 88.000 | 54 / 75 | 77086 / 7523 |
| union-sum | kept on the BCL | Compiled | 8188.1 | 25259.9 | 8219.0 | 25508.9 | 3.10x | 256.000 | 58696.000 | 74 / 74 | 9180 / 2909 |
| sequenceequal | kept on the BCL | Compiled | 3.4 | 57.9 | 3.5 | 58.3 | 16.58x | 0.000 | 120.000 | 74 / 74 | 21497491 / 1276683 |
| tolookup-count | kept on the BCL | Compiled | 6624.8 | 10173.9 | 6683.7 | 10222.8 | 1.53x | 12992.000 | 13024.000 | 73 / 73 | 11258 / 7383 |
| chunk-count | kept on the BCL | Compiled | 2.6 | 1171.7 | 2.6 | 1197.7 | 460.46x | 0.000 | 6464.000 | 74 / 71 | 28634361 / 59404 |

## Change since the previous report

Previous report: commit 4216feaca4c4cd97c2d795f66b2edae899f2f053, run 48029082294 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.35x -> 8.36x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 14.66x -> 14.29x | 6.98x -> 6.96x | 0.000 -> 0.000 |
| select-captured-sum | 21.78x -> 21.74x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.52x -> 10.16x | 6.05x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.54x -> 7.33x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 29.09x -> 29.14x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 7.39x -> 7.79x | 4.75x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.11x -> 6.08x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 6.04x -> 6.18x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.54x -> 6.79x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.67x -> 5.53x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 5.97x -> 6.00x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 8.26x -> 8.29x | 4.30x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 7.61x -> 7.55x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.21x -> 1.20x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.93x -> 16.84x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 11.48x -> 11.42x | 4.69x -> 4.70x | 0.000 -> 0.000 |
| max-selector | 5.48x -> 5.45x | 2.89x -> 2.89x | 0.000 -> 0.000 |
| any-predicate | 6.60x -> 6.59x | 4.25x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 7.44x -> 7.35x | 4.73x -> 4.73x | 0.000 -> 0.000 |
| count-predicate | 12.84x -> 12.83x | 7.00x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 3.79x -> 3.80x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 9.79x -> 11.70x | 6.00x -> 5.99x | 0.000 -> 0.000 |
| union-sum | 3.05x -> 3.10x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 16.82x -> 16.58x | 10.44x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.54x -> 1.53x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 434.85x -> 460.46x | 470.08x -> 470.08x | 0.000 -> 0.000 |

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
| where-captured-count | 1799 | 12525 | 6.96x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15627 | 94604 | 6.05x |
| orderby-toarray | 77284 | 548126 | 7.09x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 48939 | 232223 | 4.75x |
| intersect-toarray | 48865 | 185860 | 3.80x |
| except-count | 47770 | 208422 | 4.36x |
| union-toarray | 72482 | 297938 | 4.11x |
| join-toarray | 115792 | 389187 | 3.36x |
| join-count | 90273 | 370360 | 4.10x |
| groupby-select-key | 50753 | 217990 | 4.30x |
| groupby-count | 48466 | 204255 | 4.21x |
| todictionary | 86514 | 101665 | 1.18x |
| sum-selector | 7030 | 46127 | 6.56x |
| average-selector | 10047 | 47175 | 4.70x |
| max-selector | 19080 | 55136 | 2.89x |
| any-predicate | 923 | 3920 | 4.25x |
| first-predicate | 748 | 3535 | 4.73x |
| count-predicate | 1795 | 12556 | 7.00x |
| aggregate-seed | 5024 | 11056 | 2.20x |
| append-sum | 16099 | 96404 | 5.99x |
| union-sum | 112931 | 290234 | 2.57x |
| sequenceequal | 63 | 661 | 10.44x |
| tolookup-count | 105953 | 147087 | 1.39x |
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
