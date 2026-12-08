# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: d5dc3662abbfe2633f7c1ba2c96e098c954d8b90
- run: 48001873819 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 06:39:40
- runner: Linux X64, image ubuntu24 20261129.29.1
- cpu: Intel(R) Xeon(R) 6973P-C, 4 logical processors
- docker host architecture: X64
- runtime identifier: linux-musl-x64

Gate (exact allocation, library <= plain, equal results): PASS
Evidence gate (a build status for every workload, one query per workload, Compiled unless the declaration says it is kept on the BCL, a positive instruction count for both builds of every compiled workload, the library within 5% of plain): PASS

## Time and allocation per operation

Each workload is warmed up, calibrated so one window lasts at least the target, then measured over 9 windows (window target 75.000 ms). ns/op is the minimum and the median over the windows; bytes/op is exact (the minimum over the windows). Time is informational: a hosted runner is a shared VM and the ratio moves by a few percent between runs; allocation is deterministic.

| workload | family | library status | ns/op min (lib) | ns/op min (plain) | ns/op median (lib) | ns/op median (plain) | speedup (median) | bytes/op (lib) | bytes/op (plain) | window ms (lib / plain) | operations per window (lib / plain) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| where-select-sum | filter/project/aggregate | Compiled | 980.3 | 8821.0 | 991.9 | 8843.9 | 8.92x | 0.000 | 144.000 | 69 / 75 | 75554 / 8485 |
| where-captured-count | filter/project/aggregate | Compiled | 104.1 | 1327.9 | 104.6 | 1329.2 | 12.71x | 0.000 | 0.000 | 72 / 75 | 691264 / 56244 |
| select-captured-sum | filter/project/aggregate | Compiled | 391.0 | 8522.3 | 391.3 | 8526.3 | 21.79x | 0.000 | 88.000 | 75 / 75 | 191220 / 8800 |
| where-select-toarray | filter/project/aggregate | Compiled | 1189.9 | 11363.6 | 1209.3 | 11376.9 | 9.41x | 2024.000 | 2168.000 | 55 / 74 | 42070 / 6527 |
| orderby-toarray | sort | Compiled | 3690.8 | 26842.9 | 3696.9 | 27143.8 | 7.34x | 4024.000 | 16288.000 | 74 / 74 | 19170 / 2711 |
| orderby-first | sort | Compiled | 733.4 | 21669.7 | 734.7 | 21887.8 | 29.79x | 0.000 | 12264.000 | 75 / 65 | 102277 / 2977 |
| distinct-toarray | set operators | Compiled | 2701.2 | 21207.9 | 2715.2 | 21664.9 | 7.98x | 4216.000 | 62680.000 | 75 / 73 | 27565 / 3424 |
| intersect-toarray | set operators | Compiled | 2388.6 | 14107.7 | 2393.9 | 14169.3 | 5.92x | 2216.000 | 10640.000 | 75 / 76 | 31353 / 5329 |
| except-count | set operators | Compiled | 2252.7 | 14461.2 | 2284.9 | 14504.1 | 6.35x | 192.000 | 26320.000 | 75 / 75 | 32623 / 5158 |
| union-toarray | set operators | Compiled | 3711.2 | 25630.4 | 3733.9 | 26087.3 | 6.99x | 4216.000 | 62720.000 | 75 / 66 | 20099 / 2528 |
| join-toarray | join | Compiled | 19383.4 | 32194.1 | 19620.9 | 32340.2 | 1.65x | 56312.000 | 56536.000 | 73 / 74 | 3725 / 2292 |
| join-count | join | Compiled | 17159.9 | 27080.2 | 17463.4 | 27218.9 | 1.56x | 52288.000 | 52512.000 | 73 / 68 | 4164 / 2735 |
| groupby-select-key | group-by | Compiled | 4111.8 | 19657.4 | 4137.8 | 19854.3 | 4.80x | 6416.000 | 32176.000 | 75 / 75 | 18206 / 3798 |
| groupby-count | group-by | Compiled | 3850.7 | 17364.5 | 3887.0 | 17441.8 | 4.49x | 6000.000 | 31704.000 | 75 / 74 | 19200 / 4272 |
| todictionary | ToDictionary | Compiled | 5248.5 | 6224.5 | 5297.9 | 6441.6 | 1.22x | 22192.000 | 22192.000 | 72 / 67 | 13234 / 9990 |
| sum-selector | numeric terminals | Compiled | 257.7 | 4357.3 | 257.9 | 4361.9 | 16.92x | 0.000 | 32.000 | 75 / 75 | 290823 / 17207 |
| average-selector | numeric terminals | Compiled | 397.7 | 4592.4 | 398.4 | 4596.3 | 11.54x | 0.000 | 32.000 | 75 / 75 | 173684 / 16255 |
| max-selector | numeric terminals | Compiled | 868.6 | 4664.9 | 871.0 | 4670.4 | 5.36x | 0.000 | 32.000 | 75 / 75 | 73710 / 16062 |
| any-predicate | search terminals | Compiled | 45.8 | 321.6 | 45.9 | 322.2 | 7.02x | 0.000 | 0.000 | 75 / 75 | 1418763 / 233260 |
| first-predicate | search terminals | Compiled | 41.6 | 305.8 | 41.8 | 307.7 | 7.36x | 0.000 | 0.000 | 65 / 64 | 1552096 / 245232 |
| count-predicate | search terminals | Compiled | 100.1 | 1331.1 | 100.2 | 1331.8 | 13.29x | 0.000 | 0.000 | 73 / 69 | 730846 / 51598 |
| aggregate-seed | search terminals | Compiled | 255.3 | 968.8 | 255.7 | 969.4 | 3.79x | 0.000 | 0.000 | 73 / 74 | 286291 / 75916 |
| append-sum | kept on the BCL | Compiled | 4351.7 | 8983.8 | 4355.4 | 9162.5 | 2.10x | 32.000 | 88.000 | 75 / 75 | 17232 / 8147 |
| union-sum | kept on the BCL | Compiled | 18484.0 | 26026.2 | 19585.9 | 26184.5 | 1.34x | 58688.000 | 58696.000 | 74 / 74 | 3766 / 2863 |
| sequenceequal | kept on the BCL | Compiled | 2.9 | 55.4 | 2.9 | 56.8 | 19.29x | 0.000 | 120.000 | 71 / 73 | 24759861 / 1273640 |
| tolookup-count | kept on the BCL | Compiled | 6447.0 | 9595.7 | 6496.4 | 9642.7 | 1.48x | 12992.000 | 13024.000 | 75 / 75 | 11512 / 7666 |
| chunk-count | kept on the BCL | Fallback | 1197.6 | 1179.0 | 1212.4 | 1196.4 | 0.99x | 6464.000 | 6464.000 | 70 / 71 | 57019 / 57955 |

