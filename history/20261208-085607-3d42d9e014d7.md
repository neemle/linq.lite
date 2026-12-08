# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 3d42d9e014d7e3f37ffdbf8a831f83df7a8b654b
- run: 48018942781 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 08:56:06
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
| where-select-sum | filter/project/aggregate | Compiled | 963.0 | 13820.4 | 965.6 | 14128.0 | 14.63x | 0.000 | 144.000 | 75 / 75 | 77588 / 5311 |
| where-captured-count | filter/project/aggregate | Compiled | 89.1 | 1776.1 | 89.3 | 1776.7 | 19.89x | 0.000 | 0.000 | 74 / 75 | 828496 / 42242 |
| select-captured-sum | filter/project/aggregate | Compiled | 504.9 | 14087.8 | 505.1 | 14108.9 | 27.93x | 0.000 | 88.000 | 74 / 75 | 147790 / 5321 |
| where-select-toarray | filter/project/aggregate | Compiled | 1432.1 | 17043.9 | 1445.5 | 17062.1 | 11.80x | 2024.000 | 2168.000 | 73 / 75 | 51218 / 4378 |
| orderby-toarray | sort | Compiled | 5711.7 | 40237.3 | 5735.6 | 40446.6 | 7.05x | 4024.000 | 16288.000 | 75 / 74 | 13084 / 1831 |
| orderby-first | sort | Compiled | 1169.1 | 31872.8 | 1170.4 | 32155.2 | 27.47x | 0.000 | 12264.000 | 73 / 75 | 63568 / 2332 |
| distinct-toarray | set operators | Compiled | 3989.5 | 25659.0 | 4082.9 | 25810.9 | 6.32x | 4216.000 | 62680.000 | 66 / 73 | 18159 / 2904 |
| intersect-toarray | set operators | Compiled | 3483.4 | 20977.6 | 3493.0 | 22066.4 | 6.32x | 2216.000 | 10640.000 | 75 / 77 | 21397 / 3474 |
| except-count | set operators | Compiled | 3468.0 | 19205.8 | 3476.1 | 19340.5 | 5.56x | 192.000 | 26320.000 | 75 / 73 | 21588 / 3794 |
| union-toarray | set operators | Compiled | 5669.4 | 32621.6 | 5684.4 | 33369.8 | 5.87x | 4216.000 | 62720.000 | 73 / 77 | 12923 / 2306 |
| join-toarray | join | Compiled | 8722.7 | 47006.0 | 8796.1 | 47619.3 | 5.41x | 10168.000 | 56536.000 | 75 / 73 | 8572 / 1571 |
| join-count | join | Compiled | 6384.5 | 40679.4 | 6411.8 | 40915.7 | 6.38x | 6144.000 | 52512.000 | 74 / 74 | 11591 / 1820 |
| groupby-select-key | group-by | Compiled | 6267.1 | 24449.8 | 6346.9 | 24693.8 | 3.89x | 6416.000 | 32176.000 | 74 / 73 | 11746 / 2931 |
| groupby-count | group-by | Compiled | 5520.9 | 21743.6 | 5581.4 | 22232.8 | 3.98x | 6000.000 | 31704.000 | 75 / 74 | 13590 / 3273 |
| todictionary | ToDictionary | Compiled | 6062.6 | 8477.7 | 6140.4 | 8525.1 | 1.39x | 22192.000 | 22192.000 | 75 / 72 | 12210 / 8911 |
| sum-selector | numeric terminals | Compiled | 324.6 | 7168.2 | 325.3 | 7184.8 | 22.09x | 0.000 | 32.000 | 75 / 75 | 231278 / 10405 |
| average-selector | numeric terminals | Compiled | 566.7 | 7489.1 | 567.2 | 7496.0 | 13.21x | 0.000 | 32.000 | 75 / 75 | 132469 / 10009 |
| max-selector | numeric terminals | Compiled | 1342.9 | 7560.8 | 1343.7 | 7573.6 | 5.64x | 0.000 | 32.000 | 75 / 75 | 55772 / 9908 |
| any-predicate | search terminals | Compiled | 73.0 | 510.8 | 73.0 | 511.1 | 7.00x | 0.000 | 0.000 | 75 / 71 | 1033951 / 146653 |
| first-predicate | search terminals | Compiled | 45.1 | 472.0 | 45.2 | 472.3 | 10.44x | 0.000 | 0.000 | 75 / 75 | 1659461 / 158854 |
| count-predicate | search terminals | Compiled | 164.2 | 1769.0 | 164.3 | 1770.8 | 10.78x | 0.000 | 0.000 | 75 / 75 | 456926 / 42398 |
| aggregate-seed | search terminals | Compiled | 324.2 | 1559.8 | 324.5 | 1561.5 | 4.81x | 0.000 | 0.000 | 75 / 75 | 231550 / 47957 |
| append-sum | kept on the BCL | Compiled | 5940.7 | 14990.2 | 6245.0 | 14997.0 | 2.40x | 32.000 | 88.000 | 76 / 75 | 12240 / 4704 |
| union-sum | kept on the BCL | Compiled | 12091.3 | 30741.8 | 12441.9 | 31101.1 | 2.50x | 256.000 | 58696.000 | 74 / 76 | 5974 / 2402 |
| sequenceequal | kept on the BCL | Compiled | 5.0 | 80.9 | 5.0 | 81.3 | 16.34x | 0.000 | 120.000 | 75 / 74 | 15102418 / 907935 |
| tolookup-count | kept on the BCL | Compiled | 11599.7 | 14965.0 | 11663.2 | 15018.2 | 1.29x | 12992.000 | 13024.000 | 74 / 75 | 6411 / 4989 |
| chunk-count | kept on the BCL | Compiled | 3.7 | 1466.1 | 3.7 | 1480.1 | 396.60x | 0.000 | 6464.000 | 75 / 75 | 20124030 / 50466 |

