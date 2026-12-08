# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: d8dd10a23f6e4d2432067b0f70ddd9ea01db59ad
- run: 48058776413 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 12:36:08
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
| where-select-sum | filter/project/aggregate | Compiled | 1009.0 | 14119.2 | 1013.7 | 14136.4 | 13.95x | 0.000 | 144.000 | 74 / 75 | 74905 / 5308 |
| where-captured-count | filter/project/aggregate | Compiled | 164.3 | 1775.5 | 164.5 | 1777.8 | 10.81x | 0.000 | 0.000 | 75 / 75 | 454250 / 42188 |
| select-captured-sum | filter/project/aggregate | Compiled | 557.3 | 13868.1 | 558.8 | 14111.1 | 25.25x | 0.000 | 88.000 | 72 / 75 | 128699 / 5427 |
| where-select-toarray | filter/project/aggregate | Compiled | 1473.0 | 16622.1 | 1495.6 | 16736.5 | 11.19x | 2024.000 | 2168.000 | 76 / 75 | 51467 / 4483 |
| orderby-toarray | sort | Compiled | 5946.1 | 40192.7 | 5995.6 | 41082.4 | 6.85x | 4024.000 | 16288.000 | 74 / 69 | 11902 / 1648 |
| orderby-first | sort | Compiled | 1182.3 | 31832.1 | 1188.0 | 32175.9 | 27.08x | 0.000 | 12264.000 | 74 / 73 | 62480 / 2239 |
| distinct-toarray | set operators | Compiled | 3873.5 | 25071.4 | 3900.1 | 25413.1 | 6.52x | 4216.000 | 62680.000 | 74 / 75 | 18870 / 2968 |
| intersect-toarray | set operators | Compiled | 3336.0 | 20812.1 | 3372.4 | 21716.6 | 6.44x | 2216.000 | 10640.000 | 76 / 75 | 22388 / 3579 |
| except-count | set operators | Compiled | 3475.0 | 18997.4 | 3627.1 | 19432.5 | 5.36x | 192.000 | 26320.000 | 77 / 71 | 21065 / 3822 |
| union-toarray | set operators | Compiled | 5741.3 | 32037.7 | 5783.0 | 32324.3 | 5.59x | 4216.000 | 62720.000 | 75 / 74 | 12928 / 2272 |
| join-toarray | join | Compiled | 8594.8 | 46553.7 | 8621.7 | 47096.0 | 5.46x | 10168.000 | 56536.000 | 74 / 72 | 8612 / 1445 |
| join-count | join | Compiled | 6315.4 | 40414.6 | 6474.4 | 40777.7 | 6.30x | 6144.000 | 52512.000 | 75 / 74 | 11779 / 1819 |
| groupby-select-key | group-by | Compiled | 3513.0 | 25486.9 | 3635.6 | 25634.9 | 7.05x | 496.000 | 32176.000 | 77 / 74 | 21067 / 2795 |
| groupby-count | group-by | Compiled | 3348.3 | 22396.3 | 3454.3 | 22937.7 | 6.64x | 80.000 | 31704.000 | 76 / 77 | 21914 / 3308 |
| todictionary | ToDictionary | Compiled | 6684.7 | 8330.2 | 6720.6 | 8361.9 | 1.24x | 22192.000 | 22192.000 | 74 / 75 | 11158 / 8957 |
| sum-selector | numeric terminals | Compiled | 327.6 | 7177.3 | 341.6 | 7192.2 | 21.06x | 0.000 | 32.000 | 71 / 75 | 228443 / 10449 |
| average-selector | numeric terminals | Compiled | 566.0 | 7798.9 | 569.7 | 7810.4 | 13.71x | 0.000 | 32.000 | 76 / 75 | 133572 / 10019 |
| max-selector | numeric terminals | Compiled | 1342.5 | 7559.3 | 1345.1 | 7568.2 | 5.63x | 0.000 | 32.000 | 75 / 75 | 55160 / 9902 |
| any-predicate | search terminals | Compiled | 72.9 | 510.9 | 73.1 | 511.3 | 7.00x | 0.000 | 0.000 | 76 / 75 | 1033180 / 146827 |
| first-predicate | search terminals | Compiled | 45.1 | 472.4 | 45.2 | 474.2 | 10.50x | 0.000 | 0.000 | 75 / 75 | 1660905 / 158187 |
| count-predicate | search terminals | Compiled | 164.1 | 1769.5 | 164.4 | 1771.4 | 10.78x | 0.000 | 0.000 | 71 / 75 | 428691 / 42365 |
| aggregate-seed | search terminals | Compiled | 334.2 | 1561.2 | 341.3 | 1561.9 | 4.58x | 0.000 | 0.000 | 73 / 73 | 219223 / 46626 |
| append-sum | kept on the BCL | Compiled | 967.6 | 14990.3 | 1010.5 | 15016.4 | 14.86x | 0.000 | 88.000 | 76 / 75 | 73576 / 4979 |
| union-sum | kept on the BCL | Compiled | 12742.6 | 30330.7 | 12774.1 | 30582.8 | 2.39x | 256.000 | 58696.000 | 75 / 75 | 5882 / 2377 |
| sequenceequal | kept on the BCL | Compiled | 5.3 | 79.7 | 5.3 | 80.0 | 15.14x | 0.000 | 120.000 | 75 / 76 | 14208026 / 944028 |
| tolookup-count | kept on the BCL | Compiled | 11504.0 | 14768.2 | 11584.1 | 14910.2 | 1.29x | 12992.000 | 13024.000 | 75 / 75 | 6498 / 5021 |
| chunk-count | kept on the BCL | Compiled | 3.7 | 1448.6 | 3.7 | 1464.6 | 390.76x | 0.000 | 6464.000 | 75 / 75 | 20125574 / 51435 |

