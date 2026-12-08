# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 1a63e50e38a2d62bb12c3e9b217f0e30dd01608b
- run: 48015555475 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 08:16:34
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
| where-select-sum | filter/project/aggregate | Compiled | 880.2 | 12598.9 | 881.7 | 12636.6 | 14.33x | 0.000 | 144.000 | 75 / 75 | 84953 / 5934 |
| where-captured-count | filter/project/aggregate | Compiled | 143.9 | 1536.6 | 144.2 | 1538.0 | 10.67x | 0.000 | 0.000 | 75 / 75 | 517307 / 48786 |
| select-captured-sum | filter/project/aggregate | Compiled | 443.2 | 11839.7 | 443.6 | 12389.6 | 27.93x | 0.000 | 88.000 | 75 / 70 | 169182 / 5387 |
| where-select-toarray | filter/project/aggregate | Compiled | 1029.8 | 14823.2 | 1033.7 | 14886.2 | 14.40x | 2024.000 | 2168.000 | 75 / 75 | 72092 / 4834 |
| orderby-toarray | sort | Compiled | 4444.0 | 33918.4 | 4457.9 | 34147.4 | 7.66x | 4024.000 | 16288.000 | 75 / 74 | 16804 / 2175 |
| orderby-first | sort | Compiled | 1005.5 | 27347.7 | 1006.2 | 27425.0 | 27.26x | 0.000 | 12264.000 | 75 / 74 | 74569 / 2696 |
| distinct-toarray | set operators | Compiled | 3104.6 | 19205.0 | 3129.9 | 20064.2 | 6.41x | 4216.000 | 62680.000 | 75 / 73 | 23980 / 3752 |
| intersect-toarray | set operators | Compiled | 2652.4 | 17586.2 | 2667.7 | 18011.9 | 6.75x | 2216.000 | 10640.000 | 73 / 76 | 27381 / 4269 |
| except-count | set operators | Compiled | 2905.9 | 16336.9 | 2915.4 | 17167.6 | 5.89x | 192.000 | 26320.000 | 75 / 71 | 25806 / 4370 |
| union-toarray | set operators | Compiled | 4555.5 | 25750.7 | 4578.1 | 26081.9 | 5.70x | 4216.000 | 62720.000 | 75 / 71 | 16346 / 2609 |
| join-toarray | join | Compiled | 6796.5 | 37249.9 | 6824.6 | 37824.0 | 5.54x | 10168.000 | 56536.000 | 75 / 73 | 10990 / 1934 |
| join-count | join | Compiled | 5129.3 | 32757.5 | 5154.0 | 33362.6 | 6.47x | 6144.000 | 52512.000 | 75 / 73 | 14528 / 2189 |
| groupby-select-key | group-by | Compiled | 4704.6 | 20221.5 | 4718.6 | 20721.1 | 4.39x | 6416.000 | 32176.000 | 74 / 75 | 15658 / 3615 |
| groupby-count | group-by | Compiled | 4284.1 | 17833.2 | 4303.4 | 18323.3 | 4.26x | 6000.000 | 31704.000 | 75 / 72 | 17481 / 3907 |
| todictionary | ToDictionary | Compiled | 6343.7 | 6680.6 | 6474.0 | 6708.5 | 1.04x | 22192.000 | 22192.000 | 74 / 76 | 11024 / 11291 |
| sum-selector | numeric terminals | Compiled | 424.6 | 7114.8 | 424.8 | 7119.4 | 16.76x | 0.000 | 32.000 | 76 / 73 | 177998 / 9199 |
| average-selector | numeric terminals | Compiled | 520.2 | 6299.6 | 520.4 | 6575.5 | 12.64x | 0.000 | 32.000 | 75 / 75 | 143516 / 10129 |
| max-selector | numeric terminals | Compiled | 1215.2 | 6857.9 | 1216.9 | 6860.5 | 5.64x | 0.000 | 32.000 | 75 / 75 | 61893 / 9747 |
| any-predicate | search terminals | Compiled | 47.1 | 448.2 | 47.5 | 448.6 | 9.45x | 0.000 | 0.000 | 66 / 73 | 1581403 / 167445 |
| first-predicate | search terminals | Compiled | 39.1 | 414.5 | 39.2 | 415.2 | 10.60x | 0.000 | 0.000 | 75 / 72 | 1904110 / 174257 |
| count-predicate | search terminals | Compiled | 80.4 | 1535.4 | 80.6 | 1537.5 | 19.09x | 0.000 | 0.000 | 78 / 75 | 974938 / 48809 |
| aggregate-seed | search terminals | Compiled | 311.7 | 1370.1 | 315.9 | 1370.8 | 4.34x | 0.000 | 0.000 | 83 / 75 | 263263 / 54686 |
| append-sum | kept on the BCL | Compiled | 6295.0 | 15602.1 | 6298.3 | 15634.2 | 2.48x | 32.000 | 88.000 | 75 / 75 | 11911 / 4774 |
| union-sum | kept on the BCL | Compiled | 10186.2 | 24566.9 | 10578.2 | 24985.9 | 2.36x | 256.000 | 58696.000 | 75 / 74 | 7346 / 2876 |
| sequenceequal | kept on the BCL | Compiled | 3.5 | 69.4 | 3.6 | 72.5 | 20.40x | 0.000 | 120.000 | 75 / 73 | 21133898 / 1011790 |
| tolookup-count | kept on the BCL | Compiled | 10284.1 | 12691.5 | 10300.8 | 12972.6 | 1.26x | 12992.000 | 13024.000 | 75 / 75 | 7293 / 5796 |
| chunk-count | kept on the BCL | Fallback | 1174.5 | 1123.5 | 1207.7 | 1130.4 | 0.94x | 6464.000 | 6464.000 | 73 / 74 | 62642 / 66511 |

