# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 5a77c9d88e008c9584534de3378cc7da30f7825b
- run: 47963618189 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 02:04:23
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
| where-select-sum | filter/project/aggregate | Compiled | 1144.0 | 9542.4 | 1151.3 | 9557.5 | 8.30x | 0.000 | 144.000 | 73 / 75 | 64947 / 7824 |
| where-captured-count | filter/project/aggregate | Compiled | 656.3 | 1433.4 | 663.2 | 1436.6 | 2.17x | 0.000 | 0.000 | 74 / 75 | 110848 / 52280 |
| select-captured-sum | filter/project/aggregate | Compiled | 422.6 | 9199.1 | 423.3 | 9209.8 | 21.76x | 0.000 | 88.000 | 75 / 74 | 176513 / 8058 |
| where-select-toarray | filter/project/aggregate | Compiled | 1168.6 | 12069.4 | 1175.4 | 12107.0 | 10.30x | 2024.000 | 2168.000 | 51 / 75 | 43237 / 6116 |
| orderby-toarray | sort | Compiled | 20098.5 | 28610.3 | 20342.6 | 28728.4 | 1.41x | 8096.000 | 16288.000 | 74 / 73 | 3639 / 2543 |
| orderby-first | sort | Compiled | 790.4 | 23069.5 | 791.7 | 23214.6 | 29.32x | 0.000 | 12264.000 | 75 / 75 | 94216 / 3245 |
| distinct-toarray | set operators | Compiled | 6155.0 | 21987.2 | 6179.2 | 22179.8 | 3.59x | 21792.000 | 62680.000 | 74 / 74 | 11999 / 3418 |
| intersect-toarray | set operators | Compiled | 7738.4 | 15030.8 | 7766.7 | 15088.8 | 1.94x | 10512.000 | 10640.000 | 74 / 75 | 9561 / 4973 |
| except-count | set operators | Compiled | 9976.9 | 15030.4 | 10072.4 | 15064.3 | 1.50x | 26192.000 | 26320.000 | 74 / 75 | 7394 / 5008 |
| union-toarray | set operators | Compiled | 15648.7 | 26575.3 | 15743.8 | 26675.6 | 1.69x | 62688.000 | 62720.000 | 74 / 75 | 4731 / 2798 |
| join-toarray | join | Compiled | 19952.1 | 34189.3 | 20038.1 | 34269.0 | 1.71x | 56312.000 | 56536.000 | 75 / 75 | 3708 / 2187 |
| join-count | join | Compiled | 17951.8 | 28594.9 | 18051.8 | 28712.3 | 1.59x | 52288.000 | 52512.000 | 75 / 74 | 4165 / 2608 |
| groupby-select-key | group-by | Compiled | 13160.0 | 20343.8 | 13239.7 | 20410.1 | 1.54x | 32016.000 | 32176.000 | 75 / 75 | 5613 / 3692 |
| groupby-count | group-by | Compiled | 4092.6 | 18012.3 | 4120.3 | 18088.7 | 4.39x | 6000.000 | 31704.000 | 75 / 74 | 18194 / 4121 |
| todictionary | ToDictionary | Compiled | 5545.2 | 6687.7 | 5559.2 | 6716.8 | 1.21x | 22192.000 | 22192.000 | 74 / 74 | 13198 / 11031 |
| sum-selector | numeric terminals | Compiled | 277.9 | 4708.1 | 278.3 | 4721.9 | 16.97x | 0.000 | 32.000 | 75 / 74 | 268666 / 15978 |
| average-selector | numeric terminals | Compiled | 430.5 | 4963.0 | 431.3 | 4976.7 | 11.54x | 0.000 | 32.000 | 74 / 75 | 171967 / 15026 |
| max-selector | numeric terminals | Compiled | 921.7 | 5045.7 | 922.3 | 5057.7 | 5.48x | 0.000 | 32.000 | 75 / 75 | 81034 / 14835 |
| any-predicate | search terminals | Compiled | 97.1 | 347.2 | 97.4 | 348.2 | 3.58x | 0.000 | 0.000 | 75 / 75 | 771178 / 215018 |
| first-predicate | search terminals | Compiled | 75.4 | 331.7 | 75.5 | 333.8 | 4.42x | 0.000 | 0.000 | 75 / 75 | 990328 / 224438 |
| count-predicate | search terminals | Compiled | 642.0 | 1436.9 | 667.3 | 1443.0 | 2.16x | 0.000 | 0.000 | 75 / 74 | 102300 / 51580 |
| aggregate-seed | search terminals | Compiled | 275.4 | 1045.5 | 275.9 | 1046.8 | 3.79x | 0.000 | 0.000 | 75 / 75 | 272075 / 71500 |
| append-sum | kept on the BCL | Compiled | 4699.7 | 9701.4 | 4704.5 | 9710.8 | 2.06x | 32.000 | 88.000 | 75 / 73 | 15879 / 7512 |
| union-sum | kept on the BCL | Compiled | 19598.9 | 25410.0 | 19679.0 | 25862.2 | 1.31x | 58688.000 | 58696.000 | 74 / 74 | 3744 / 2897 |
| sequenceequal | kept on the BCL | Compiled | 3.2 | 59.2 | 3.3 | 59.3 | 18.05x | 0.000 | 120.000 | 73 / 74 | 22330716 / 1244287 |
| tolookup-count | kept on the BCL | Compiled | 6684.6 | 10156.2 | 6707.4 | 10185.4 | 1.52x | 12992.000 | 13024.000 | 75 / 74 | 11153 / 7307 |
| chunk-count | kept on the BCL | Fallback | 1221.2 | 1260.5 | 1235.6 | 1271.8 | 1.03x | 6464.000 | 6464.000 | 74 / 73 | 59407 / 57396 |