## Change since the previous report

Previous report: commit f232c776bf44a5d25ccfe0e17aa91007dbc251a4, run 47996134986 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.63x -> 8.92x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 12.64x -> 12.71x | 6.99x -> 7.13x | 0.000 -> 0.000 |
| select-captured-sum | 21.77x -> 21.79x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.10x -> 9.41x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 7.39x -> 7.34x | 7.09x -> 7.09x | 4024.000 -> 4024.000 |
| orderby-first | 29.11x -> 29.79x | 25.45x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 7.59x -> 7.98x | 4.74x -> 4.74x | 4216.000 -> 4216.000 |
| intersect-toarray | 5.98x -> 5.92x | 3.81x -> 3.80x | 2216.000 -> 2216.000 |
| except-count | 6.49x -> 6.35x | 4.36x -> 4.36x | 192.000 -> 192.000 |
| union-toarray | 6.75x -> 6.99x | 4.11x -> 4.11x | 4216.000 -> 4216.000 |
| join-toarray | 1.71x -> 1.65x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.61x -> 1.56x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.55x -> 4.80x | 1.30x -> 2.54x | 32016.000 -> 6416.000 |
| groupby-count | 4.35x -> 4.49x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.17x -> 1.22x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.89x -> 16.92x | 6.56x -> 6.60x | 0.000 -> 0.000 |
| average-selector | 11.54x -> 11.54x | 4.69x -> 4.71x | 0.000 -> 0.000 |
| max-selector | 5.36x -> 5.36x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 7.02x -> 7.02x | 4.25x -> 4.29x | 0.000 -> 0.000 |
| first-predicate | 7.37x -> 7.36x | 4.74x -> 4.74x | 0.000 -> 0.000 |
| count-predicate | 13.31x -> 13.29x | 7.00x -> 7.00x | 0.000 -> 0.000 |
| aggregate-seed | 3.80x -> 3.79x | 2.20x -> 2.22x | 0.000 -> 0.000 |
| append-sum | 2.18x -> 2.10x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.30x -> 1.34x | 1.20x -> 1.20x | 58688.000 -> 58688.000 |
| sequenceequal | 20.23x -> 19.29x | 10.44x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.53x -> 1.48x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 0.98x -> 0.99x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 0.99x, bytes 6464.000 against 6464.000