## Change since the previous report

Previous report: commit 3074e546f4e58e2db8096c20c0140a74f0001859, run 48049532878 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 13.94x -> 13.95x | 5.57x -> 5.56x | 0.000 -> 0.000 |
| where-captured-count | 10.80x -> 10.81x | 6.98x -> 6.98x | 0.000 -> 0.000 |
| select-captured-sum | 25.46x -> 25.25x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 11.18x -> 11.19x | 6.05x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 6.63x -> 6.85x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 27.27x -> 27.08x | 25.39x -> 25.45x | 0.000 -> 0.000 |
| distinct-toarray | 7.24x -> 6.52x | 4.74x -> 4.75x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.50x -> 6.44x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 6.76x -> 5.36x | 4.36x -> 4.37x | 192.000 -> 192.000 |
| union-toarray | 6.61x -> 5.59x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.47x -> 5.46x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.46x -> 6.30x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 7.32x -> 7.05x | 4.29x -> 4.30x | 496.000 -> 496.000 |
| groupby-count | 6.91x -> 6.64x | 4.21x -> 4.22x | 80.000 -> 80.000 |
| todictionary | 1.22x -> 1.24x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 23.01x -> 21.06x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 13.83x -> 13.71x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.86x -> 5.63x | 2.89x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 7.00x -> 7.00x | 4.25x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 10.47x -> 10.50x | 4.78x -> 4.50x | 0.000 -> 0.000 |
| count-predicate | 16.42x -> 10.78x | 7.02x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 4.81x -> 4.58x | 2.19x -> 2.21x | 0.000 -> 0.000 |
| append-sum | 15.72x -> 14.86x | 6.00x -> 6.00x | 0.000 -> 0.000 |
| union-sum | 2.98x -> 2.39x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 15.76x -> 15.14x | 9.60x -> 10.48x | 0.000 -> 0.000 |
| tolookup-count | 1.28x -> 1.29x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 440.18x -> 390.76x | 470.08x -> 473.19x | 0.000 -> 0.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

None.

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15070 | 83721 | 5.56x |
| where-captured-count | 1799 | 12552 | 6.98x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15627 | 94599 | 6.05x |
| orderby-toarray | 77317 | 548131 | 7.09x |
| orderby-first | 18999 | 483486 | 25.45x |
| distinct-toarray | 48939 | 232223 | 4.75x |
| intersect-toarray | 48870 | 185860 | 3.80x |
| except-count | 47732 | 208428 | 4.37x |
| union-toarray | 72519 | 297938 | 4.11x |
| join-toarray | 115797 | 389187 | 3.36x |
| join-count | 90273 | 370360 | 4.10x |
| groupby-select-key | 50753 | 217995 | 4.30x |
| groupby-count | 48429 | 204291 | 4.22x |
| todictionary | 86476 | 101702 | 1.18x |
| sum-selector | 7030 | 46127 | 6.56x |
| average-selector | 10047 | 47138 | 4.69x |
| max-selector | 19015 | 55136 | 2.90x |
| any-predicate | 923 | 3920 | 4.25x |
| first-predicate | 785 | 3535 | 4.50x |
| count-predicate | 1795 | 12556 | 7.00x |
| aggregate-seed | 5024 | 11093 | 2.21x |
| append-sum | 16061 | 96399 | 6.00x |
| union-sum | 112926 | 290239 | 2.57x |
| sequenceequal | 60 | 629 | 10.48x |
| tolookup-count | 105921 | 147092 | 1.39x |
| chunk-count | 34 | 16030 | 473.19x |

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
