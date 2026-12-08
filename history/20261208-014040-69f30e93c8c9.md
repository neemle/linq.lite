# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 69f30e93c8c92ae763eb633adbafc8f04f9970cb
- run: 47962129783 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 01:40:40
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
| where-select-sum | filter/project/aggregate | Compiled | 880.5 | 11348.1 | 882.3 | 11384.4 | 12.90x | 0.000 | 144.000 | 75 / 68 | 84968 / 5740 |
| where-captured-count | filter/project/aggregate | Compiled | 496.5 | 1536.0 | 511.4 | 1537.5 | 3.01x | 0.000 | 0.000 | 74 / 75 | 144798 / 48777 |
| select-captured-sum | filter/project/aggregate | Compiled | 443.2 | 13209.2 | 444.0 | 13320.4 | 30.00x | 0.000 | 88.000 | 74 / 76 | 168608 / 5569 |
| where-select-toarray | filter/project/aggregate | Compiled | 1061.8 | 14747.4 | 1098.0 | 15220.1 | 13.86x | 2024.000 | 2168.000 | 75 / 75 | 69682 / 5074 |
| orderby-toarray | sort | Compiled | 25065.4 | 33862.2 | 25150.5 | 34581.1 | 1.37x | 8096.000 | 16288.000 | 75 / 75 | 2980 / 2150 |
| orderby-first | sort | Compiled | 1005.0 | 27362.9 | 1005.4 | 27519.7 | 27.37x | 0.000 | 12264.000 | 75 / 72 | 74603 / 2743 |
| distinct-toarray | set operators | Compiled | 5824.4 | 20813.5 | 5887.8 | 21265.5 | 3.61x | 21792.000 | 62680.000 | 71 / 74 | 12034 / 3392 |
| intersect-toarray | set operators | Compiled | 7916.3 | 18752.5 | 7966.7 | 18884.2 | 2.37x | 10512.000 | 10640.000 | 75 / 74 | 9374 / 3939 |
| except-count | set operators | Compiled | 9024.0 | 17322.9 | 9107.7 | 17582.6 | 1.93x | 26192.000 | 26320.000 | 70 / 75 | 8181 / 4294 |
| union-toarray | set operators | Compiled | 12195.0 | 28423.6 | 12244.7 | 28743.4 | 2.35x | 62688.000 | 62720.000 | 71 / 72 | 5794 / 2509 |
| join-toarray | join | Compiled | 20467.1 | 38917.5 | 20560.5 | 39719.7 | 1.93x | 56312.000 | 56536.000 | 71 / 73 | 3452 / 1864 |
| join-count | join | Compiled | 17786.9 | 34844.7 | 18067.4 | 35068.0 | 1.94x | 52288.000 | 52512.000 | 75 / 73 | 4227 / 2107 |
| groupby-select-key | group-by | Compiled | 13978.2 | 19858.6 | 14089.3 | 20332.4 | 1.44x | 32016.000 | 32176.000 | 73 / 73 | 5361 / 3477 |
| groupby-count | group-by | Compiled | 4280.3 | 18293.7 | 4297.8 | 18528.1 | 4.31x | 6000.000 | 31704.000 | 72 / 74 | 16780 / 3622 |
| todictionary | ToDictionary | Compiled | 6556.8 | 6641.4 | 6586.2 | 6676.6 | 1.01x | 22192.000 | 22192.000 | 74 / 75 | 10934 / 11272 |
| sum-selector | numeric terminals | Compiled | 420.8 | 6572.7 | 421.2 | 6848.2 | 16.26x | 0.000 | 32.000 | 76 / 76 | 181491 / 11404 |
| average-selector | numeric terminals | Compiled | 520.4 | 6575.4 | 520.9 | 6578.8 | 12.63x | 0.000 | 32.000 | 75 / 75 | 143470 / 11402 |
| max-selector | numeric terminals | Compiled | 1216.2 | 6863.2 | 1217.5 | 6866.7 | 5.64x | 0.000 | 32.000 | 75 / 75 | 61221 / 10905 |
| any-predicate | search terminals | Compiled | 100.2 | 448.0 | 102.8 | 448.5 | 4.36x | 0.000 | 0.000 | 70 / 75 | 668500 / 167389 |
| first-predicate | search terminals | Compiled | 71.9 | 414.8 | 72.1 | 415.3 | 5.76x | 0.000 | 0.000 | 75 / 75 | 1042747 / 180871 |
| count-predicate | search terminals | Compiled | 493.6 | 1536.2 | 511.0 | 1537.0 | 3.01x | 0.000 | 0.000 | 73 / 75 | 152400 / 48829 |
| aggregate-seed | search terminals | Compiled | 284.2 | 1369.9 | 285.3 | 1371.5 | 4.81x | 0.000 | 0.000 | 75 / 75 | 264476 / 54738 |
| append-sum | kept on the BCL | Compiled | 6022.9 | 15067.7 | 6026.9 | 15077.9 | 2.50x | 32.000 | 88.000 | 75 / 73 | 12395 / 4739 |
| union-sum | kept on the BCL | Compiled | 16523.5 | 24430.8 | 16821.1 | 24534.8 | 1.46x | 58688.000 | 58696.000 | 74 / 73 | 4371 / 2968 |
| sequenceequal | kept on the BCL | Compiled | 3.3 | 72.4 | 3.3 | 72.7 | 21.91x | 0.000 | 120.000 | 76 / 74 | 22906926 / 1003593 |
| tolookup-count | kept on the BCL | Compiled | 10249.5 | 12591.1 | 10287.8 | 12711.3 | 1.24x | 12992.000 | 13024.000 | 74 / 74 | 7175 / 5867 |
| chunk-count | kept on the BCL | Fallback | 1063.7 | 1125.4 | 1086.9 | 1163.3 | 1.07x | 6464.000 | 6464.000 | 75 / 71 | 69039 / 61381 |

