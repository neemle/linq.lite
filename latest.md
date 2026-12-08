# Linq.Lite measurements (NativeAOT, static, FROM scratch)

Library: the demo rewritten by Linq.Lite (Soft). Plain: the same source through System.Linq. Both are NativeAOT, statically linked (linux musl) and were run from `FROM scratch` containers on the machine below.

- commit: 2a9dd4c9318cf51d3a696c8f55badb7f4dabcdf7
- run: 47958804252 (attempt 1)
- event: push refs/heads/main
- date (UTC): 2026-12-08 01:12:01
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
| where-select-sum | filter/project/aggregate | Compiled | 1133.4 | 9483.2 | 1143.2 | 9496.8 | 8.31x | 0.000 | 144.000 | 75 / 75 | 65171 / 7902 |
| where-captured-count | filter/project/aggregate | Compiled | 663.3 | 1429.2 | 665.4 | 1430.6 | 2.15x | 0.000 | 0.000 | 75 / 75 | 112879 / 52457 |
| select-captured-sum | filter/project/aggregate | Compiled | 420.9 | 9157.5 | 421.5 | 9165.8 | 21.75x | 0.000 | 88.000 | 75 / 75 | 177758 / 8157 |
| where-select-toarray | filter/project/aggregate | Compiled | 1115.2 | 11976.8 | 1133.2 | 11988.0 | 10.58x | 2024.000 | 2168.000 | 52 / 74 | 45779 / 6142 |
| orderby-toarray | sort | Compiled | 19935.7 | 27977.8 | 20090.2 | 28469.1 | 1.42x | 8096.000 | 16288.000 | 73 / 73 | 3670 / 2525 |
| orderby-first | sort | Compiled | 788.5 | 22092.5 | 789.0 | 22391.5 | 28.38x | 0.000 | 12264.000 | 75 / 76 | 95029 / 3404 |
| distinct-toarray | set operators | Compiled | 5338.6 | 19029.7 | 5384.4 | 19385.8 | 3.60x | 21792.000 | 62680.000 | 69 / 69 | 12338 / 3859 |
| intersect-toarray | set operators | Compiled | 7315.0 | 14386.5 | 7394.7 | 14486.0 | 1.96x | 10512.000 | 10640.000 | 75 / 75 | 10114 / 5178 |
| except-count | set operators | Compiled | 8786.0 | 13846.3 | 8813.7 | 13985.1 | 1.59x | 26192.000 | 26320.000 | 71 / 73 | 7802 / 5198 |
| union-toarray | set operators | Compiled | 12775.0 | 24185.4 | 12929.2 | 24520.4 | 1.90x | 62688.000 | 62720.000 | 72 / 77 | 5506 / 3135 |
| join-toarray | join | Compiled | 17729.8 | 32061.9 | 17856.1 | 32383.8 | 1.81x | 56312.000 | 56536.000 | 75 / 74 | 4158 / 2274 |
| join-count | join | Compiled | 16095.8 | 26838.4 | 16227.1 | 27052.4 | 1.67x | 52288.000 | 52512.000 | 75 / 76 | 4546 / 2802 |
| groupby-select-key | group-by | Compiled | 12060.0 | 19116.2 | 12090.1 | 19327.9 | 1.60x | 32016.000 | 32176.000 | 74 / 71 | 6172 / 3878 |
| groupby-count | group-by | Compiled | 3856.9 | 16885.8 | 3916.0 | 17097.0 | 4.37x | 6000.000 | 31704.000 | 74 / 74 | 18602 / 4328 |
| todictionary | ToDictionary | Compiled | 4657.6 | 5989.5 | 4715.1 | 6082.1 | 1.29x | 22192.000 | 22192.000 | 72 / 73 | 14973 / 12144 |
| sum-selector | numeric terminals | Compiled | 277.4 | 4684.5 | 277.6 | 4688.3 | 16.89x | 0.000 | 32.000 | 75 / 75 | 270169 / 15998 |
| average-selector | numeric terminals | Compiled | 429.5 | 4924.6 | 429.8 | 4942.6 | 11.50x | 0.000 | 32.000 | 75 / 75 | 173252 / 15143 |
| max-selector | numeric terminals | Compiled | 915.7 | 5017.9 | 917.4 | 5020.7 | 5.47x | 0.000 | 32.000 | 75 / 75 | 81428 / 14926 |
| any-predicate | search terminals | Compiled | 97.2 | 345.9 | 97.4 | 346.2 | 3.55x | 0.000 | 0.000 | 75 / 75 | 773453 / 216665 |
| first-predicate | search terminals | Compiled | 75.1 | 327.5 | 75.2 | 329.1 | 4.37x | 0.000 | 0.000 | 75 / 75 | 994094 / 226223 |
| count-predicate | search terminals | Compiled | 723.5 | 1434.2 | 729.2 | 1444.7 | 1.98x | 0.000 | 0.000 | 74 / 76 | 102118 / 52331 |
| aggregate-seed | search terminals | Compiled | 274.7 | 1042.7 | 274.8 | 1043.2 | 3.80x | 0.000 | 0.000 | 75 / 75 | 273335 / 71887 |
| append-sum | kept on the BCL | Compiled | 4679.9 | 9648.4 | 4683.1 | 9654.1 | 2.06x | 32.000 | 88.000 | 75 / 75 | 15994 / 7764 |
| union-sum | kept on the BCL | Compiled | 17134.4 | 22932.3 | 17378.1 | 23363.6 | 1.34x | 58688.000 | 58696.000 | 67 / 71 | 3827 / 3060 |
| sequenceequal | kept on the BCL | Compiled | 3.2 | 55.2 | 3.2 | 55.4 | 17.45x | 0.000 | 120.000 | 71 / 73 | 22271271 / 1321992 |
| tolookup-count | kept on the BCL | Compiled | 6153.3 | 9596.7 | 6183.4 | 9674.1 | 1.56x | 12992.000 | 13024.000 | 76 / 74 | 12230 / 7647 |
| chunk-count | kept on the BCL | Fallback | 1023.5 | 1043.5 | 1030.9 | 1053.9 | 1.02x | 6464.000 | 6464.000 | 73 / 73 | 72981 / 70291 |