## CPU work per operation

Hardware counters (dynamic, user mode, perf_event_open inside the binary): library `unavailable(instructions errno 13, cycles errno 13)`, plain `unavailable(instructions errno 13, cycles errno 13)`.
A hosted VM normally exposes no performance counters and a container needs CAP_PERFMON, so the kernel refuses the call (errno in the status above: 1 EPERM, 2 ENOENT, 13 EACCES, 95 EOPNOTSUPP); the dynamic numbers below come from the instruction-counting tool instead.

Instruction counter tool (dynamic, deterministic, valgrind callgrind `Ir`, whole process, difference of two runs divided by the extra operations): measured (deterministic)

| workload | Ir/op (lib) | Ir/op (plain) | ratio (plain / lib) |
|---|---|---|---|
| where-select-sum | 15033 | 83726 | 5.57x |
| where-captured-count | 1760 | 12557 | 7.13x |
| select-captured-sum | 8033 | 85382 | 10.63x |
| where-select-toarray | 15619 | 94604 | 6.06x |
| orderby-toarray | 77283 | 548126 | 7.09x |
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 48946 | 232223 | 4.74x |
| intersect-toarray | 48879 | 185860 | 3.80x |
| except-count | 47771 | 208422 | 4.36x |
| union-toarray | 72482 | 297938 | 4.11x |
| join-toarray | 271353 | 389187 | 1.43x |
| join-count | 245596 | 370360 | 1.51x |
| groupby-select-key | 85793 | 217990 | 2.54x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 6991 | 46127 | 6.60x |
| average-selector | 10009 | 47138 | 4.71x |
| max-selector | 19045 | 55136 | 2.90x |
| any-predicate | 921 | 3957 | 4.29x |
| first-predicate | 746 | 3535 | 4.74x |
| count-predicate | 1795 | 12556 | 7.00x |
| aggregate-seed | 4989 | 11056 | 2.22x |
| append-sum | 46152 | 96404 | 2.09x |
| union-sum | 242457 | 290234 | 1.20x |
| sequenceequal | 63 | 661 | 10.44x |
| tolookup-count | 105960 | 147087 | 1.39x |
| chunk-count | 16021 | 16030 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2914 instructions in 40 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
- Plain build: 7129 instructions in 180 System.Linq symbols (the framework code the plain workloads are compiled against; generic instantiations only for the types the demo uses).
- The two numbers are code the binary carries, not work per operation: a static count does not say how often a loop runs. Instructions per generated query helper (library build):

| helper | instructions |
|---|---|
| LinqLiteDemo_LinqLiteGenerated__Query21 | 399 |
| LinqLiteDemo_LinqLiteGenerated__Query15 | 237 |
| LinqLiteDemo_LinqLiteGenerated__Query14 | 176 |
| LinqLiteDemo_LinqLiteGenerated__Query16 | 153 |
| LinqLiteDemo_LinqLiteGenerated__Query2 | 134 |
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
