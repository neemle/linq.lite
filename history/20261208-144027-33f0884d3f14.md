# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 33f0884d3f142292480f50abd5373252175e73f4
- run: 48079882130 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 14:40:27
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
| where-select-sum | filter/project/aggregate | Compiled | 1001.9 | 14103.6 | 1004.8 | 14147.9 | 14.08x | 0.000 | 144.000 | 75 / 75 | 74222 / 5293 |
| where-captured-count | filter/project/aggregate | Compiled | 164.2 | 1777.0 | 164.6 | 1781.8 | 10.82x | 0.000 | 0.000 | 75 / 75 | 456025 / 42146 |
| select-captured-sum | filter/project/aggregate | Compiled | 554.5 | 14104.8 | 555.1 | 14115.2 | 25.43x | 0.000 | 88.000 | 75 / 75 | 135200 / 5319 |
| where-select-toarray | filter/project/aggregate | Compiled | 1470.2 | 17094.5 | 1476.7 | 17202.2 | 11.65x | 2024.000 | 2168.000 | 73 / 74 | 50496 / 4319 |
| orderby-toarray | sort | Compiled | 5850.4 | 40153.3 | 5919.7 | 40394.1 | 6.82x | 4024.000 | 16288.000 | 75 / 74 | 12692 / 1838 |
| orderby-first | sort | Compiled | 1180.7 | 31872.7 | 1182.9 | 32117.7 | 27.15x | 0.000 | 12264.000 | 75 / 75 | 63654 / 2350 |
| distinct-toarray | set operators | Compiled | 3943.2 | 25259.6 | 4053.6 | 25775.5 | 6.36x | 4216.000 | 62680.000 | 77 / 75 | 18999 / 2973 |
| intersect-toarray | set operators | Compiled | 3380.4 | 21015.2 | 3409.2 | 21059.5 | 6.18x | 2216.000 | 10640.000 | 75 / 74 | 22116 / 3524 |
| except-count | set operators | Compiled | 3446.5 | 19286.0 | 3454.0 | 19371.3 | 5.61x | 192.000 | 26320.000 | 75 / 71 | 21776 / 3686 |
| union-toarray | set operators | Compiled | 5770.6 | 33021.0 | 5795.1 | 33163.7 | 5.72x | 4216.000 | 62720.000 | 75 / 73 | 13033 / 2268 |
| join-toarray | join | Compiled | 8636.0 | 47537.2 | 8722.2 | 48106.7 | 5.52x | 10168.000 | 56536.000 | 75 / 73 | 8615 / 1514 |
| join-count | join | Compiled | 6313.4 | 41501.4 | 6367.3 | 41655.7 | 6.54x | 6144.000 | 52512.000 | 75 / 74 | 11843 / 1777 |
| groupby-select-key | group-by | Compiled | 3463.4 | 25421.2 | 3486.8 | 25681.7 | 7.37x | 496.000 | 32176.000 | 75 / 74 | 21649 / 2893 |
| groupby-count | group-by | Compiled | 3274.6 | 22025.4 | 3281.3 | 22642.8 | 6.90x | 80.000 | 31704.000 | 74 / 74 | 22697 / 3270 |
| todictionary | ToDictionary | Compiled | 6708.7 | 8461.3 | 6786.4 | 8538.5 | 1.26x | 22192.000 | 22192.000 | 74 / 74 | 10665 / 8845 |
| sum-selector | numeric terminals | Compiled | 329.2 | 7480.5 | 341.9 | 7806.5 | 22.83x | 0.000 | 32.000 | 77 / 75 | 221962 / 9236 |
| average-selector | numeric terminals | Compiled | 564.7 | 7497.0 | 565.4 | 7797.5 | 13.79x | 0.000 | 32.000 | 75 / 75 | 133544 / 10004 |
| max-selector | numeric terminals | Compiled | 1343.2 | 7863.7 | 1344.9 | 7882.3 | 5.86x | 0.000 | 32.000 | 75 / 75 | 55706 / 9535 |
| any-predicate | search terminals | Compiled | 73.0 | 510.5 | 73.0 | 511.5 | 7.00x | 0.000 | 0.000 | 75 / 75 | 1033565 / 146760 |
| first-predicate | search terminals | Compiled | 45.2 | 472.1 | 45.2 | 472.4 | 10.45x | 0.000 | 0.000 | 75 / 75 | 1654698 / 158841 |
| count-predicate | search terminals | Compiled | 164.4 | 1768.3 | 164.4 | 1769.1 | 10.76x | 0.000 | 0.000 | 75 / 75 | 456484 / 42375 |
| aggregate-seed | search terminals | Compiled | 324.7 | 1560.7 | 326.3 | 1562.1 | 4.79x | 0.000 | 0.000 | 72 / 75 | 214178 / 48050 |
| append-sum | kept on the BCL | Compiled | 958.3 | 14993.2 | 991.3 | 15006.5 | 15.14x | 0.000 | 88.000 | 73 / 75 | 75349 / 4965 |
| union-sum | kept on the BCL | Compiled | 12732.9 | 30401.2 | 12751.4 | 30936.1 | 2.43x | 256.000 | 58696.000 | 74 / 74 | 5892 / 2393 |
| sequenceequal | kept on the BCL | Compiled | 5.3 | 80.4 | 5.3 | 81.2 | 15.34x | 0.000 | 120.000 | 75 / 75 | 14185217 / 928736 |
| tolookup-count | kept on the BCL | Compiled | 11584.9 | 14858.2 | 11733.7 | 15071.5 | 1.28x | 12992.000 | 13024.000 | 75 / 75 | 6387 / 4985 |
| chunk-count | kept on the BCL | Compiled | 3.7 | 1483.5 | 3.7 | 1517.7 | 406.11x | 0.000 | 6464.000 | 75 / 73 | 20111550 / 48951 |