## Change since the previous report

Previous report: commit 1c9cc77b931ef2a3cdcbb121993b64816f407fa0, run 47956787267 (attempt 1). Speed-up is by median time (informational, one shared host each time; the rows kept on the BCL show the noise floor); the instruction ratio is plain / library (callgrind `Ir`, deterministic); bytes are the library's exact bytes per operation.

| workload | speed-up before -> now | instruction ratio before -> now | bytes/op (lib) before -> now |
|---|---|---|---|
| where-select-sum | 8.31x -> 8.31x | 5.57x -> 5.57x | 0.000 -> 0.000 |
| where-captured-count | 2.15x -> 2.15x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| select-captured-sum | 21.75x -> 21.75x | 10.63x -> 10.63x | 0.000 -> 0.000 |
| where-select-toarray | 10.09x -> 10.58x | 6.06x -> 6.06x | 2024.000 -> 2024.000 |
| orderby-toarray | 1.43x -> 1.42x | 1.65x -> 1.65x | 8096.000 -> 8096.000 |
| orderby-first | 29.16x -> 28.38x | 25.40x -> 25.40x | 0.000 -> 0.000 |
| distinct-toarray | 3.50x -> 3.60x | 2.31x -> 2.31x | 21792.000 -> 21792.000 |
| intersect-toarray | 1.97x -> 1.96x | 1.43x -> 1.43x | 10512.000 -> 10512.000 |
| except-count | 1.48x -> 1.59x | 1.37x -> 1.37x | 26192.000 -> 26192.000 |
| union-toarray | 1.72x -> 1.90x | 1.49x -> 1.49x | 62688.000 -> 62688.000 |
| join-toarray | 1.81x -> 1.81x | 1.43x -> 1.43x | 56312.000 -> 56312.000 |
| join-count | 1.67x -> 1.67x | 1.51x -> 1.51x | 52288.000 -> 52288.000 |
| groupby-select-key | 1.60x -> 1.60x | 1.30x -> 1.30x | 32016.000 -> 32016.000 |
| groupby-count | 4.45x -> 4.37x | 2.53x -> 2.53x | 6000.000 -> 6000.000 |
| todictionary | 1.19x -> 1.29x | 1.18x -> 1.18x | 22192.000 -> 22192.000 |
| sum-selector | 16.91x -> 16.89x | 6.56x -> 6.56x | 0.000 -> 0.000 |
| average-selector | 11.52x -> 11.50x | 4.69x -> 4.69x | 0.000 -> 0.000 |
| max-selector | 5.46x -> 5.47x | 2.90x -> 2.90x | 0.000 -> 0.000 |
| any-predicate | 3.56x -> 3.55x | 2.39x -> 2.39x | 0.000 -> 0.000 |
| first-predicate | 4.38x -> 4.37x | 2.33x -> 2.33x | 0.000 -> 0.000 |
| count-predicate | 2.08x -> 1.98x | 2.27x -> 2.27x | 0.000 -> 0.000 |
| aggregate-seed | 3.80x -> 3.80x | 2.20x -> 2.20x | 0.000 -> 0.000 |
| append-sum | 2.06x -> 2.06x | 2.09x -> 2.09x | 32.000 -> 32.000 |
| union-sum | 1.10x -> 1.34x | 1.00x -> 1.20x | 58696.000 -> 58688.000 |
| sequenceequal | 19.18x -> 17.45x | 10.44x -> 10.44x | 0.000 -> 0.000 |
| tolookup-count | 1.53x -> 1.56x | 1.39x -> 1.39x | 12992.000 -> 12992.000 |
| chunk-count | 1.01x -> 1.02x | 1.00x -> 1.00x | 6464.000 -> 6464.000 |