## Change since the previous report

Previous report: commit 696a0cdd2f00cb70b7006e0cd24b61cc0185040f, run 47960480637 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 14.07x -> 12.90x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 2.96x -> 3.01x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 25.48x -> 30.00x | 10.62x -> 10.62x | 0.000 -> 0.000 |
| where-select-toarray | 11.34x -> 13.86x | 6.06x -> 6.07x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.36x -> 1.37x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 27.26x -> 27.37x | 25.40x -> 25.45x | 0.000 -> 0.000 |
| distinct-toarray | 3.73x -> 3.61x | 2.31x -> 2.30x | 21792.000 -> 21792.000 |
| intersect-toarray | 2.07x -> 2.37x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.62x -> 1.93x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 2.06x -> 2.35x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.78x -> 1.93x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.73x -> 1.94x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.44x -> 1.44x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 3.99x -> 4.31x | 2.53x -> 2.54x | 6000.000 -> 6000.000 |
| todictionary | 1.41x -> 1.01x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 22.82x -> 16.26x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 13.81x -> 12.63x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.86x -> 5.64x | 2.89x -> 2.89x | 0.000 -> 0.000 |
| any-predicate | 4.51x -> 4.36x | 2.42x -> 2.39x | 0.000 -> 0.000 |
| first-predicate | 5.24x -> 5.76x | 2.35x -> 2.27x | 0.000 -> 0.000 |
| count-predicate | 2.95x -> 3.01x | 2.27x -> 2.25x | 0.000 -> 0.000 |
| aggregate-seed | 4.80x -> 4.81x | 2.20x -> 2.22x | 0.000 -> 0.000 |
| append-sum | 2.18x -> 2.50x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.37x -> 1.46x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 16.29x -> 21.91x | 10.44x -> 9.94x | 0.000 -> 0.000 |
| tolookup-count | 1.27x -> 1.24x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 1.02x -> 1.07x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- todictionary: compiled, speed-up 1.01x, bytes 22192.000 against 22192.000
- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.07x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 5530 | 12557 | 2.27x |
| select-captured-sum | 8038 | 85382 | 10.62x |
| where-select-toarray | 15581 | 94640 | 6.07x |
| orderby-toarray | 332062 | 548094 | 1.65x |
| orderby-first | 18999 | 483481 | 25.45x |
| distinct-toarray | 100771 | 232223 | 2.30x |
| intersect-toarray | 130135 | 185860 | 1.43x |
| except-count | 151904 | 208428 | 1.37x |
| union-toarray | 200256 | 297969 | 1.49x |
| join-toarray | 271348 | 389187 | 1.43x |
| join-count | 245596 | 370324 | 1.51x |
| groupby-select-key | 168147 | 218021 | 1.30x |
| groupby-count | 80552 | 204255 | 2.54x |
| todictionary | 86522 | 101702 | 1.18x |
| sum-selector | 7033 | 46127 | 6.56x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55105 | 2.89x |
| any-predicate | 1638 | 3920 | 2.39x |
| first-predicate | 1556 | 3535 | 2.27x |
| count-predicate | 5566 | 12551 | 2.25x |
| aggregate-seed | 4989 | 11061 | 2.22x |
| append-sum | 46152 | 96404 | 2.09x |
| union-sum | 242425 | 290234 | 1.20x |
| sequenceequal | 63 | 629 | 9.94x |
| tolookup-count | 105960 | 147092 | 1.39x |
| chunk-count | 16058 | 16025 | 1.00x |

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
