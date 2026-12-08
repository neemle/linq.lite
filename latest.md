# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 8f1f59ff392419bd1a46a520f53ec75fcc879a24
- run: 47967129960 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 02:40:25
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: Intel(R) Xeon(R) Platinum 8370C CPU @ 2.80GHz, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 1168.8 | 10535.4 | 1170.7 | 10556.5 | 9.02x | 0.000 | 144.000 | 74 / 75 | 63134 / 7011 |
| where-captured-count | filter/project/aggregate | Compiled | 813.7 | 1761.2 | 815.4 | 1764.2 | 2.16x | 0.000 | 0.000 | 75 / 75 | 91373 / 42362 |
| select-captured-sum | filter/project/aggregate | Compiled | 668.2 | 10187.6 | 669.0 | 10206.0 | 15.25x | 0.000 | 88.000 | 74 / 75 | 110744 / 7356 |
| where-select-toarray | filter/project/aggregate | Compiled | 1374.6 | 13867.7 | 1383.5 | 13883.1 | 10.04x | 2024.000 | 2168.000 | 74 / 73 | 54649 / 5213 |
| orderby-toarray | sort | Compiled | 26707.8 | 38816.6 | 26775.9 | 39080.0 | 1.46x | 8096.000 | 16288.000 | 75 / 74 | 2808 / 1881 |
| orderby-first | sort | Compiled | 1446.3 | 31791.8 | 1450.0 | 32022.3 | 22.08x | 0.000 | 12264.000 | 75 / 75 | 51849 / 2361 |
| distinct-toarray | set operators | Compiled | 7547.1 | 25389.1 | 7670.4 | 25561.0 | 3.33x | 21792.000 | 62680.000 | 73 / 75 | 9479 / 2927 |
| intersect-toarray | set operators | Compiled | 10294.4 | 18206.6 | 10353.6 | 18238.1 | 1.76x | 10512.000 | 10640.000 | 75 / 74 | 7331 / 4075 |
| except-count | set operators | Compiled | 12691.3 | 18893.1 | 12800.6 | 18998.3 | 1.48x | 26192.000 | 26320.000 | 74 / 75 | 5845 / 3970 |
| union-toarray | set operators | Compiled | 18280.1 | 30743.2 | 18577.2 | 31083.0 | 1.67x | 62688.000 | 62720.000 | 73 / 75 | 3922 / 2413 |
| join-toarray | join | Compiled | 29613.4 | 43081.0 | 29880.8 | 43203.4 | 1.45x | 56312.000 | 56536.000 | 74 / 74 | 2478 / 1713 |
| join-count | join | Compiled | 26456.4 | 38601.2 | 26727.9 | 38769.9 | 1.45x | 52288.000 | 52512.000 | 74 / 72 | 2761 / 1911 |
| groupby-select-key | group-by | Compiled | 18018.6 | 26234.5 | 18353.3 | 26350.2 | 1.44x | 32016.000 | 32176.000 | 75 / 74 | 4073 / 2845 |
| groupby-count | group-by | Compiled | 5555.5 | 23759.1 | 5572.9 | 23837.8 | 4.28x | 6000.000 | 31704.000 | 75 / 74 | 13426 / 3147 |
| todictionary | ToDictionary | Compiled | 6917.9 | 8548.6 | 7001.2 | 8638.5 | 1.23x | 22192.000 | 22192.000 | 72 / 74 | 10313 / 8557 |
| sum-selector | numeric terminals | Compiled | 540.1 | 4921.8 | 541.3 | 4929.0 | 9.11x | 0.000 | 32.000 | 74 / 75 | 137087 / 15243 |
| average-selector | numeric terminals | Compiled | 689.1 | 5209.4 | 690.8 | 5217.1 | 7.55x | 0.000 | 32.000 | 75 / 75 | 109211 / 14399 |
| max-selector | numeric terminals | Compiled | 1353.5 | 5354.4 | 1355.2 | 5361.7 | 3.96x | 0.000 | 32.000 | 75 / 75 | 55298 / 13987 |
| any-predicate | search terminals | Compiled | 147.5 | 383.1 | 147.8 | 383.9 | 2.60x | 0.000 | 0.000 | 77 / 75 | 517223 / 195649 |
| first-predicate | search terminals | Compiled | 104.8 | 371.3 | 105.2 | 372.0 | 3.54x | 0.000 | 0.000 | 75 / 75 | 714493 / 201556 |
| count-predicate | search terminals | Compiled | 836.3 | 1754.8 | 842.9 | 1756.7 | 2.08x | 0.000 | 0.000 | 75 / 75 | 89441 / 42738 |
| aggregate-seed | search terminals | Compiled | 392.7 | 1161.4 | 393.2 | 1162.8 | 2.96x | 0.000 | 0.000 | 74 / 73 | 188766 / 62882 |
| append-sum | kept on the BCL | Compiled | 5236.4 | 10741.4 | 5279.0 | 10772.7 | 2.04x | 32.000 | 88.000 | 75 / 72 | 14272 / 6725 |
| union-sum | kept on the BCL | Compiled | 23013.4 | 28783.2 | 23368.4 | 28955.7 | 1.24x | 58688.000 | 58696.000 | 75 / 75 | 3208 / 2575 |
| sequenceequal | kept on the BCL | Compiled | 3.9 | 74.8 | 4.0 | 75.3 | 19.03x | 0.000 | 120.000 | 76 / 75 | 19189693 / 989456 |
| tolookup-count | kept on the BCL | Compiled | 9575.9 | 12926.2 | 9601.6 | 12985.6 | 1.35x | 12992.000 | 13024.000 | 74 / 74 | 7815 / 5788 |
| chunk-count | kept on the BCL | Fallback | 1577.4 | 1636.9 | 1603.7 | 1669.9 | 1.04x | 6464.000 | 6464.000 | 75 / 74 | 46620 / 45502 |