## Change since the previous report

Previous report: commit 7c8f37d7fe41d4c5a765d0d66015ba977334aa0d, run 48010371260 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 11.10x -> 14.33x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 14.46x -> 10.67x | 7.00x -> 7.01x | 0.000 -> 0.000 |
| select-captured-sum | 22.64x -> 27.93x | 10.67x -> 10.64x | 0.000 -> 0.000 |
| where-select-toarray | 14.72x -> 14.40x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.93x -> 7.66x | 7.09x -> 7.10x | 4024.000 -> 4024.000 |
| orderby-first | 27.63x -> 27.26x | 25.39x -> 25.39x | 0.000 -> 0.000 |
| distinct-toarray | 7.04x -> 6.41x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 6.14x -> 6.75x | 3.80x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 5.48x -> 5.89x | 4.37x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.82x -> 5.70x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 6.08x -> 5.54x | 3.36x -> 3.36x | 10168.000 -> 10168.000 |
| join-count | 7.13x -> 6.47x | 4.10x -> 4.10x | 6144.000 -> 6144.000 |
| groupby-select-key | 5.42x -> 4.39x | 2.54x -> 2.54x | 6416.000 -> 6416.000 |
| groupby-count | 5.20x -> 4.26x | 2.54x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.37x -> 1.04x | 1.18x -> 1.17x | 22192.000 -> 22192.000 |
| sum-selector | 15.14x -> 16.76x | 6.59x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 13.57x -> 12.64x | 4.71x -> 4.68x | 0.000 -> 0.000 |
| max-selector | 5.55x -> 5.64x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 13.34x -> 9.45x | 4.28x -> 4.24x | 0.000 -> 0.000 |
| first-predicate | 14.74x -> 10.60x | 4.78x -> 4.69x | 0.000 -> 0.000 |
| count-predicate | 13.94x -> 19.09x | 7.02x -> 7.02x | 0.000 -> 0.000 |
| aggregate-seed | 5.52x -> 4.34x | 2.21x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.14x -> 2.48x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.26x -> 2.36x | 1.20x -> 2.57x | 58688.000 -> 256.000 |
| sequenceequal | 16.59x -> 20.40x | 11.33x -> 6.56x | 0.000 -> 0.000 |
| tolookup-count | 1.78x -> 1.26x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 0.91x -> 0.94x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- todictionary: compiled, speed-up 1.04x, bytes 22192.000 against 22192.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.94x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83721 | 5.57x |
| where-captured-count | 1797 | 12594 | 7.01x |
| select-captured-sum | 8028 | 85418 | 10.64x |
| where-select-toarray | 15624 | 94635 | 6.06x |
| orderby-toarray | 77246 | 548094 | 7.10x |
| orderby-first | 19041 | 483454 | 25.39x |
| distinct-toarray | 48946 | 232223 | 4.74x |
| intersect-toarray | 48879 | 185860 | 3.80x |
| except-count | 47766 | 208422 | 4.36x |
| union-toarray | 72482 | 297943 | 4.11x |
| join-toarray | 115755 | 389192 | 3.36x |
| join-count | 90277 | 370365 | 4.10x |
| groupby-select-key | 85756 | 217990 | 2.54x |
| groupby-count | 80584 | 204223 | 2.53x |
| todictionary | 86554 | 101629 | 1.17x |
| sum-selector | 7028 | 46122 | 6.56x |
| average-selector | 10083 | 47143 | 4.68x |
| max-selector | 19040 | 55136 | 2.90x |
| any-predicate | 916 | 3884 | 4.24x |
| first-predicate | 746 | 3498 | 4.69x |
| count-predicate | 1790 | 12561 | 7.02x |
| aggregate-seed | 5021 | 11024 | 2.20x |
| append-sum | 46152 | 96404 | 2.09x |
| union-sum | 112895 | 290239 | 2.57x |
| sequenceequal | 101 | 661 | 6.56x |
| tolookup-count | 105997 | 147087 | 1.39x |
| chunk-count | 16054 | 16066 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2990 instructions in 40 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query21 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 276 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 189 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 158 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 124 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 122 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 114 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 78 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 75 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 62 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