## Change since the previous report

Previous report: commit 1a63e50e38a2d62bb12c3e9b217f0e30dd01608b, run 48015555475 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 14.33x -> 14.63x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 10.67x -> 19.89x | 7.01x -> 7.00x | 0.000 -> 0.000 |
| select-captured-sum | 27.93x -> 27.93x | 10.64x -> 10.64x | 0.000 -> 0.000 |
| where-select-toarray | 14.40x -> 11.80x | 6.06x -> 6.05x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.66x -> 7.05x | 7.10x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 27.26x -> 27.47x | 25.39x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 6.41x -> 6.32x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.75x -> 6.32x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.89x -> 5.56x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 5.70x -> 5.87x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 5.54x -> 5.41x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 6.47x -> 6.38x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 4.39x -> 3.89x | 2.54x -> 2.54x | 6416.000 -> 6416.000 |
| groupby-count | 4.26x -> 3.98x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.04x -> 1.39x | 1.17x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.76x -> 22.09x | 6.56x -> 6.57x | 0.000 -> 0.000 |
| average-selector | 12.64x -> 13.21x | 4.68x -> 4.67x | 0.000 -> 0.000 |
| max-selector | 5.64x -> 5.64x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 9.45x -> 7.00x | 4.24x -> 4.25x | 0.000 -> 0.000 |
| first-predicate | 10.60x -> 10.44x | 4.69x -> 4.55x | 0.000 -> 0.000 |
| count-predicate | 19.09x -> 10.78x | 7.02x -> 7.02x | 0.000 -> 0.000 |
| aggregate-seed | 4.34x -> 4.81x | 2.20x -> 2.22x | 0.000 -> 0.000 |
| append-sum | 2.48x -> 2.40x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 2.36x -> 2.50x | 2.57x -> 2.57x | 256.000 -> 256.000 |
| sequenceequal | 20.40x -> 16.34x | 6.56x -> 6.98x | 0.000 -> 0.000 |
| tolookup-count | 1.26x -> 1.29x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 0.94x -> 396.60x | 1.00x -> 409.84x | 6464.000 -> 0.000 |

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
| where-captured-count | 1794 | 12557 | 7.00x |
| select-captured-sum | 8028 | 85382 | 10.64x |
| where-select-toarray | 15627 | 94599 | 6.05x |
| orderby-toarray | 77284 | 548094 | 7.09x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 48944 | 232223 | 4.74x |
| intersect-toarray | 48865 | 185860 | 3.80x |
| except-count | 47774 | 208422 | 4.36x |
| union-toarray | 72487 | 297901 | 4.11x |
| join-toarray | 115755 | 389187 | 3.36x |
| join-count | 90278 | 370360 | 4.10x |
| groupby-select-key | 85792 | 217990 | 2.54x |
| groupby-count | 80587 | 204286 | 2.53x |
| todictionary | 86514 | 101665 | 1.18x |
| sum-selector | 7025 | 46127 | 6.57x |
| average-selector | 10079 | 47102 | 4.67x |
| max-selector | 19011 | 55137 | 2.90x |
| any-predicate | 923 | 3920 | 4.25x |
| first-predicate | 784 | 3571 | 4.55x |
| count-predicate | 1790 | 12556 | 7.02x |
| aggregate-seed | 4987 | 11093 | 2.22x |
| append-sum | 46114 | 96404 | 2.09x |
| union-sum | 112894 | 290234 | 2.57x |
| sequenceequal | 100 | 697 | 6.98x |
| tolookup-count | 105916 | 147092 | 1.39x |
| chunk-count | 39 | 16025 | 409.84x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 3028 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query22 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 276 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 189 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 158 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 114 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 78 |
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
| LinqLiteDemo_LinqLiteGenerated__Query13 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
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