## Where the library is not faster

Rows kept on the BCL by design compare the BCL with itself (status `Fallback`: the ratio is noise around 1.00x and is not a result). Compiled rows below 1.05x speed-up (median) are listed so they stay visible; timing on a shared host is informational, the instruction counts below decide.

- chunk-count: Fallback (Append, Prepend, DefaultIfEmpty and Chunk are compiled only directly before ToArray or ToList (one DefaultIfEmpty or Chunk, or a run of Append/Prepend); elsewhere the downstream operators would have to be emitted for an element outside the source loop (BCL fallback)); speed-up 1.02x, bytes 6464.000 against 6464.000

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
| orderby-first | 19036 | 483486 | 25.40x |
| distinct-toarray | 100739 | 232223 | 2.31x |
| intersect-toarray | 130103 | 185860 | 1.43x |
| except-count | 151942 | 208422 | 1.37x |
| union-toarray | 200250 | 297938 | 1.49x |
| join-toarray | 271353 | 389187 | 1.43x |
| join-count | 245596 | 370360 | 1.51x |
| groupby-select-key | 168119 | 217990 | 1.30x |
| groupby-count | 80584 | 204255 | 2.53x |
| todictionary | 86522 | 101665 | 1.18x |
| sum-selector | 7028 | 46127 | 6.56x |
| average-selector | 10045 | 47138 | 4.69x |
| max-selector | 19045 | 55136 | 2.90x |
| any-predicate | 1638 | 3920 | 2.39x |
| first-predicate | 1518 | 3535 | 2.33x |
| count-predicate | 5529 | 12556 | 2.27x |
| aggregate-seed | 5026 | 11056 | 2.20x |
| append-sum | 46152 | 96404 | 2.09x |
| union-sum | 242457 | 290234 | 1.20x |
| sequenceequal | 63 | 661 | 10.44x |
| tolookup-count | 105960 | 147087 | 1.39x |
| chunk-count | 16021 | 16030 | 1.00x |

Static count (machine instructions in the compiled binary, disassembled with objdump; no run involved): measured

- Library build: 2414 instructions in 39 Linq.Lite symbols (the generated query helpers and the lookup, array builder and grouping support types).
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
| LinqLiteDemo_LinqLiteGenerated__Query8 | 52 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__Resize | 52 |
| LinqLiteDemo_LinqLiteGenerated__Query17 | 51 |
| LinqLiteDemo_LinqLiteGenerated__Query9 | 48 |
| LinqLiteDemo_LinqLiteGenerated__Query12 | 48 |
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__14<Int32__Int32>__MoveNext | 48 |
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
| LinqLiteDemo_LinqLiteLookup_2__global__System_Collections_Generic_IEnumerable_System_Linq_IGrouping_K_V___GetEnumerator_d__14<Int32__Int32>__System_IDisposable_Dispose | 4 |
| LinqLiteDemo_LinqLiteGrouping_2<Int32__Int32>__global__System_Collections_Generic_ICollection_V__get_Count | 2 |
| LinqLiteDemo_LinqLiteLookup_2<Int32__Int32>__get_Count | 2 |

Labels: counter rows are dynamic (instructions executed per operation); the static section counts instructions present in the binary. They answer different questions and are never added or compared with each other.