## Change since the previous report

Previous report: commit 5a77c9d88e008c9584534de3378cc7da30f7825b, run 47963618189 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.30x -> 9.02x | 5.57x -> 5.56x | 0.000 -> 0.000 |
| where-captured-count | 2.17x -> 2.16x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 21.76x -> 15.25x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.30x -> 10.04x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.41x -> 1.46x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 29.32x -> 22.08x | 25.40x -> 25.35x | 0.000 -> 0.000 |
| distinct-toarray | 3.59x -> 3.33x | 2.31x -> 2.30x | 21792.000 -> 21792.000 |
| intersect-toarray | 1.94x -> 1.76x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.50x -> 1.48x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 1.69x -> 1.67x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.71x -> 1.45x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.59x -> 1.45x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.54x -> 1.44x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.39x -> 4.28x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.21x -> 1.23x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.97x -> 9.11x | 6.56x -> 6.57x | 0.000 -> 0.000 |
| average-selector | 11.54x -> 7.55x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.48x -> 3.96x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 3.58x -> 2.60x | 2.42x -> 2.39x | 0.000 -> 0.000 |
| first-predicate | 4.42x -> 3.54x | 2.33x -> 2.35x | 0.000 -> 0.000 |
| count-predicate | 2.16x -> 2.08x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 3.79x -> 2.96x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.06x -> 2.04x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.31x -> 1.24x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 18.05x -> 19.03x | 10.44x -> 9.86x | 0.000 -> 0.000 |
| tolookup-count | 1.52x -> 1.35x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 1.03x -> 1.04x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.04x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15065 | 83726 | 5.56x |
| where-captured-count | 5530 | 12557 | 2.27x |
| select-captured-sum | 8033 | 85418 | 10.63x |
| where-select-toarray | 15619 | 94604 | 6.06x |
| orderby-toarray | 332068 | 548126 | 1.65x |
| orderby-first | 19074 | 483486 | 25.35x |
| distinct-toarray | 100776 | 232223 | 2.30x |
| intersect-toarray | 130066 | 185860 | 1.43x |
| except-count | 151942 | 208422 | 1.37x |
| union-toarray | 200213 | 297901 | 1.49x |
| join-toarray | 271353 | 389223 | 1.43x |
| join-count | 245634 | 370397 | 1.51x |
| groupby-select-key | 168152 | 217953 | 1.30x |
| groupby-count | 80584 | 204218 | 2.53x |
| todictionary | 86484 | 101665 | 1.18x |
| sum-selector | 7028 | 46164 | 6.57x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19008 | 55136 | 2.90x |
| any-predicate | 1638 | 3920 | 2.39x |
| first-predicate | 1518 | 3571 | 2.35x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 5026 | 11056 | 2.20x |
| append-sum | 46190 | 96441 | 2.09x |
| union-sum | 242457 | 290197 | 1.20x |
| sequenceequal | 63 | 624 | 9.86x |
| tolookup-count | 105960 | 147087 | 1.39x |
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