## Change since the previous report

Previous report: commit 5154c09a6fbdad414ee14ad66de8114f9f7862c7, run 48071279367 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 14.72x -> 14.08x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 10.68x -> 10.82x | 6.98x -> 6.96x | 0.000 -> 0.000 |
| select-captured-sum | 30.41x -> 25.43x | 10.62x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 13.22x -> 11.65x | 6.05x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.26x -> 6.82x | 7.09x -> 7.10x | 4024.000 -> 4024.000 |
| orderby-first | 27.45x -> 27.15x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 6.53x -> 6.36x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.38x -> 6.18x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.74x -> 5.61x | 4.37x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 5.74x -> 5.72x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.36x -> 5.52x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.60x -> 6.54x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 6.76x -> 7.37x | 4.29x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 6.51x -> 6.90x | 4.21x -> 4.21x | 80.000 -> 80.000 |
| todictionary | 1.03x -> 1.26x | 1.17x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 17.67x -> 22.83x | 6.57x -> 6.60x | 0.000 -> 0.000 |
| average-selector | 13.67x -> 13.79x | 4.71x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 6.06x -> 5.86x | 2.89x -> 2.89x | 0.000 -> 0.000 |
| any-predicate | 10.41x -> 7.00x | 4.27x -> 4.23x | 0.000 -> 0.000 |
| first-predicate | 10.56x -> 10.45x | 4.72x -> 4.69x | 0.000 -> 0.000 |
| count-predicate | 10.68x -> 10.76x | 6.98x -> 7.18x | 0.000 -> 0.000 |
| aggregate-seed | 4.10x -> 4.79x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 18.51x -> 15.14x | 6.00x -> 6.00x | 0.000 -> 0.000 |
| union-sum | 2.31x -> 2.43x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 19.27x -> 15.34x | 11.63x -> 11.08x | 0.000 -> 0.000 |
| tolookup-count | 1.23x -> 1.28x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 432.32x -> 406.11x | 473.04x -> 472.49x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83721 | 5.57x |
| where-captured-count | 1799 | 12520 | 6.96x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15627 | 94604 | 6.05x |
| orderby-toarray | 77247 | 548126 | 7.10x |
| orderby-first | 19036 | 483481 | 25.40x |
| distinct-toarray | 48977 | 232223 | 4.74x |
| intersect-toarray | 48860 | 185829 | 3.80x |
| except-count | 47764 | 208422 | 4.36x |
| union-toarray | 72482 | 297974 | 4.11x |
| join-toarray | 115792 | 389187 | 3.36x |
| join-count | 90273 | 370360 | 4.10x |
| groupby-select-key | 50748 | 217990 | 4.30x |
| groupby-count | 48466 | 204255 | 4.21x |
| todictionary | 86519 | 101697 | 1.18x |
| sum-selector | 6998 | 46159 | 6.60x |
| average-selector | 10047 | 47143 | 4.69x |
| max-selector | 19047 | 55136 | 2.89x |
| any-predicate | 928 | 3920 | 4.23x |
| first-predicate | 748 | 3503 | 4.69x |
| count-predicate | 1755 | 12592 | 7.18x |
| aggregate-seed | 5029 | 11056 | 2.20x |
| append-sum | 16061 | 96441 | 6.00x |
| union-sum | 112931 | 290234 | 2.57x |
| sequenceequal | 60 | 661 | 11.08x |
| tolookup-count | 105916 | 147092 | 1.39x |
| chunk-count | 34 | 16030 | 472.49x |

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
