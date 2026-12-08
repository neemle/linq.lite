# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 696a0cdd2f00cb70b7006e0cd24b61cc0185040f
- run: 47960480637 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 01:27:44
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
| where-select-sum | filter/project/aggregate | Compiled | 1002.5 | 14107.0 | 1004.1 | 14132.0 | 14.07x | 0.000 | 144.000 | 71 / 75 | 74666 / 5277 |
| where-captured-count | filter/project/aggregate | Compiled | 575.4 | 1775.1 | 600.3 | 1778.7 | 2.96x | 0.000 | 0.000 | 76 / 75 | 126737 / 42232 |
| select-captured-sum | filter/project/aggregate | Compiled | 554.6 | 14096.7 | 555.0 | 14143.1 | 25.48x | 0.000 | 88.000 | 72 / 75 | 129190 / 4978 |
| where-select-toarray | filter/project/aggregate | Compiled | 1450.6 | 16674.5 | 1474.4 | 16721.9 | 11.34x | 2024.000 | 2168.000 | 75 / 57 | 50616 / 3400 |
| orderby-toarray | sort | Compiled | 29248.6 | 40152.2 | 29573.2 | 40365.5 | 1.36x | 8096.000 | 16288.000 | 75 / 75 | 2546 / 1857 |
| orderby-first | sort | Compiled | 1169.9 | 31838.9 | 1172.3 | 31959.2 | 27.26x | 0.000 | 12264.000 | 74 / 74 | 63537 / 2335 |
| distinct-toarray | set operators | Compiled | 6774.6 | 25019.2 | 6845.6 | 25523.0 | 3.73x | 21792.000 | 62680.000 | 73 / 74 | 11109 / 2801 |
| intersect-toarray | set operators | Compiled | 10643.6 | 20935.3 | 10699.0 | 22150.2 | 2.07x | 10512.000 | 10640.000 | 75 / 75 | 7048 / 3305 |
| except-count | set operators | Compiled | 11975.8 | 19360.8 | 12112.5 | 19599.9 | 1.62x | 26192.000 | 26320.000 | 75 / 75 | 6211 / 3767 |
| union-toarray | set operators | Compiled | 15760.6 | 32310.1 | 15896.3 | 32807.8 | 2.06x | 62688.000 | 62720.000 | 73 / 74 | 4557 / 2248 |
| join-toarray | join | Compiled | 26382.0 | 47094.5 | 26651.6 | 47398.0 | 1.78x | 56312.000 | 56536.000 | 74 / 73 | 2847 / 1542 |
| join-count | join | Compiled | 23415.1 | 40801.3 | 23800.2 | 41077.8 | 1.73x | 52288.000 | 52512.000 | 76 / 76 | 3211 / 1830 |
| groupby-select-key | group-by | Compiled | 17265.1 | 24697.8 | 17414.4 | 25031.5 | 1.44x | 32016.000 | 32176.000 | 74 / 75 | 4260 / 2978 |
| groupby-count | group-by | Compiled | 5517.9 | 21886.4 | 5574.8 | 22226.1 | 3.99x | 6000.000 | 31704.000 | 75 / 75 | 13396 / 3385 |
| todictionary | ToDictionary | Compiled | 6063.5 | 8586.3 | 6190.2 | 8699.4 | 1.41x | 22192.000 | 22192.000 | 75 / 74 | 12091 / 8407 |
| sum-selector | numeric terminals | Compiled | 324.7 | 7173.0 | 325.0 | 7415.0 | 22.82x | 0.000 | 32.000 | 75 / 77 | 229896 / 10371 |
| average-selector | numeric terminals | Compiled | 564.6 | 7797.8 | 565.3 | 7809.4 | 13.81x | 0.000 | 32.000 | 75 / 75 | 133432 / 8591 |
| max-selector | numeric terminals | Compiled | 1343.2 | 7747.6 | 1345.4 | 7878.0 | 5.86x | 0.000 | 32.000 | 75 / 75 | 55706 / 9524 |
| any-predicate | search terminals | Compiled | 113.2 | 510.8 | 113.4 | 511.5 | 4.51x | 0.000 | 0.000 | 75 / 75 | 659284 / 146828 |
| first-predicate | search terminals | Compiled | 90.1 | 472.1 | 90.2 | 472.7 | 5.24x | 0.000 | 0.000 | 75 / 75 | 826959 / 158780 |
| count-predicate | search terminals | Compiled | 582.9 | 1769.6 | 600.7 | 1772.0 | 2.95x | 0.000 | 0.000 | 73 / 75 | 122866 / 42267 |
| aggregate-seed | search terminals | Compiled | 324.7 | 1560.9 | 325.1 | 1561.6 | 4.80x | 0.000 | 0.000 | 75 / 71 | 231092 / 48060 |
| append-sum | kept on the BCL | Compiled | 6862.4 | 14988.5 | 6875.6 | 15013.0 | 2.18x | 32.000 | 88.000 | 75 / 75 | 10932 / 4985 |
| union-sum | kept on the BCL | Compiled | 22143.7 | 30613.1 | 22620.5 | 30932.6 | 1.37x | 58688.000 | 58696.000 | 76 / 74 | 3363 / 2412 |
| sequenceequal | kept on the BCL | Compiled | 5.0 | 80.6 | 5.0 | 81.0 | 16.29x | 0.000 | 120.000 | 75 / 75 | 15039313 / 917511 |
| tolookup-count | kept on the BCL | Compiled | 11682.1 | 14897.3 | 11777.5 | 14973.1 | 1.27x | 12992.000 | 13024.000 | 75 / 73 | 6373 / 4942 |
| chunk-count | kept on the BCL | Fallback | 1443.3 | 1475.6 | 1457.4 | 1490.8 | 1.02x | 6464.000 | 6464.000 | 75 / 74 | 51878 / 49678 |