## Change since the previous report

Previous report: commit 69f30e93c8c92ae763eb633adbafc8f04f9970cb, run 47962129783 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 12.90x -> 8.30x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 3.01x -> 2.17x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 30.00x -> 21.76x | 10.62x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 13.86x -> 10.30x | 6.07x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.37x -> 1.41x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 27.37x -> 29.32x | 25.45x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.61x -> 3.59x | 2.30x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 2.37x -> 1.94x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.93x -> 1.50x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 2.35x -> 1.69x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.93x -> 1.71x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.94x -> 1.59x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.44x -> 1.54x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.31x -> 4.39x | 2.54x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.01x -> 1.21x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.26x -> 16.97x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 12.63x -> 11.54x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.64x -> 5.48x | 2.89x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 4.36x -> 3.58x | 2.39x -> 2.42x | 0.000 -> 0.000 |
| first-predicate | 5.76x -> 4.42x | 2.27x -> 2.33x | 0.000 -> 0.000 |
| count-predicate | 3.01x -> 2.16x | 2.25x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 4.81x -> 3.79x | 2.22x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.50x -> 2.06x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.46x -> 1.31x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 21.91x -> 18.05x | 9.94x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.24x -> 1.52x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 1.07x -> 1.03x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.03x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 5530 | 12557 | 2.27x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15619 | 94604 | 6.06x |
| orderby-toarray | 332068 | 548126 | 1.65x |
| orderby-first | 19036 | 483520 | 25.40x |
| distinct-toarray | 100739 | 232223 | 2.31x |
| intersect-toarray | 130103 | 185860 | 1.43x |
| except-count | 151942 | 208422 | 1.37x |
| union-toarray | 200250 | 297938 | 1.49x |
| join-toarray | 271353 | 389187 | 1.43x |
| join-count | 245596 | 370360 | 1.51x |
| groupby-select-key | 168189 | 217990 | 1.30x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 7028 | 46127 | 6.56x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55136 | 2.90x |
| any-predicate | 1638 | 3957 | 2.42x |
| first-predicate | 1518 | 3535 | 2.33x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 5026 | 11058 | 2.20x |
| append-sum | 46152 | 96404 | 2.09x |
| union-sum | 242457 | 290234 | 1.20x |
| sequenceequal | 63 | 661 | 10.44x |
| tolookup-count | 105960 | 147087 | 1.39x |
| chunk-count | 16021 | 16030 | 1.00x |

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