## Change since the previous report

Previous report: commit 2a9dd4c9318cf51d3a696c8f55badb7f4dabcdf7, run 47958804252 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.31x -> 14.07x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 2.15x -> 2.96x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 21.75x -> 25.48x | 10.63x -> 10.62x | 0.000 -> 0.000 |
| where-select-toarray | 10.58x -> 11.34x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.42x -> 1.36x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 28.38x -> 27.26x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.60x -> 3.73x | 2.31x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 1.96x -> 2.07x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.59x -> 1.62x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 1.90x -> 2.06x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.81x -> 1.78x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.67x -> 1.73x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.60x -> 1.44x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.37x -> 3.99x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.29x -> 1.41x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.89x -> 22.82x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 11.50x -> 13.81x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.47x -> 5.86x | 2.90x -> 2.89x | 0.000 -> 0.000 |
| any-predicate | 3.55x -> 4.51x | 2.39x -> 2.42x | 0.000 -> 0.000 |
| first-predicate | 4.37x -> 5.24x | 2.33x -> 2.35x | 0.000 -> 0.000 |
| count-predicate | 1.98x -> 2.95x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 3.80x -> 4.80x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.06x -> 2.18x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.34x -> 1.37x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 17.45x -> 16.29x | 10.44x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.56x -> 1.27x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 1.02x -> 1.02x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.02x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83694 | 5.57x |
| where-captured-count | 5530 | 12557 | 2.27x |
| select-captured-sum | 8038 | 85377 | 10.62x |
| where-select-toarray | 15619 | 94604 | 6.06x |
| orderby-toarray | 332068 | 548126 | 1.65x |
| orderby-first | 19036 | 483481 | 25.40x |
| distinct-toarray | 100739 | 232218 | 2.31x |
| intersect-toarray | 130098 | 185829 | 1.43x |
| except-count | 151904 | 208418 | 1.37x |
| union-toarray | 200250 | 297974 | 1.49x |
| join-toarray | 271353 | 389187 | 1.43x |
| join-count | 245592 | 370360 | 1.51x |
| groupby-select-key | 168184 | 217990 | 1.30x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 7028 | 46127 | 6.56x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55100 | 2.89x |
| any-predicate | 1633 | 3952 | 2.42x |
| first-predicate | 1518 | 3571 | 2.35x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 5026 | 11056 | 2.20x |
| append-sum | 46152 | 96441 | 2.09x |
| union-sum | 242457 | 290234 | 1.20x |
| sequenceequal | 63 | 661 | 10.44x |
| tolookup-count | 105965 | 147092 | 1.39x |
| chunk-count | 16021 | 15993 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2520 instructions in 41 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query15 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query21 | 222 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 176 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query13 | 134 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 130 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__GetGrouping | 120 |
| LinqLiteDemo_LinqLiteGenerated__Query18 | 106 |
| LinqLiteDemo_LinqLiteGenerated__Query22 | 89 |
| LinqLiteDemo_LinqLiteGenerated__Query3 | 78 |
| LinqLiteDemo_LinqLiteGenerated__Query0 | 70 |
| LinqLiteDemo_LinqLiteGenerated__Query19 | 60 |
| LinqLiteDemo_LinqLiteGenerated__Query1 | 56 |
| LinqLiteDemo_LinqLiteGenerated__Query20 | 54 |
| LinqLiteDemo_LinqLiteGenerated__Query11 | 53 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__ToString | 53 |
| LinqLiteDemo_LinqLiteGenerated__Query8 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 51 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__MoveNext | 48 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__Grow | 45 |
| LinqLiteDemo_LinqLiteArrayBuilder_1<Int32>__ToArray | 43 |
| LinqLiteDemo_LinqLiteGenerated__Query6 | 35 |
| LinqLiteDemo_LinqLiteGenerated__Query25 | 34 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__Add | 31 |
| LinqLiteDemo_LinqLiteGenerated__Query23 | 25 |
| LinqLiteDemo_LinqLiteLookup_2_Enumerator<Int32__Int32>__MoveNext | 25 |
| LinqLiteDemo_LinqLiteGenerated__Query7 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query10 | 24 |
| LinqLiteDemo_LinqLiteGenerated__Query5 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query24 | 21 |
| LinqLiteDemo_LinqLiteGenerated__Query4 | 20 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__GetEnumerator | 18 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator | 17 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__HashOf | 5 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__15<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
